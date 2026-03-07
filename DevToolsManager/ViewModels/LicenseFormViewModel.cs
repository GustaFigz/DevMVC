using System.ComponentModel.DataAnnotations;
using DevToolsManager.Models;

namespace DevToolsManager.ViewModels;

public class LicenseFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Software name is required")]
    [StringLength(100)]
    public string SoftwareName { get; set; } = string.Empty;

    [Required(ErrorMessage = "License key is required")]
    [StringLength(200)]
    public string LicenseKey { get; set; } = string.Empty;

    [StringLength(100)]
    public string? AssignedTo { get; set; }

    [StringLength(50)]
    public string? Version { get; set; }

    public LicenseStatus Status { get; set; } = LicenseStatus.Active;

    [DataType(DataType.Date)]
    public DateTime? ExpiryDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
