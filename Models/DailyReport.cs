using System.ComponentModel.DataAnnotations;

namespace RestaurantERP.Models;

public class DailyReport
{
    public int ReportId { get; set; }

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Select a store.")]
    [Display(Name = "Store")]
    public int StoreId { get; set; }

    public string? StoreCode { get; set; }
    public string? StoreName { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Report date")]
    public DateTime ReportDate { get; set; } = DateTime.Today;

    public string Status { get; set; } = ReportStatuses.Draft;

    [Display(Name = "Opening cash")]
    public decimal OpeningCash { get; set; }

    [Display(Name = "Guest count")]
    public int GuestCount { get; set; }

    [Display(Name = "Dine-in sales")]
    public decimal DineInSales { get; set; }

    [Display(Name = "Takeaway sales")]
    public decimal TakeawaySales { get; set; }

    [Display(Name = "Delivery sales")]
    public decimal DeliverySales { get; set; }

    [Display(Name = "Other sales")]
    public decimal OtherSales { get; set; }

    [Display(Name = "Cash collected")]
    public decimal CashCollected { get; set; }

    [Display(Name = "Card collected")]
    public decimal CardCollected { get; set; }

    [Display(Name = "UPI collected")]
    public decimal UpiCollected { get; set; }

    [Display(Name = "Other collected")]
    public decimal OtherCollected { get; set; }

    [Display(Name = "Discounts")]
    public decimal DiscountAmount { get; set; }

    [Display(Name = "Complimentary")]
    public decimal ComplimentaryAmount { get; set; }

    [Display(Name = "Petty expenses")]
    public decimal PettyExpenses { get; set; }

    [Display(Name = "Closing cash")]
    public decimal ClosingCash { get; set; }

    [StringLength(500)]
    public string? Remarks { get; set; }

    [Display(Name = "DEO remarks")]
    [StringLength(500)]
    public string? DeoRemarks { get; set; }

    [Display(Name = "Auditor remarks")]
    [StringLength(500)]
    public string? AuditorRemarks { get; set; }

    public int EnteredBy { get; set; }
    public string? EnteredByName { get; set; }
    public DateTime EnteredAt { get; set; }
    public int? VerifiedBy { get; set; }
    public string? VerifiedByName { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public int? AuditedBy { get; set; }
    public string? AuditedByName { get; set; }
    public DateTime? AuditedAt { get; set; }
    public int? ConsolidatedBy { get; set; }
    public string? ConsolidatedByName { get; set; }
    public DateTime? ConsolidatedAt { get; set; }
    public bool IsLocked { get; set; }
    public int? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public decimal TotalSales { get; set; }
    public decimal TotalCollected { get; set; }
    public decimal ExpectedClosingCash { get; set; }
}
