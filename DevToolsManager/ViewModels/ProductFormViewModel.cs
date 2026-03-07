using System.ComponentModel.DataAnnotations;

namespace DevToolsManager.ViewModels;

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Product name is required")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Category is required")]
    [StringLength(50)]
    public string Category { get; set; } = string.Empty;

    public string? NewCategory { get; set; }

    [Required(ErrorMessage = "Price is required")]
    [Range(0.01, 999999, ErrorMessage = "Price must be between 0.01 and 999999")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "Quantity is required")]
    [Range(0, 99999)]
    public int Quantity { get; set; }

    [Range(0, 99999)]
    public int MinStock { get; set; } = 5;

    [StringLength(100)]
    public string? Serial { get; set; }

    [StringLength(100)]
    public string? Location { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public string? ExistingImagePath { get; set; }

    public IEnumerable<string> Categories { get; set; } = Enumerable.Empty<string>();
}
