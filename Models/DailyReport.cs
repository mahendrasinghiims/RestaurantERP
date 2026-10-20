using System.ComponentModel.DataAnnotations;
using RestaurantERP.Helpers;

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

    [Money]
    [Display(Name = "Opening cash")]
    public decimal OpeningCash { get; set; }

    [Range(0, 999999, ErrorMessage = "Guest count must be a whole number from 0 to 999,999.")]
    [Display(Name = "Guest count")]
    public int GuestCount { get; set; }

    [Money]
    [Display(Name = "Dine-in sales")]
    public decimal DineInSales { get; set; }

    [Money]
    [Display(Name = "Takeaway sales")]
    public decimal TakeawaySales { get; set; }

    [Money]
    [Display(Name = "Delivery sales")]
    public decimal DeliverySales { get; set; }

    [Money]
    [Display(Name = "Other sales")]
    public decimal OtherSales { get; set; }

    [Money]
    [Display(Name = "Cash collected")]
    public decimal CashCollected { get; set; }

    [Money]
    [Display(Name = "Card collected")]
    public decimal CardCollected { get; set; }

    [Money]
    [Display(Name = "UPI collected")]
    public decimal UpiCollected { get; set; }

    [Money]
    [Display(Name = "Other collected")]
    public decimal OtherCollected { get; set; }

    [Money]
    [Display(Name = "Discounts")]
    public decimal DiscountAmount { get; set; }

    [Money]
    [Display(Name = "Complimentary")]
    public decimal ComplimentaryAmount { get; set; }

    [Money]
    [Display(Name = "Petty expenses")]
    public decimal PettyExpenses { get; set; }

    [Money]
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
