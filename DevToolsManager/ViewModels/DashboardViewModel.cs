using DevToolsManager.Models;

namespace DevToolsManager.ViewModels;

public class DashboardViewModel
{
    public int TotalProducts { get; set; }
    public int TotalLicenses { get; set; }
    public decimal AveragePrice { get; set; }
    public double AverageStock { get; set; }
    public string StockStatus { get; set; } = "Stable";
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int HealthyStockCount { get; set; }
    public int ExpiredLicensesCount { get; set; }
    public int ExpiringLicensesCount { get; set; }
    public int AssignedLicensesCount { get; set; }
    public int FavoriteProductsCount { get; set; }
    public int RecentChangesTodayCount { get; set; }
    public int CriticalAlertsCount { get; set; }
    public int WarningAlertsCount { get; set; }
    public Dictionary<string, int> CategoryDistribution { get; set; } = new();
    public List<Product> StockAlertProducts { get; set; } = new();
    public List<License> RenewalWatchlist { get; set; } = new();
    public List<OperationLog> RecentOperations { get; set; } = new();
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}
