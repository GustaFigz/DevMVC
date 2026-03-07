namespace DevToolsManager.Models;

public class OperationLog
{
    public int Id { get; set; }
    public string Operation { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? Username { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}
