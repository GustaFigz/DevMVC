using System.Diagnostics;
using DevToolsManager.Models;
using DevToolsManager.Services;
using DevToolsManager.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DevToolsManager.Controllers;

public class HomeController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly ILogger<HomeController> _logger;

    public HomeController(IDashboardService dashboardService, ILogger<HomeController> logger)
    {
        _dashboardService = dashboardService;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Dashboard";
        var stats = await _dashboardService.GetStatsAsync();
        return View(stats);
    }

    [HttpGet("home/stats-json")]
    public async Task<IActionResult> StatsJson()
    {
        try
        {
            var stats = await _dashboardService.GetStatsAsync();
            var lastUpdatedLocal = stats.LastUpdated.ToLocalTime();

            return Json(new
            {
                summary = new
                {
                    totalProducts = stats.TotalProducts,
                    totalLicenses = stats.TotalLicenses,
                    lowStockCount = stats.LowStockCount,
                    outOfStockCount = stats.OutOfStockCount,
                    stockAttentionCount = stats.LowStockCount + stats.OutOfStockCount,
                    healthyStockCount = stats.HealthyStockCount,
                    expiredLicensesCount = stats.ExpiredLicensesCount,
                    expiringLicensesCount = stats.ExpiringLicensesCount,
                    renewalPressureCount = stats.ExpiredLicensesCount + stats.ExpiringLicensesCount,
                    assignedLicensesCount = stats.AssignedLicensesCount,
                    unassignedLicensesCount = Math.Max(stats.TotalLicenses - stats.AssignedLicensesCount, 0),
                    favoriteProductsCount = stats.FavoriteProductsCount,
                    recentChangesTodayCount = stats.RecentChangesTodayCount,
                    criticalAlertsCount = stats.CriticalAlertsCount,
                    warningAlertsCount = stats.WarningAlertsCount,
                    stockStatus = stats.StockStatus,
                    averagePriceDisplay = stats.AveragePrice.ToString("C0"),
                    averageStockDisplay = stats.AverageStock.ToString("F1"),
                    boardTone = GetBoardTone(stats),
                    boardLabel = GetBoardLabel(stats),
                    boardCopy = GetBoardCopy(stats),
                    focusSummaryAll = GetFocusSummary("all", stats),
                    lastUpdatedIso = lastUpdatedLocal.ToString("O"),
                    lastUpdatedLabel = lastUpdatedLocal.ToString("MMM dd, yyyy 'at' HH:mm"),
                    lastUpdatedTime = lastUpdatedLocal.ToString("HH:mm")
                },
                categoryDistribution = new
                {
                    labels = stats.CategoryDistribution.Keys.ToArray(),
                    counts = stats.CategoryDistribution.Values.ToArray()
                },
                stockAlerts = stats.StockAlertProducts.Select(product => new
                {
                    id = product.Id,
                    name = product.Name,
                    category = product.Category,
                    location = string.IsNullOrWhiteSpace(product.Location) ? "Location not set" : product.Location,
                    quantityLabel = product.Quantity == 0 ? "0 available" : $"{product.Quantity} available",
                    minStock = product.MinStock,
                    state = product.Quantity == 0 ? "critical" : "warning",
                    stateLabel = product.Quantity == 0 ? "Unavailable" : "Low stock",
                    href = Url.Action("Edit", "Inventory", new { id = product.Id }) ?? $"/inventory/edit/{product.Id}"
                }),
                renewals = stats.RenewalWatchlist.Select(license => new
                {
                    id = license.Id,
                    softwareName = license.SoftwareName,
                    assignedTo = string.IsNullOrWhiteSpace(license.AssignedTo) ? "Unassigned" : license.AssignedTo,
                    maskedKey = MaskLicenseKey(license.LicenseKey),
                    expiryLabel = license.ExpiryDate.HasValue ? license.ExpiryDate.Value.ToLocalTime().ToString("MMM dd, yyyy") : "Perpetual",
                    state = license.IsExpired ? "critical" : "warning",
                    statusLabel = license.IsExpired ? "Expired" : "Expiring soon",
                    href = Url.Action("Edit", "Licenses", new { id = license.Id }) ?? $"/licenses/edit/{license.Id}"
                }),
                recentOperations = stats.RecentOperations.Select(operation => new
                {
                    operation = operation.Operation,
                    entityType = operation.EntityType,
                    entityName = operation.EntityName,
                    details = operation.Details,
                    username = string.IsNullOrWhiteSpace(operation.Username) ? "System" : operation.Username,
                    timeLabel = operation.Timestamp.ToLocalTime().ToString("HH:mm"),
                    dateLabel = operation.Timestamp.ToLocalTime().ToString("MMM dd"),
                    icon = GetOperationIcon(operation.Operation),
                    badge = GetOperationBadge(operation.Operation),
                    label = GetOperationLabel(operation.Operation)
                })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to refresh dashboard stats.");
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                message = "Unable to refresh dashboard data right now."
            });
        }
    }

    [HttpGet("privacy")]
    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [HttpGet("home/error")]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }

    private static string GetBoardTone(DashboardViewModel stats) => stats.CriticalAlertsCount > 0
        ? "critical"
        : stats.WarningAlertsCount > 0
            ? "warning"
            : "stable";

    private static string GetBoardLabel(DashboardViewModel stats) => stats.CriticalAlertsCount > 0
        ? "Escalate today"
        : stats.WarningAlertsCount > 0
            ? "Needs review"
            : "Stable baseline";

    private static string GetBoardCopy(DashboardViewModel stats)
    {
        if (stats.CriticalAlertsCount > 0)
        {
            return "Out-of-stock products or expired licenses need attention now.";
        }

        if (stats.WarningAlertsCount > 0)
        {
            return "Watch thresholds and upcoming renewals before they become blockers.";
        }

        return "Stock and licensing are operating inside expected thresholds.";
    }

    private static string GetFocusSummary(string focus, DashboardViewModel stats)
    {
        return focus.ToLowerInvariant() switch
        {
            "stock" => stats.OutOfStockCount > 0
                ? $"{stats.OutOfStockCount} product{(stats.OutOfStockCount == 1 ? string.Empty : "s")} unavailable right now."
                : stats.LowStockCount > 0
                    ? $"{stats.LowStockCount} product{(stats.LowStockCount == 1 ? string.Empty : "s")} are below threshold."
                    : "Stock posture is stable right now.",
            "renewals" => stats.ExpiredLicensesCount > 0
                ? $"{stats.ExpiredLicensesCount} expired license{(stats.ExpiredLicensesCount == 1 ? string.Empty : "s")} need immediate follow-up."
                : stats.ExpiringLicensesCount > 0
                    ? $"{stats.ExpiringLicensesCount} license{(stats.ExpiringLicensesCount == 1 ? string.Empty : "s")} are close to renewal."
                    : "Renewal pressure is under control.",
            "activity" => stats.RecentChangesTodayCount > 0
                ? $"{stats.RecentChangesTodayCount} change{(stats.RecentChangesTodayCount == 1 ? string.Empty : "s")} landed in the last 24 hours."
                : "No recent operational changes were logged in the last 24 hours.",
            _ => stats.CriticalAlertsCount > 0
                ? $"{stats.CriticalAlertsCount} critical alert{(stats.CriticalAlertsCount == 1 ? string.Empty : "s")} are active now."
                : stats.WarningAlertsCount > 0
                    ? $"{stats.WarningAlertsCount} follow-up item{(stats.WarningAlertsCount == 1 ? string.Empty : "s")} are queued next."
                    : "No urgent alerts are open right now."
        };
    }

    private static string MaskLicenseKey(string licenseKey)
    {
        if (string.IsNullOrWhiteSpace(licenseKey))
        {
            return "****-****";
        }

        return licenseKey.Length >= 8
            ? licenseKey[..4] + "-" + licenseKey.Substring(4, 4) + "-****"
            : "****-****";
    }

    private static string GetOperationIcon(string operation) => operation.ToLowerInvariant() switch
    {
        "add" => "fa-plus",
        "edit" => "fa-pen",
        "delete" => "fa-trash",
        "import" => "fa-upload",
        _ => "fa-circle-info"
    };

    private static string GetOperationBadge(string operation) => operation.ToLowerInvariant() switch
    {
        "add" => "dt-history-badge-success",
        "edit" => "dt-history-badge-info",
        "delete" => "dt-history-badge-danger",
        "import" => "dt-history-badge-purple",
        _ => "dt-history-badge-warning"
    };

    private static string GetOperationLabel(string operation) => operation.ToLowerInvariant() switch
    {
        "add" => "Added",
        "edit" => "Edited",
        "delete" => "Deleted",
        "import" => "Imported",
        _ => operation
    };
}
