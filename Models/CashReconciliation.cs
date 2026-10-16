namespace RestaurantERP.Models;

public class CashReconciliationEntry
{
    public int Index { get; set; }
    public DateTime SaleDate { get; set; }
    public decimal? TotalSalesPerPcs { get; set; }
    public decimal? Hst { get; set; }
    public decimal? VisaGiftSales { get; set; }
    public decimal? AmexSales { get; set; }
    public decimal? DrSales { get; set; }
    public decimal? McSales { get; set; }
    public decimal? DbSales { get; set; }
    public decimal? DineInCash { get; set; }
    public decimal? GiftCard { get; set; }
    public decimal? DoorDash { get; set; }
    public decimal? Skip { get; set; }
    public decimal? Uber { get; set; }
    public decimal? PciCredit { get; set; }
    public decimal? DebitCard { get; set; }
    public decimal? VisaMc { get; set; }
    public decimal? AmexCard { get; set; }
    public decimal? GiftCardDeposit { get; set; }
    public decimal? DoorDashDeposit { get; set; }
    public decimal? SkipDeposit { get; set; }
    public decimal? UberDeposit { get; set; }
    public decimal? HstPaid { get; set; }
    public decimal? Tips { get; set; }
    public decimal? GiftCardSales { get; set; }
    public decimal? DepositPerPcs { get; set; }
    public decimal? OverShort { get; set; }
    public decimal? PettyCashRec { get; set; }
    public decimal? ChangedPrice { get; set; }
    public decimal? CashRefund { get; set; }

    public bool HasAmount => CashReconFields.All.Any(field => field.Get(this).HasValue);
}

public class CashReconciliationPage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool StoreLocked { get; set; }
    public bool CanEdit { get; set; }
    public DateTime SaleDate { get; set; }
    public CashReconciliationEntry Entry { get; set; } = new();
}

public class CashReconciliationSaveInput
{
    public int StoreId { get; set; }
    public CashReconciliationEntry Entry { get; set; } = new();
}

public sealed class CashReconField
{
    public CashReconField(string key, string label, Func<CashReconciliationEntry, decimal?> get, Action<CashReconciliationEntry, decimal?> set)
    {
        Key = key;
        Label = label;
        Get = get;
        Set = set;
    }

    public string Key { get; }
    public string Label { get; }
    public Func<CashReconciliationEntry, decimal?> Get { get; }
    public Action<CashReconciliationEntry, decimal?> Set { get; }
}

public static class CashReconFields
{
    public static readonly CashReconField[] All =
    [
        Field("TotalSalesPerPcs", "Total Sales Per Pcs", e => e.TotalSalesPerPcs, (e, v) => e.TotalSalesPerPcs = v),
        Field("Hst", "HST", e => e.Hst, (e, v) => e.Hst = v),
        Field("VisaGiftSales", "VISA/GIFT SALES", e => e.VisaGiftSales, (e, v) => e.VisaGiftSales = v),
        Field("AmexSales", "AMEX SALES", e => e.AmexSales, (e, v) => e.AmexSales = v),
        Field("DrSales", "DR SALES", e => e.DrSales, (e, v) => e.DrSales = v),
        Field("McSales", "MC SALES", e => e.McSales, (e, v) => e.McSales = v),
        Field("DbSales", "DB SALES", e => e.DbSales, (e, v) => e.DbSales = v),
        Field("DineInCash", "DINE IN CASH", e => e.DineInCash, (e, v) => e.DineInCash = v),
        Field("GiftCard", "GIFT CARD", e => e.GiftCard, (e, v) => e.GiftCard = v),
        Field("DoorDash", "DOOR DASH", e => e.DoorDash, (e, v) => e.DoorDash = v),
        Field("Skip", "SKIP", e => e.Skip, (e, v) => e.Skip = v),
        Field("Uber", "UBER", e => e.Uber, (e, v) => e.Uber = v),
        Field("PciCredit", "PCI CREDIT", e => e.PciCredit, (e, v) => e.PciCredit = v),
        Field("DebitCard", "DEBIT CARD", e => e.DebitCard, (e, v) => e.DebitCard = v),
        Field("VisaMc", "VISA/MC", e => e.VisaMc, (e, v) => e.VisaMc = v),
        Field("AmexCard", "AMEX CARD", e => e.AmexCard, (e, v) => e.AmexCard = v),
        Field("GiftCardDeposit", "GIFT CARD", e => e.GiftCardDeposit, (e, v) => e.GiftCardDeposit = v),
        Field("DoorDashDeposit", "DOORDASH", e => e.DoorDashDeposit, (e, v) => e.DoorDashDeposit = v),
        Field("SkipDeposit", "SKIP", e => e.SkipDeposit, (e, v) => e.SkipDeposit = v),
        Field("UberDeposit", "UBER", e => e.UberDeposit, (e, v) => e.UberDeposit = v),
        Field("HstPaid", "HST PAID", e => e.HstPaid, (e, v) => e.HstPaid = v),
        Field("Tips", "TIPS", e => e.Tips, (e, v) => e.Tips = v),
        Field("GiftCardSales", "GIFT CARD SALES", e => e.GiftCardSales, (e, v) => e.GiftCardSales = v),
        Field("DepositPerPcs", "Deposit Per Pcs", e => e.DepositPerPcs, (e, v) => e.DepositPerPcs = v),
        Field("OverShort", "Over/Short", e => e.OverShort, (e, v) => e.OverShort = v),
        Field("PettyCashRec", "Petty Cash Rec", e => e.PettyCashRec, (e, v) => e.PettyCashRec = v),
        Field("ChangedPrice", "Changed Price", e => e.ChangedPrice, (e, v) => e.ChangedPrice = v),
        Field("CashRefund", "Cash Refund", e => e.CashRefund, (e, v) => e.CashRefund = v)
    ];

    private static CashReconField Field(string key, string label, Func<CashReconciliationEntry, decimal?> get, Action<CashReconciliationEntry, decimal?> set)
        => new(key, label, get, set);
}
