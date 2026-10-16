using System.ComponentModel.DataAnnotations;

namespace RestaurantERP.Models;

public static class EodReportCatalog
{
    public static readonly string[] All =
    [
        "Daily Sales Report",
        "Manager Activity deletion report",
        "Manager Activity discount report",
        "Manager Activity Report",
        "Manager Activity overring Report",
        "Cashier Reconciliation report",
        "Sales Journal Report",
        "Sales Journal Report - Bar Tender",
        "Time report",
        "TD Merchandise report",
        "Skip the dishes sales report",
        "Skip the dishes settlement report",
        "Doordash sales report",
        "Doordash settlement report",
        "Uber sales Report",
        "Uber settlement report"
    ];

    public static bool Contains(string? reportType)
        => All.Contains(reportType, StringComparer.OrdinalIgnoreCase);

    public static string FileToken(string reportType)
    {
        var chars = reportType.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray();
        var token = new string(chars);
        while (token.Contains("__", StringComparison.Ordinal))
        {
            token = token.Replace("__", "_", StringComparison.Ordinal);
        }

        return token.Trim('_');
    }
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
