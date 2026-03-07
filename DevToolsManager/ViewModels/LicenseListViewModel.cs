using DevToolsManager.Models;

namespace DevToolsManager.ViewModels;

public class LicenseListViewModel
{
    public IEnumerable<License> Licenses { get; set; } = Enumerable.Empty<License>();
    public string SearchTerm { get; set; } = string.Empty;
    public string StatusFilter { get; set; } = string.Empty;
    public string AssignmentFilter { get; set; } = string.Empty;
    public int ActiveFilterCount { get; set; }
    public int TotalLicenseCount { get; set; }
    public int TotalExpiredCount { get; set; }
    public int TotalExpiringCount { get; set; }
    public int TotalPerpetualCount { get; set; }
    public int TotalAssignedCount { get; set; }
    public int TotalUnassignedCount { get; set; }
    public int TotalHealthyActiveCount { get; set; }
}
