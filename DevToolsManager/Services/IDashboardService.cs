using DevToolsManager.ViewModels;

namespace DevToolsManager.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetStatsAsync();
}
