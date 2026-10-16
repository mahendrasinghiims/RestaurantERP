using System.ComponentModel.DataAnnotations;

namespace RestaurantERP.Models;

public class Store
{
    public int StoreId { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Store code")]
    public string StoreCode { get; set; } = string.Empty;

    [Required, StringLength(120)]
    [Display(Name = "Store name")]
    public string StoreName { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(80)]
    public string? City { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}
