using DevToolsManager.Data;
using DevToolsManager.Models;
using Microsoft.EntityFrameworkCore;

namespace DevToolsManager.Services;

public class LogService : ILogService
{
    private readonly AppDbContext _context;

    public LogService(AppDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(string operation, string entityType, string entityName, string? details, string? username)
    {
        var log = new OperationLog
        {
            Operation = operation,
            EntityType = entityType,
            EntityName = entityName,
            Details = details,
            Username = username,
            Timestamp = DateTime.UtcNow
        };

        _context.OperationLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task<(IEnumerable<OperationLog> Logs, int TotalCount)> GetLogsAsync(int page, int pageSize)
    {
        var totalCount = await _context.OperationLogs.CountAsync();

        var logs = await _context.OperationLogs
            .OrderByDescending(l => l.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (logs, totalCount);
    }

    public async Task ClearLogsAsync()
    {
        _context.OperationLogs.RemoveRange(_context.OperationLogs);
        await _context.SaveChangesAsync();
    }
}
