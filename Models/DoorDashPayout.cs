using RestaurantERP.Helpers;

namespace RestaurantERP.Models;

public class DoorDashEntry
{
    public DateTime SaleDate { get; set; }

    public decimal? Sales { get; set; }
    public decimal? PayoutSales { get; set; }
    public decimal? Subtotal { get; set; }
    public decimal? Tax { get; set; }
    public decimal? CustomerFees { get; set; }
    public decimal? TaxOnCustomerFees { get; set; }
    public decimal? Commission { get; set; }
    public decimal? TaxOnCommission { get; set; }
    public decimal? MerchantFees { get; set; }
    public decimal? TaxOnMerchantFees { get; set; }
    public decimal? MarketingFees { get; set; }
    public decimal? CustomerDiscount { get; set; }
    public decimal? MarketingCredit { get; set; }
    public decimal? ErrorCharges { get; set; }
    public decimal? Adjustments { get; set; }
    public decimal? TotalGstReceived { get; set; }
    public decimal? AdFees { get; set; }
    public decimal? MonthlyCommission { get; set; }
    public decimal? MonthlyMarketingFees { get; set; }
    public decimal? GstPaidToDoorDash { get; set; }
    public decimal? PstPaidToDoorDash { get; set; }
    public decimal? PosSales { get; set; }
    public decimal? TipDiscount { get; set; }

    public decimal CommissionAndFees =>
        (Commission ?? 0) + (TaxOnCommission ?? 0) + (MerchantFees ?? 0) + (TaxOnMerchantFees ?? 0);

    public decimal MarketingSpend =>
        (MarketingFees ?? 0) + (CustomerDiscount ?? 0) - (MarketingCredit ?? 0);

    public decimal AmendmentsTotal => (ErrorCharges ?? 0) + (Adjustments ?? 0);

    public decimal NetTotal => (Sales ?? 0) - CommissionAndFees - MarketingSpend + AmendmentsTotal;

    public decimal PayoutNetTotal =>
        (Subtotal ?? 0) + (Tax ?? 0) - (CustomerFees ?? 0) - (TaxOnCustomerFees ?? 0);

    public decimal PosDifference => (Sales ?? 0) - (PosSales ?? 0);

    public decimal CommissionPercent
    {
        get
        {
            var sales = Sales ?? 0;
            if (sales == 0)
            {
                return 0;
            }

            return decimal.Round(CommissionAndFees / sales * 100m, 2, MidpointRounding.AwayFromZero);
        }
    }

    public bool HasAmount => Amounts().Any(amount => amount.HasValue);

    public bool AmountsOk => Amounts().All(amount => FieldRules.IsMoney(amount));

    public IEnumerable<decimal?> Amounts()
    {
        yield return Sales;
        yield return PayoutSales;
        yield return Subtotal;
        yield return Tax;
        yield return CustomerFees;
        yield return TaxOnCustomerFees;
        yield return Commission;
        yield return TaxOnCommission;
        yield return MerchantFees;
        yield return TaxOnMerchantFees;
        yield return MarketingFees;
        yield return CustomerDiscount;
        yield return MarketingCredit;
        yield return ErrorCharges;
        yield return Adjustments;
        yield return TotalGstReceived;
        yield return AdFees;
        yield return MonthlyCommission;
        yield return MonthlyMarketingFees;
        yield return GstPaidToDoorDash;
        yield return PstPaidToDoorDash;
        yield return PosSales;
        yield return TipDiscount;
    }
}

public class DoorDashPage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool StoreLocked { get; set; }
    public bool CanEdit { get; set; }
    public DateTime SaleDate { get; set; }
    public DoorDashEntry Entry { get; set; } = new();
    public RecentEntryList Recent { get; set; } = new();
}

public class DoorDashSaveInput
{
    public int StoreId { get; set; }
    public DoorDashEntry Entry { get; set; } = new();
}
