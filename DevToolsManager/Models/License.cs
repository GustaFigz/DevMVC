using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DevToolsManager.Models;

public class License
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string SoftwareName { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string LicenseKey { get; set; } = string.Empty;

    [StringLength(100)]
    public string? AssignedTo { get; set; }

    [StringLength(50)]
    public string? Version { get; set; }

    public LicenseStatus Status { get; set; } = LicenseStatus.Active;

    public DateTime? ExpiryDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public bool IsExpiringSoon =>
        ExpiryDate.HasValue &&
        ExpiryDate.Value > DateTime.UtcNow &&
        ExpiryDate.Value <= DateTime.UtcNow.AddDays(30);

    [NotMapped]
    public bool IsExpired =>
        ExpiryDate.HasValue && ExpiryDate.Value < DateTime.UtcNow;
}

public enum LicenseStatus { Active, Expired, Unused, Suspended }
