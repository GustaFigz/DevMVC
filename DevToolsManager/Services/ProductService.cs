using System.Globalization;
using System.Text;
using DevToolsManager.Data;
using DevToolsManager.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace DevToolsManager.Services;

public class ProductService : IProductService
{
    private readonly AppDbContext _context;
    private readonly IWebHostEnvironment _env;
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    private const long MaxImageSize = 5 * 1024 * 1024;

    public ProductService(AppDbContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

    public async Task<IEnumerable<Product>> GetAllAsync(string? search, string? category, string? stockFilter, bool favoritesOnly)
    {
        var query = _context.Products.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Category.ToLower().Contains(term) ||
                (p.Serial != null && p.Serial.ToLower().Contains(term)) ||
                (p.Location != null && p.Location.ToLower().Contains(term)) ||
                (p.Notes != null && p.Notes.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);

        query = stockFilter?.ToLower() switch
        {
            "low" => query.Where(p => p.MinStock > 0 && p.Quantity > 0 && p.Quantity < p.MinStock),
            "out" => query.Where(p => p.Quantity == 0),
            "ok" => query.Where(p => p.Quantity > 0 && (p.MinStock <= 0 || p.Quantity >= p.MinStock)),
            _ => query
        };

        if (favoritesOnly)
            query = query.Where(p => p.IsFavorite);

        return await query.OrderBy(p => p.Name).ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products.FindAsync(id);
    }

    public async Task<Product> CreateAsync(Product product, IFormFile? image)
    {
        if (image != null)
            product.ImagePath = await SaveImageAsync(image);

        product.CreatedAt = DateTime.UtcNow;
        product.UpdatedAt = DateTime.UtcNow;

        _context.Products.Add(product);
        await _context.SaveChangesAsync();
        return product;
    }

    public async Task<Product> UpdateAsync(Product product, IFormFile? image)
    {
        var existing = await _context.Products.FindAsync(product.Id)
            ?? throw new KeyNotFoundException($"Product with ID {product.Id} not found.");

        existing.Name = product.Name;
        existing.Category = product.Category;
        existing.Price = product.Price;
        existing.Quantity = product.Quantity;
        existing.MinStock = product.MinStock;
        existing.Serial = product.Serial;
        existing.Location = product.Location;
        existing.Notes = product.Notes;
        existing.UpdatedAt = DateTime.UtcNow;

        if (image != null)
        {
            DeleteImageFile(existing.ImagePath);
            existing.ImagePath = await SaveImageAsync(image);
        }

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task DeleteAsync(int id)
    {
        var product = await _context.Products.FindAsync(id)
            ?? throw new KeyNotFoundException($"Product with ID {id} not found.");

        DeleteImageFile(product.ImagePath);
        _context.Products.Remove(product);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteBulkAsync(IEnumerable<int> ids)
    {
        var products = await _context.Products
            .Where(p => ids.Contains(p.Id))
            .ToListAsync();

        foreach (var product in products)
            DeleteImageFile(product.ImagePath);

        _context.Products.RemoveRange(products);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> UpdateStockAsync(int id, int delta)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null) return false;

        product.Quantity += delta;
        if (product.Quantity < 0) product.Quantity = 0;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ToggleFavoriteAsync(int id)
    {
        var product = await _context.Products.FindAsync(id);
        if (product == null) return false;

        product.IsFavorite = !product.IsFavorite;
        product.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<string>> GetCategoriesAsync()
    {
        return await _context.Products
            .Select(p => p.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task<byte[]> ExportToCsvAsync()
    {
        var products = await _context.Products.OrderBy(p => p.Name).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Name,Category,Price,Quantity,MinStock,Serial,Location,Notes");

        foreach (var p in products)
        {
            sb.AppendLine(string.Join(",",
                EscapeCsv(p.Name),
                EscapeCsv(p.Category),
                p.Price.ToString(CultureInfo.InvariantCulture),
                p.Quantity.ToString(),
                p.MinStock.ToString(),
                EscapeCsv(p.Serial ?? ""),
                EscapeCsv(p.Location ?? ""),
                EscapeCsv(p.Notes ?? "")));
        }

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    public async Task<(int imported, List<string> errors)> ImportFromCsvAsync(IFormFile file)
    {
        var errors = new List<string>();
        int imported = 0;

        using var reader = new StreamReader(file.OpenReadStream());
        var headerLine = await reader.ReadLineAsync();
        if (headerLine == null)
        {
            errors.Add("File is empty.");
            return (imported, errors);
        }

        var existingSerials = await _context.Products
            .Where(p => p.Serial != null)
            .Select(p => p.Serial!)
            .ToListAsync();
        var serialSet = new HashSet<string>(existingSerials, StringComparer.OrdinalIgnoreCase);

        int lineNumber = 1;
        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line)) continue;

            var fields = ParseCsvLine(line);
            if (fields.Length < 5)
            {
                errors.Add($"Line {lineNumber}: insufficient fields (expected at least 5, got {fields.Length}).");
                continue;
            }

            var name = fields[0].Trim();
            var category = fields[1].Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                errors.Add($"Line {lineNumber}: Name is required.");
                continue;
            }
            if (string.IsNullOrWhiteSpace(category))
            {
                errors.Add($"Line {lineNumber}: Category is required.");
                continue;
            }

            if (!decimal.TryParse(fields[2].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out var price) || price < 0)
            {
                errors.Add($"Line {lineNumber}: invalid price '{fields[2].Trim()}'.");
                continue;
            }
            if (!int.TryParse(fields[3].Trim(), out var quantity) || quantity < 0)
            {
                errors.Add($"Line {lineNumber}: invalid quantity '{fields[3].Trim()}'.");
                continue;
            }
            if (!int.TryParse(fields[4].Trim(), out var minStock) || minStock < 0)
            {
                errors.Add($"Line {lineNumber}: invalid min stock '{fields[4].Trim()}'.");
                continue;
            }

            var serial = fields.Length > 5 ? fields[5].Trim() : null;
            var location = fields.Length > 6 ? fields[6].Trim() : null;
            var notes = fields.Length > 7 ? fields[7].Trim() : null;

            if (!string.IsNullOrEmpty(serial) && serialSet.Contains(serial))
            {
                errors.Add($"Line {lineNumber}: duplicate serial '{serial}', skipped.");
                continue;
            }

            var product = new Product
            {
                Name = name,
                Category = category,
                Price = price,
                Quantity = quantity,
                MinStock = minStock,
                Serial = string.IsNullOrEmpty(serial) ? null : serial,
                Location = string.IsNullOrEmpty(location) ? null : location,
                Notes = string.IsNullOrEmpty(notes) ? null : notes,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            if (!string.IsNullOrEmpty(serial))
                serialSet.Add(serial);
            imported++;
        }

        if (imported > 0)
            await _context.SaveChangesAsync();

        return (imported, errors);
    }

    private async Task<string> SaveImageAsync(IFormFile image)
    {
        var ext = Path.GetExtension(image.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            throw new InvalidOperationException($"File extension '{ext}' is not allowed. Allowed: {string.Join(", ", AllowedExtensions)}");

        if (image.Length > MaxImageSize)
            throw new InvalidOperationException($"File size exceeds the maximum allowed size of {MaxImageSize / (1024 * 1024)}MB.");

        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid()}{ext}";
        var filePath = Path.Combine(uploadsDir, fileName);

        using var stream = new FileStream(filePath, FileMode.Create);
        await image.CopyToAsync(stream);

        return $"/uploads/products/{fileName}";
    }

    private void DeleteImageFile(string? imagePath)
    {
        if (string.IsNullOrEmpty(imagePath)) return;

        var fullPath = Path.Combine(_env.WebRootPath, imagePath.TrimStart('/'));
        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }

    private static string[] ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else
            {
                if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == ',')
                {
                    fields.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }
        }

        fields.Add(current.ToString());
        return fields.ToArray();
    }
}
