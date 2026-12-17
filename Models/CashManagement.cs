namespace RestaurantERP.Models;

public class CashManagementEntry
{
    public DateTime SaleDate { get; set; }
    public decimal? CashSales { get; set; }
    public decimal? TipsPool4 { get; set; }
    public decimal? TipsPool2Kitchen { get; set; }
    public decimal? TipsPool25Host { get; set; }
    public decimal? SkipTipDiscount { get; set; }
    public decimal? UberTipDiscount { get; set; }
    public decimal? StoreSupplies { get; set; }
    public decimal? RefundBillIssues { get; set; }
    public decimal? SalaryToEmployee { get; set; }
    public decimal? CashPaymentToMgt { get; set; }
    public decimal? TipsPaidToEmployee { get; set; }
    public decimal? OtherCashExpenses { get; set; }
    public decimal? CashAddedByMgt { get; set; }
    public decimal? Uss { get; set; }

    /// <summary>Final balance from every earlier day for this store.</summary>
    public decimal PriorFinal { get; set; }

    public decimal NetCashSales => (CashSales ?? 0) - (TipsPool4 ?? 0);

    public decimal CashInHand =>
        (TipsPool4 ?? 0) + (TipsPool2Kitchen ?? 0) + (TipsPool25Host ?? 0)
        + (SkipTipDiscount ?? 0) + (UberTipDiscount ?? 0);

    public decimal RunningCashInHand => PriorFinal + CashInHand;

    public decimal FinalBalance =>
        RunningCashInHand
        - (StoreSupplies ?? 0)
        - (RefundBillIssues ?? 0)
        - (SalaryToEmployee ?? 0)
        - (CashPaymentToMgt ?? 0)
        - (TipsPaidToEmployee ?? 0)
        - (OtherCashExpenses ?? 0)
        + (CashAddedByMgt ?? 0);
}

public class CashManagementPage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool StoreLocked { get; set; }
    public bool CanEdit { get; set; }
    public DateTime SaleDate { get; set; }
    public CashManagementEntry Entry { get; set; } = new();
    public IReadOnlyList<EodAttachmentGroup> Attachments { get; set; } = [];
    public RecentEntryList Recent { get; set; } = new();
}

public class CashManagementSaveInput
{
    public int StoreId { get; set; }
    public CashManagementEntry Entry { get; set; } = new();
}
