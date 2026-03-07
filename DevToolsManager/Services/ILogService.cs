using DevToolsManager.Models;

namespace DevToolsManager.Services;

public interface ILogService
{
    Task LogAsync(string operation, string entityType, string entityName, string? details, string? username);
    Task<(IEnumerable<OperationLog> Logs, int TotalCount)> GetLogsAsync(int page, int pageSize);
    Task ClearLogsAsync();
}
