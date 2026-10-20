using System.ComponentModel.DataAnnotations;

namespace RestaurantERP.Models;

public class EodAttachmentGroup
{
    public int Number { get; set; }
    public string ReportName { get; set; } = string.Empty;
    public IReadOnlyList<EodFileItem> Files { get; set; } = [];
}

public class EodFileItem
{
    public int EodFileId { get; set; }
    public int StoreId { get; set; }
    public DateTime EodDate { get; set; }
    public string ReportType { get; set; } = string.Empty;
    public string SaleLink { get; set; } = string.Empty;
    public string PhysicalName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? WebUrl { get; set; }
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class EodPreparationPage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }

    [DataType(DataType.Date)]
    public DateTime EodDate { get; set; }

    [Display(Name = "Total sale")]
    public decimal TotalSale { get; set; }

    [Display(Name = "No sale")]
    public bool NoSale { get; set; }

    [Display(Name = "General comment")]
    [StringLength(1000)]
    public string? GeneralComment { get; set; }

    public bool DocumentsDeclared { get; set; }
    public bool IsFailure { get; set; }
    public bool IsLocked { get; set; }
    public bool CanEdit { get; set; }
    public bool StoreLocked { get; set; }
    public IReadOnlyList<EodFileItem> Files { get; set; } = [];
    public IReadOnlyList<string> ReportTypes { get; set; } = [];
}

public class EodSaveInput
{
    public int StoreId { get; set; }

    [DataType(DataType.Date)]
    public DateTime EodDate { get; set; }

    public decimal TotalSale { get; set; }
    public bool NoSale { get; set; }

    [StringLength(1000)]
    public string? GeneralComment { get; set; }

    public bool DocumentsDeclared { get; set; }
    public bool IsFailure { get; set; }
}

public class EodAttachInput
{
    public int StoreId { get; set; }

    [DataType(DataType.Date)]
    public DateTime EodDate { get; set; }

    [Required]
    public string ReportType { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}
