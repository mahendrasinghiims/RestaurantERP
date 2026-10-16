namespace RestaurantERP.Models;

public class DiscountSummaryEntry
{
    public DateTime SaleDate { get; set; }
    public decimal? Staff25 { get; set; }
    public decimal? Staff50 { get; set; }
    public decimal? Staff100 { get; set; }
    public decimal? Vip10 { get; set; }
    public decimal? ServicePei { get; set; }
    public decimal? ManagerMeal { get; set; }
    public decimal? HouseCoupon { get; set; }
    public decimal? RegionalCoupon { get; set; }
    public decimal? FohWasteFood { get; set; }
    public decimal? OpenDiscount { get; set; }
    public decimal? RpiPizzaOnMe { get; set; }
    public decimal? Comp100 { get; set; }
    public decimal? Liquor { get; set; }
    public decimal? WasteLiquor100 { get; set; }
    public decimal? HohWasteFood { get; set; }
    public string? Remarks { get; set; }

    public decimal TotalDiscount =>
        (Staff25 ?? 0) + (Staff50 ?? 0) + (Staff100 ?? 0) + (Vip10 ?? 0) + (ServicePei ?? 0)
        + (ManagerMeal ?? 0) + (HouseCoupon ?? 0) + (RegionalCoupon ?? 0) + (FohWasteFood ?? 0)
        + (OpenDiscount ?? 0) + (RpiPizzaOnMe ?? 0) + (Comp100 ?? 0) + (Liquor ?? 0)
        + (WasteLiquor100 ?? 0) + (HohWasteFood ?? 0);
}

public class DiscountSummaryPage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool StoreLocked { get; set; }
    public bool CanEdit { get; set; }
    public DateTime SaleDate { get; set; }
    public DiscountSummaryEntry Entry { get; set; } = new();
}

public class DiscountSummarySaveInput
{
    public int StoreId { get; set; }
    public DiscountSummaryEntry Entry { get; set; } = new();
}
