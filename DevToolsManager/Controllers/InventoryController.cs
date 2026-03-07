using Microsoft.AspNetCore.Mvc;
using DevToolsManager.Models;
using DevToolsManager.ViewModels;
using DevToolsManager.Services;

namespace DevToolsManager.Controllers;

[Route("inventory")]
public class InventoryController : Controller
{
    private readonly IProductService _productService;
    private readonly ILogService _logService;
    private const long MaxCsvUploadSize = 2 * 1024 * 1024;

    public InventoryController(IProductService productService, ILogService logService)
    {
        _productService = productService;
        _logService = logService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, string? category, string? stockFilter, bool favoritesOnly = false)
    {
        ViewData["Title"] = "Inventory";
        var products = await _productService.GetAllAsync(search, category, stockFilter, favoritesOnly);
        var allProducts = (await _productService.GetAllAsync(null, null, null, false)).ToList();
        var categories = await _productService.GetCategoriesAsync();
        var productList = products.ToList();

        var viewModel = new InventoryListViewModel
        {
            Products = productList,
            SearchTerm = search,
            CategoryFilter = category,
            StockFilter = stockFilter,
            FavoritesOnly = favoritesOnly,
            Categories = categories,
            TotalCount = productList.Count,
            LowStockCount = productList.Count(p => p.MinStock > 0 && p.Quantity > 0 && p.Quantity < p.MinStock),
            CatalogTotalCount = allProducts.Count,
            CatalogLowStockCount = allProducts.Count(p => p.MinStock > 0 && p.Quantity > 0 && p.Quantity < p.MinStock),
            CatalogOutOfStockCount = allProducts.Count(p => p.Quantity == 0),
            CatalogHealthyCount = allProducts.Count(p => p.Quantity > 0 && (p.MinStock <= 0 || p.Quantity >= p.MinStock)),
            CatalogFavoritesCount = allProducts.Count(p => p.IsFavorite)
        };

        return View(viewModel);
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create()
    {
        ViewData["Title"] = "Add Product";
        var categories = await _productService.GetCategoriesAsync();
        var viewModel = new ProductFormViewModel { Categories = categories };
        return View(viewModel);
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model, IFormFile? image)
    {
        if (!ModelState.IsValid)
        {
            model.Categories = await _productService.GetCategoriesAsync();
            return View(model);
        }

        var actualCategory = model.Category == "__new__" && !string.IsNullOrWhiteSpace(model.NewCategory)
            ? model.NewCategory
            : model.Category;

        var product = new Product
        {
            Name = model.Name,
            Category = actualCategory,
            Price = model.Price,
            Quantity = model.Quantity,
            MinStock = model.MinStock,
            Serial = model.Serial,
            Location = model.Location,
            Notes = model.Notes
        };

        await _productService.CreateAsync(product, image);
        var username = HttpContext.Session.GetString("Username");
        await _logService.LogAsync("add", "Product", product.Name, null, username);

        TempData["SuccessMessage"] = $"Product '{product.Name}' created successfully";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("edit/{id}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewData["Title"] = "Edit Product";
        var product = await _productService.GetByIdAsync(id);
        if (product == null) return NotFound();

        var categories = await _productService.GetCategoriesAsync();
        var viewModel = new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Category = product.Category,
            Price = product.Price,
            Quantity = product.Quantity,
            MinStock = product.MinStock,
            Serial = product.Serial,
            Location = product.Location,
            Notes = product.Notes,
            ExistingImagePath = product.ImagePath,
            Categories = categories
        };

        return View(viewModel);
    }

    [HttpPost("edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel model, IFormFile? image)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            model.Categories = await _productService.GetCategoriesAsync();
            return View(model);
        }

        var actualCategory = model.Category == "__new__" && !string.IsNullOrWhiteSpace(model.NewCategory)
            ? model.NewCategory
            : model.Category;

        var product = await _productService.GetByIdAsync(id);
        if (product == null) return NotFound();

        product.Name = model.Name;
        product.Category = actualCategory;
        product.Price = model.Price;
        product.Quantity = model.Quantity;
        product.MinStock = model.MinStock;
        product.Serial = model.Serial;
        product.Location = model.Location;
        product.Notes = model.Notes;

        await _productService.UpdateAsync(product, image);
        var username = HttpContext.Session.GetString("Username");
        await _logService.LogAsync("edit", "Product", product.Name, null, username);

        TempData["SuccessMessage"] = $"Product '{product.Name}' updated successfully";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("delete/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _productService.GetByIdAsync(id);
        if (product == null) return NotFound();

        var name = product.Name;
        await _productService.DeleteAsync(id);
        var username = HttpContext.Session.GetString("Username");
        await _logService.LogAsync("delete", "Product", name, null, username);

        TempData["SuccessMessage"] = $"Product '{name}' deleted";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("delete-bulk")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBulk([FromForm] int[] selectedIds)
    {
        if (selectedIds == null || selectedIds.Length == 0)
        {
            TempData["WarningMessage"] = "No items selected";
            return RedirectToAction(nameof(Index));
        }

        await _productService.DeleteBulkAsync(selectedIds);
        var username = HttpContext.Session.GetString("Username");
        await _logService.LogAsync("delete", "Product", $"{selectedIds.Length} items", "Bulk delete", username);

        TempData["SuccessMessage"] = $"{selectedIds.Length} products deleted";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("stock/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStock(int id, [FromBody] StockUpdateRequest request)
    {
        var success = await _productService.UpdateStockAsync(id, request.Delta);
        if (!success) return NotFound();

        var product = await _productService.GetByIdAsync(id);
        return Json(new
        {
            newQuantity = product!.Quantity,
            isLowStock = product.Quantity > 0 && product.Quantity < product.MinStock && product.MinStock > 0,
            isOutOfStock = product.Quantity == 0
        });
    }

    [HttpPost("toggle-fav/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFavorite(int id)
    {
        var success = await _productService.ToggleFavoriteAsync(id);
        if (!success) return NotFound();

        var product = await _productService.GetByIdAsync(id);
        return Json(new { isFavorite = product!.IsFavorite });
    }

    [HttpGet("export")]
    public async Task<IActionResult> Export()
    {
        var csv = await _productService.ExportToCsvAsync();
        return File(csv, "text/csv", $"inventory_{DateTime.Now:yyyyMMdd}.csv");
    }

    [HttpPost("import")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            TempData["ErrorMessage"] = "Please select a CSV file";
            return RedirectToAction(nameof(Index));
        }

        if (!string.Equals(Path.GetExtension(file.FileName), ".csv", StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = "Only CSV files can be imported";
            return RedirectToAction(nameof(Index));
        }

        if (file.Length > MaxCsvUploadSize)
        {
            TempData["ErrorMessage"] = "CSV files must be 2 MB or smaller";
            return RedirectToAction(nameof(Index));
        }

        var (imported, errors) = await _productService.ImportFromCsvAsync(file);

        if (errors.Any())
            TempData["WarningMessage"] = $"Imported {imported} products with {errors.Count} errors";
        else
            TempData["SuccessMessage"] = $"Successfully imported {imported} products";

        var username = HttpContext.Session.GetString("Username");
        await _logService.LogAsync("import", "Product", $"{imported} items", null, username);

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("search-ajax")]
    public async Task<IActionResult> SearchAjax(string? term)
    {
        var products = await _productService.GetAllAsync(term, null, null, false);
        return PartialView("_ProductRow", products);
    }

    [HttpGet("favorites")]
    public Task<IActionResult> Favorites()
    {
        return Index(null, null, null, true);
    }
}

public class StockUpdateRequest
{
    public int Delta { get; set; }
}
