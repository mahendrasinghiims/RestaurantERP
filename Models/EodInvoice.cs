using System.ComponentModel.DataAnnotations;
using RestaurantERP.Helpers;

namespace RestaurantERP.Models;

public class Vendor
{
    public int VendorId { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Vendor code")]
    public string VendorCode { get; set; } = string.Empty;

    [Required, StringLength(120)]
    [Display(Name = "Vendor name")]
    public string VendorName { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Address { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class EodInvoiceEntry
{
    public int EodInvoiceId { get; set; }
    public string ReceiptNo { get; set; } = string.Empty;
    public DateTime ReceiptDate { get; set; }

    [StringLength(40)]
    public string? InvoiceNo { get; set; }

    [OptionalDate]
    [DataType(DataType.Date)]
    public DateTime? InvoiceDate { get; set; }

    [StringLength(40)]
    public string? DeliveryDocumentNo { get; set; }

    [OptionalDate]
    [DataType(DataType.Date)]
    public DateTime? DeliveryDate { get; set; }

    public int? VendorId { get; set; }

    public int? EodFileId { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [Money(AllowNegative = false)]
    public decimal? InvoiceAmount { get; set; }

    [Money(AllowNegative = false)]
    public decimal? InvoiceGstAmount { get; set; }
    public int? CheckedByUserId { get; set; }
    public int? VerifiedByUserId { get; set; }

    public decimal TotalInvoiceAmount => (InvoiceAmount ?? 0m) + (InvoiceGstAmount ?? 0m);
}

public class EodInvoiceListItem
{
    public int EodInvoiceId { get; set; }
    public string ReceiptNo { get; set; } = string.Empty;
    public string? InvoiceNo { get; set; }
    public int? EodFileId { get; set; }
    public string? VendorName { get; set; }
    public decimal? InvoiceAmount { get; set; }
    public decimal? InvoiceGstAmount { get; set; }
    public decimal TotalInvoiceAmount => (InvoiceAmount ?? 0m) + (InvoiceGstAmount ?? 0m);
    public string Label => string.IsNullOrWhiteSpace(InvoiceNo) ? ReceiptNo : InvoiceNo!;
}

public class EodInvoicePage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool StoreLocked { get; set; }
    public bool CanEdit { get; set; }
    public DateTime ReceiptDate { get; set; }
    public EodInvoiceEntry Entry { get; set; } = new();
    public IReadOnlyList<EodInvoiceListItem> Invoices { get; set; } = [];
    public IReadOnlyList<EodFileItem> PurchaseFiles { get; set; } = [];
    public IReadOnlyList<Vendor> Vendors { get; set; } = [];
    public IReadOnlyList<AppUser> Staff { get; set; } = [];
    public IReadOnlyList<EodAttachmentGroup> Attachments { get; set; } = [];
}
