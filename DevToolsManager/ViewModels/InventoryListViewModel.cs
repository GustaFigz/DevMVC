using DevToolsManager.Models;

namespace DevToolsManager.ViewModels;

public class InventoryListViewModel
{
    public IEnumerable<Product> Products { get; set; } = Enumerable.Empty<Product>();
    public string? SearchTerm { get; set; }
    public string? CategoryFilter { get; set; }
    public string? StockFilter { get; set; }
    public bool FavoritesOnly { get; set; }
    public IEnumerable<string> Categories { get; set; } = Enumerable.Empty<string>();
    public int TotalCount { get; set; }
    public int LowStockCount { get; set; }
    public int CatalogTotalCount { get; set; }
    public int CatalogLowStockCount { get; set; }
    public int CatalogOutOfStockCount { get; set; }
    public int CatalogHealthyCount { get; set; }
    public int CatalogFavoritesCount { get; set; }
}
