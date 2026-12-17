using RestaurantERP.Helpers;

namespace RestaurantERP.Models;

public class SkipEntry
{
    public DateTime SaleDate { get; set; }

    public decimal? GrossEarnings { get; set; }
    public decimal? FoodBeverageTotal { get; set; }
    public decimal? GrossRevenueSubtotal { get; set; }
    public decimal? BagFees { get; set; }
    public decimal? Adjustments { get; set; }
    public decimal? NetworkAccess { get; set; }
    public decimal? FoodBeverageSalesTax { get; set; }
    public decimal? BagFeesSalesTax { get; set; }
    public decimal? PstHeld { get; set; }
    public decimal? TaxPaidByStore { get; set; }
    public decimal? Gst { get; set; }
    public decimal? TotalSettlement { get; set; }
    public decimal? TotalGstReceived { get; set; }
    public decimal? TotalPstReceived { get; set; }
    public decimal? PosSales { get; set; }
    public decimal? TipDiscount { get; set; }

    public decimal FoodBeverageTaxes => (GrossEarnings ?? 0) - (FoodBeverageTotal ?? 0);

    public decimal NetRevenue =>
        (GrossRevenueSubtotal ?? 0) + (BagFees ?? 0) + (Adjustments ?? 0) - (NetworkAccess ?? 0);

    public decimal PosDifference => (GrossEarnings ?? 0) - (PosSales ?? 0);

    public decimal CommissionPercent
    {
        get
        {
            var subtotal = GrossRevenueSubtotal ?? 0;
            if (subtotal == 0)
            {
                return 0;
            }

            return decimal.Round((NetworkAccess ?? 0) / subtotal * 100m, 2, MidpointRounding.AwayFromZero);
        }
    }

    public bool HasAmount => Amounts().Any(amount => amount.HasValue);

    public bool AmountsOk => Amounts().All(amount => FieldRules.IsMoney(amount));

    public IEnumerable<decimal?> Amounts()
    {
        yield return GrossEarnings;
        yield return FoodBeverageTotal;
        yield return GrossRevenueSubtotal;
        yield return BagFees;
        yield return Adjustments;
        yield return NetworkAccess;
        yield return FoodBeverageSalesTax;
        yield return BagFeesSalesTax;
        yield return PstHeld;
        yield return TaxPaidByStore;
        yield return Gst;
        yield return TotalSettlement;
        yield return TotalGstReceived;
        yield return TotalPstReceived;
        yield return PosSales;
        yield return TipDiscount;
    }
}

public class SkipPage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool StoreLocked { get; set; }
    public bool CanEdit { get; set; }
    public DateTime SaleDate { get; set; }
    public SkipEntry Entry { get; set; } = new();
    public RecentEntryList Recent { get; set; } = new();
}

public class SkipSaveInput
{
    public int StoreId { get; set; }
    public SkipEntry Entry { get; set; } = new();
}
