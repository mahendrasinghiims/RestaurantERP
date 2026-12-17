using System.ComponentModel.DataAnnotations;
using RestaurantERP.Helpers;

namespace RestaurantERP.Models;

public class EodAttachmentGroup
{
    public int Number { get; set; }
    public string ReportName { get; set; } = string.Empty;
    public IReadOnlyList<EodFileItem> Files { get; set; } = [];
}

public static class EodMandatoryReports
{
    public static readonly IReadOnlyList<(string Name, string[] Matches)> All =
    [
        ("Daily Sales Report", ["Daily Sales Report"]),
        ("Manager Activity Deletion Report", ["Manager Activity deletion report", "Manager Activity Deletion Report"]),
        ("Manager Activity Discount Report", ["Manager Activity discount report", "Manager Activity Discount Report"]),
        ("Manager Activity Report", ["Manager Activity Report"]),
        ("Manager Activity Overring Report", ["Manager Activity overring Report", "Manager Activity Overring Report"]),
        ("Cashier Reconciliation Report", ["Cashier Reconciliation report", "Cashier Reconciliation Report"]),
        ("Sales Journal Report", ["Sales Journal Report"]),
        ("Sales Journal Report – Bartender", ["Sales Journal Report - Bar Tender", "Sales Journal Report - Bartender", "Sales Journal Report – Bartender"]),
        ("Time Report", ["Time report", "Time Report"])
    ];

    public static bool Matches(string? reportType, string[] names)
        => names.Any(name => string.Equals(reportType?.Trim(), name, StringComparison.OrdinalIgnoreCase));

    public static bool IsListed(string? reportType)
        => All.Any(report => Matches(reportType, report.Matches));

    public static IReadOnlyList<string> Pending(IEnumerable<EodFileItem> files)
    {
        var uploaded = files.ToList();
        return All
            .Where(report => !uploaded.Any(file => Matches(file.ReportType, report.Matches)))
            .Select(report => report.Name)
            .ToList();
    }
}

public static class EodInvoiceReports
{
    public static readonly IReadOnlyList<(string Name, string[] Matches)> All =
    [
        ("Purchase Invoice", ["Purchase Invoice"]),
        ("Return Invoice", ["Return Invoice"]),
        ("Credit Invoice", ["Credit Invoice"])
    ];

    public static bool IsInvoice(string? reportType)
        => All.Any(report => EodMandatoryReports.Matches(reportType, report.Matches));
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

public static class EodSaleTypes
{
    public static readonly IReadOnlyList<(string Name, int SortOrder)> All =
    [
        ("Restaurant", 10),
        ("Skip", 20),
        ("Doordash", 30),
        ("Uber", 40)
    ];

    public static List<EodSaleLine> Normalize(IEnumerable<EodSaleLine>? posted, decimal legacyTotalSale = 0, bool useLegacyTotal = false)
    {
        var byType = (posted ?? [])
            .Where(line => !string.IsNullOrWhiteSpace(line.SaleType))
            .GroupBy(line => line.SaleType.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Last(), StringComparer.OrdinalIgnoreCase);

        return All.Select(type =>
        {
            if (byType.TryGetValue(type.Name, out var line))
            {
                return new EodSaleLine
                {
                    SaleType = type.Name,
                    SortOrder = type.SortOrder,
                    NetSale = line.NetSale,
                    Gst = line.Gst,
                    Pst = line.Pst
                };
            }

            return new EodSaleLine
            {
                SaleType = type.Name,
                SortOrder = type.SortOrder,
                NetSale = useLegacyTotal && type.Name == "Restaurant" ? legacyTotalSale : 0m
            };
        }).ToList();
    }
}

public class EodSaleLine
{
    public string SaleType { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public decimal NetSale { get; set; }
    public decimal Gst { get; set; }
    public decimal Pst { get; set; }
    public decimal LineTotal => NetSale + Gst + Pst;
}

public class EodPreparationPage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }

    [DataType(DataType.Date)]
    public DateTime EodDate { get; set; }

    [Display(Name = "Total sale")]
    public decimal TotalSale { get; set; }

    public IReadOnlyList<EodSaleLine> Sales { get; set; } = EodSaleTypes.Normalize(null);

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
    public List<EodSaleLine> Sales { get; set; } = [];
    public bool NoSale { get; set; }

    [StringLength(1000)]
    public string? GeneralComment { get; set; }

    public bool DocumentsDeclared { get; set; }
    public bool IsFailure { get; set; }
}

public static class EodPreparationRules
{
    public static IReadOnlyList<(string? Field, string Message)> Validate(EodPreparationPage page, bool requireMandatoryReports)
    {
        var errors = new List<(string? Field, string Message)>();
        if (!page.DocumentsDeclared)
        {
            errors.Add(("DocumentsDeclared",
                "You did not declare that all relevant documents have been scanned and placed on cloud for data entry."));
        }

        foreach (var line in page.Sales)
        {
            if (!FieldRules.IsMoney(line.NetSale, allowNegative: false))
            {
                errors.Add((null, $"{line.SaleType} net sale: {FieldRules.PositiveMoneyMessage}"));
            }

            if (!FieldRules.IsMoney(line.Gst, allowNegative: false))
            {
                errors.Add((null, $"{line.SaleType} GST: {FieldRules.PositiveMoneyMessage}"));
            }

            if (!FieldRules.IsMoney(line.Pst, allowNegative: false))
            {
                errors.Add((null, $"{line.SaleType} PST: {FieldRules.PositiveMoneyMessage}"));
            }
        }

        if (!FieldRules.IsMoney(page.TotalSale, allowNegative: false) || (!page.NoSale && page.TotalSale <= 0))
        {
            errors.Add((null, page.NoSale
                ? "Sales total must be from 0 to 99,999,999.99 with up to 2 decimal places."
                : "Enter the sales. The total must be from 0.01 to 99,999,999.99."));
        }

        if (!page.NoSale && requireMandatoryReports)
        {
            var pending = EodMandatoryReports.Pending(page.Files);
            if (pending.Count > 0)
            {
                errors.Add((null,
                    "EOD Preparation was not saved. Attach these mandatory reports: " + string.Join(", ", pending) + "."));
            }
        }
        else if (!page.NoSale && page.Files.Count == 0)
        {
            errors.Add((null, "Attach at least one report, or mark the day as no sale."));
        }

        return errors;
    }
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
