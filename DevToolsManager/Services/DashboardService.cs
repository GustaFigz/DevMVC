using DevToolsManager.Data;
using DevToolsManager.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DevToolsManager.Services;

public class DashboardService : IDashboardService
{
    private readonly AppDbContext _context;

    public DashboardService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardViewModel> GetStatsAsync()
    {
        var now = DateTime.UtcNow;
        var renewalHorizon = now.AddDays(30);
        var recentActivityHorizon = now.AddHours(-24);

        var totalProductsTask = _context.Products.CountAsync();
        var totalLicensesTask = _context.Licenses.CountAsync();
        var averagePriceTask = _context.Products.Select(product => (decimal?)product.Price).AverageAsync();
        var averageStockTask = _context.Products.Select(product => (double?)product.Quantity).AverageAsync();
        var lowStockCountTask = _context.Products.CountAsync(product => product.MinStock > 0 && product.Quantity > 0 && product.Quantity < product.MinStock);
        var outOfStockCountTask = _context.Products.CountAsync(product => product.Quantity == 0);
        var expiredLicensesCountTask = _context.Licenses.CountAsync(license => license.ExpiryDate.HasValue && license.ExpiryDate.Value < now);
        var expiringLicensesCountTask = _context.Licenses.CountAsync(license =>
            license.ExpiryDate.HasValue &&
            license.ExpiryDate.Value >= now &&
            license.ExpiryDate.Value <= renewalHorizon);
        var assignedLicensesCountTask = _context.Licenses.CountAsync(license => license.AssignedTo != null && license.AssignedTo != string.Empty);
        var favoriteProductsCountTask = _context.Products.CountAsync(product => product.IsFavorite);
        var recentChangesTodayCountTask = _context.OperationLogs.CountAsync(log => log.Timestamp >= recentActivityHorizon);
        var categoryDistributionTask = _context.Products
            .GroupBy(product => product.Category)
            .Select(group => new { Category = group.Key, Count = group.Count() })
            .OrderByDescending(item => item.Count)
            .ThenBy(item => item.Category)
            .ToListAsync();
        var stockAlertProductsTask = _context.Products
            .Where(product => product.Quantity == 0 || (product.MinStock > 0 && product.Quantity > 0 && product.Quantity < product.MinStock))
            .OrderBy(product => product.Quantity)
            .ThenBy(product => product.MinStock)
            .ThenBy(product => product.Name)
            .Take(6)
            .ToListAsync();
        var renewalWatchlistTask = _context.Licenses
            .Where(license => license.ExpiryDate.HasValue && license.ExpiryDate.Value <= renewalHorizon)
            .OrderBy(license => license.ExpiryDate)
            .ThenBy(license => license.SoftwareName)
            .Take(6)
            .ToListAsync();
        var recentOperationsTask = _context.OperationLogs
            .OrderByDescending(log => log.Timestamp)
            .Take(7)
            .ToListAsync();

        await Task.WhenAll(
            totalProductsTask,
            totalLicensesTask,
            averagePriceTask,
            averageStockTask,
            lowStockCountTask,
            outOfStockCountTask,
            expiredLicensesCountTask,
            expiringLicensesCountTask,
            assignedLicensesCountTask,
            favoriteProductsCountTask,
            recentChangesTodayCountTask,
            categoryDistributionTask,
            stockAlertProductsTask,
            renewalWatchlistTask,
            recentOperationsTask);

        var totalProducts = totalProductsTask.Result;
        var lowStockCount = lowStockCountTask.Result;
        var outOfStockCount = outOfStockCountTask.Result;
        var expiredLicensesCount = expiredLicensesCountTask.Result;
        var expiringLicensesCount = expiringLicensesCountTask.Result;
        var criticalAlertsCount = outOfStockCount + expiredLicensesCount;
        var warningAlertsCount = lowStockCount + expiringLicensesCount;

        var stockStatus = criticalAlertsCount > 0
            ? "Critical"
            : warningAlertsCount > 0
                ? "Watch"
                : totalProducts == 0
                    ? "Empty"
                    : "Stable";

        return new DashboardViewModel
        {
            TotalProducts = totalProducts,
            TotalLicenses = totalLicensesTask.Result,
            AveragePrice = averagePriceTask.Result ?? 0m,
            AverageStock = averageStockTask.Result ?? 0d,
            StockStatus = stockStatus,
            LowStockCount = lowStockCount,
            OutOfStockCount = outOfStockCount,
            HealthyStockCount = Math.Max(totalProducts - lowStockCount - outOfStockCount, 0),
            ExpiredLicensesCount = expiredLicensesCount,
            ExpiringLicensesCount = expiringLicensesCount,
            AssignedLicensesCount = assignedLicensesCountTask.Result,
            FavoriteProductsCount = favoriteProductsCountTask.Result,
            RecentChangesTodayCount = recentChangesTodayCountTask.Result,
            CriticalAlertsCount = criticalAlertsCount,
            WarningAlertsCount = warningAlertsCount,
            CategoryDistribution = categoryDistributionTask.Result.ToDictionary(item => item.Category, item => item.Count),
            StockAlertProducts = stockAlertProductsTask.Result,
            RenewalWatchlist = renewalWatchlistTask.Result,
            RecentOperations = recentOperationsTask.Result,
            LastUpdated = now
        };
    }
}
