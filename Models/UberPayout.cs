using RestaurantERP.Helpers;

namespace RestaurantERP.Models;

public class UberEntry
{
    public DateTime SaleDate { get; set; }

    public decimal? GrossSales { get; set; }
    public decimal? Sales { get; set; }
    public decimal? TaxOnSales { get; set; }
    public decimal? Marketing { get; set; }
    public decimal? UberFee { get; set; }
    public decimal? DeliveryByUber { get; set; }
    public decimal? TaxOnDelivery { get; set; }
    public decimal? PickUp { get; set; }
    public decimal? TaxOnPickUp { get; set; }
    public decimal? Amendments { get; set; }

    public decimal? PayoutGrossSales { get; set; }
    public decimal? PayoutSales { get; set; }
    public decimal? PayoutTaxOnSales { get; set; }
    public decimal? PayoutMarketing { get; set; }
    public decimal? PayoutUberFees { get; set; }
    public decimal? PayoutDelivery { get; set; }
    public decimal? PayoutTaxOnDelivery { get; set; }
    public decimal? PayoutPickUp { get; set; }
    public decimal? PayoutTaxOnPickUp { get; set; }
    public decimal? PayoutAmendments { get; set; }

    public decimal? TotalGstReceived { get; set; }
    public decimal? InvoiceNetAmount { get; set; }
    public decimal? InvoiceGst { get; set; }
    public decimal? InvoicePst { get; set; }
    public decimal? PosSales { get; set; }
    public decimal? TipDiscount { get; set; }

    public decimal NetSales =>
        (GrossSales ?? 0) - (Marketing ?? 0) - (UberFee ?? 0) + (Amendments ?? 0);

    public decimal TotalPayouts =>
        (PayoutGrossSales ?? 0) - (PayoutMarketing ?? 0) - (PayoutUberFees ?? 0);

    public decimal AmendedPayout => TotalPayouts + (PayoutAmendments ?? 0);

    public decimal TotalAmountPayable =>
        (InvoiceNetAmount ?? 0) + (InvoiceGst ?? 0) + (InvoicePst ?? 0);

    public decimal PosDifference => (GrossSales ?? 0) - (PosSales ?? 0);

    public decimal CommissionPercent
    {
        get
        {
            var sales = Sales ?? 0;
            if (sales == 0)
            {
                return 0;
            }

            return decimal.Round((UberFee ?? 0) / sales * 100m, 2, MidpointRounding.AwayFromZero);
        }
    }

    public bool HasAmount => Amounts().Any(amount => amount.HasValue);

    public bool AmountsOk => Amounts().All(amount => FieldRules.IsMoney(amount));

    public IEnumerable<decimal?> Amounts()
    {
        yield return GrossSales;
        yield return Sales;
        yield return TaxOnSales;
        yield return Marketing;
        yield return UberFee;
        yield return DeliveryByUber;
        yield return TaxOnDelivery;
        yield return PickUp;
        yield return TaxOnPickUp;
        yield return Amendments;
        yield return PayoutGrossSales;
        yield return PayoutSales;
        yield return PayoutTaxOnSales;
        yield return PayoutMarketing;
        yield return PayoutUberFees;
        yield return PayoutDelivery;
        yield return PayoutTaxOnDelivery;
        yield return PayoutPickUp;
        yield return PayoutTaxOnPickUp;
        yield return PayoutAmendments;
        yield return TotalGstReceived;
        yield return InvoiceNetAmount;
        yield return InvoiceGst;
        yield return InvoicePst;
        yield return PosSales;
        yield return TipDiscount;
    }
}

public class UberPage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool StoreLocked { get; set; }
    public bool CanEdit { get; set; }
    public DateTime SaleDate { get; set; }
    public UberEntry Entry { get; set; } = new();
    public RecentEntryList Recent { get; set; } = new();
}

public class UberSaveInput
{
    public int StoreId { get; set; }
    public UberEntry Entry { get; set; } = new();
}
