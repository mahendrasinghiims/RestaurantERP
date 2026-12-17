namespace RestaurantERP.Models;

public static class RecentEntryLists
{
    public static RecentEntryList Uber(int storeId, DateTime selected, IReadOnlyList<UberEntry> days)
        => RecentEntryList.Create(storeId, selected,
            ["Net sales", "Gross sales", "Sales", "Marketing", "Uber fee", "Amendments", "Total payouts", "Amended payout", "GST received", "Amount payable", "POS difference", "Commission"],
            days.Select(day => (day.SaleDate, new[]
            {
                RecentEntryList.Money(day.NetSales),
                RecentEntryList.Money(day.GrossSales),
                RecentEntryList.Money(day.Sales),
                RecentEntryList.Money(day.Marketing),
                RecentEntryList.Money(day.UberFee),
                RecentEntryList.Money(day.Amendments),
                RecentEntryList.Money(day.TotalPayouts),
                RecentEntryList.Money(day.AmendedPayout),
                RecentEntryList.Money(day.TotalGstReceived),
                RecentEntryList.Money(day.TotalAmountPayable),
                RecentEntryList.Money(day.PosDifference),
                RecentEntryList.Percent(day.CommissionPercent)
            })));

    public static RecentEntryList Skip(int storeId, DateTime selected, IReadOnlyList<SkipEntry> days)
        => RecentEntryList.Create(storeId, selected,
            ["Gross earnings", "Food and beverage total", "Food and beverage taxes", "Net revenue", "Network access", "Total settlement", "POS difference", "Commission"],
            days.Select(day => (day.SaleDate, new[]
            {
                RecentEntryList.Money(day.GrossEarnings),
                RecentEntryList.Money(day.FoodBeverageTotal),
                RecentEntryList.Money(day.FoodBeverageTaxes),
                RecentEntryList.Money(day.NetRevenue),
                RecentEntryList.Money(day.NetworkAccess),
                RecentEntryList.Money(day.TotalSettlement),
                RecentEntryList.Money(day.PosDifference),
                RecentEntryList.Percent(day.CommissionPercent)
            })));

    public static RecentEntryList DoorDash(int storeId, DateTime selected, IReadOnlyList<DoorDashEntry> days)
        => RecentEntryList.Create(storeId, selected,
            ["Net total", "Sales", "Commission and fees", "Marketing spend", "Amendments", "Payout net", "GST received", "POS difference", "Commission"],
            days.Select(day => (day.SaleDate, new[]
            {
                RecentEntryList.Money(day.NetTotal),
                RecentEntryList.Money(day.Sales),
                RecentEntryList.Money(day.CommissionAndFees),
                RecentEntryList.Money(day.MarketingSpend),
                RecentEntryList.Money(day.AmendmentsTotal),
                RecentEntryList.Money(day.PayoutNetTotal),
                RecentEntryList.Money(day.TotalGstReceived),
                RecentEntryList.Money(day.PosDifference),
                RecentEntryList.Percent(day.CommissionPercent)
            })));

    public static RecentEntryList CashManagement(int storeId, DateTime selected, IReadOnlyList<CashManagementEntry> days)
        => RecentEntryList.Create(storeId, selected,
            ["Cash sales", "Net cash sales", "Cash in hand", "Running cash", "Final balance", "Store supplies", "Cash added by management"],
            days.Select(day => (day.SaleDate, new[]
            {
                RecentEntryList.Money(day.CashSales),
                RecentEntryList.Money(day.NetCashSales),
                RecentEntryList.Money(day.CashInHand),
                RecentEntryList.Money(day.RunningCashInHand),
                RecentEntryList.Money(day.FinalBalance),
                RecentEntryList.Money(day.StoreSupplies),
                RecentEntryList.Money(day.CashAddedByMgt)
            })));
}
