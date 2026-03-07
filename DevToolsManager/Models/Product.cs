using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DevToolsManager.Models;

public class Product
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Category { get; set; } = string.Empty;

    [Required, Range(0.01, 999999)]
    public decimal Price { get; set; }

    [Required, Range(0, 99999)]
    public int Quantity { get; set; }

    [Range(0, 99999)]
    public int MinStock { get; set; } = 5;

    [StringLength(100)]
    public string? Serial { get; set; }

    [StringLength(100)]
    public string? Location { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public string? ImagePath { get; set; }

    public bool IsFavorite { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public bool IsLowStock => Quantity > 0 && Quantity < MinStock && MinStock > 0;

    [NotMapped]
    public bool IsInStock => Quantity > 0;

    [NotMapped]
    public string PriceFormatted => Price.ToString("C2");

    [NotMapped]
    public string QuantityText => IsInStock ? Quantity.ToString() : "Out of Stock";
}
