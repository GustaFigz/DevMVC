using DevToolsManager.Models;
using Microsoft.AspNetCore.Http;

namespace DevToolsManager.Services;

public interface IProductService
{
    Task<IEnumerable<Product>> GetAllAsync(string? search, string? category, string? stockFilter, bool favoritesOnly);
    Task<Product?> GetByIdAsync(int id);
    Task<Product> CreateAsync(Product product, IFormFile? image);
    Task<Product> UpdateAsync(Product product, IFormFile? image);
    Task DeleteAsync(int id);
    Task DeleteBulkAsync(IEnumerable<int> ids);
    Task<bool> UpdateStockAsync(int id, int delta);
    Task<bool> ToggleFavoriteAsync(int id);
    Task<IEnumerable<string>> GetCategoriesAsync();
    Task<byte[]> ExportToCsvAsync();
    Task<(int imported, List<string> errors)> ImportFromCsvAsync(IFormFile file);
}
