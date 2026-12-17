namespace RestaurantERP.Models;

public sealed record EntryFormRef(string Key, string Name, string OwnerRole, string Controller, string Action);

public static class EntryForms
{
    public const string FohAttendance = "foh-attendance";
    public const string HohAttendance = "hoh-attendance";
    public const string EodPreparation = "eod-preparation";
    public const string Uber = "uber";
    public const string Skip = "skip";
    public const string DoorDash = "doordash";
    public const string Invoice = "invoice";
    public const string DailySales = "daily-sales";
    public const string CashReconciliation = "cash-reconciliation";
    public const string CashManagement = "cash-management";
    public const string DiscountSummary = "discount-summary";
    public const string Settlement = "settlement";

    public static readonly EntryFormRef Foh = new(FohAttendance, "FOH attendance", RoleCodes.Ssvr, "Attendance", "Foh");
    public static readonly EntryFormRef Hoh = new(HohAttendance, "HOH attendance", RoleCodes.Ssvr, "Attendance", "Hoh");
    public static readonly EntryFormRef Preparation = new(EodPreparation, "EOD preparation", RoleCodes.Ssvr, "Eod", "Preparation");
    public static readonly EntryFormRef Management = new(CashManagement, "Cash management", RoleCodes.Ssvr, "CashManagement", "Index");
    public static readonly EntryFormRef InvoiceForm = new(Invoice, "Invoice", RoleCodes.Deo, "Eod", "Invoice");
    public static readonly EntryFormRef Sales = new(DailySales, "Daily sales", RoleCodes.Deo, "DailySales", "Index");
    public static readonly EntryFormRef Cash = new(CashReconciliation, "Cash reconciliation", RoleCodes.Deo, "CashReconciliation", "Index");
    public static readonly EntryFormRef UberForm = new(Uber, "Uber", RoleCodes.Deo, "Uber", "Index");
    public static readonly EntryFormRef SkipForm = new(Skip, "Skip", RoleCodes.Deo, "Skip", "Index");
    public static readonly EntryFormRef DoorDashForm = new(DoorDash, "DoorDash", RoleCodes.Deo, "DoorDash", "Index");
    public static readonly EntryFormRef Discount = new(DiscountSummary, "Discount summary", RoleCodes.Deo, "DiscountSummary", "Index");
    public static readonly EntryFormRef SettlementForm = new(Settlement, "Settlement", RoleCodes.Deo, "Settlement", "Index");

    public static readonly IReadOnlyList<EntryFormRef> SsvrForms = [Foh, Hoh, Preparation, Management];
    public static readonly IReadOnlyList<EntryFormRef> DeoForms = [InvoiceForm, Sales, Cash, UberForm, SkipForm, DoorDashForm, Discount, SettlementForm];
    public static readonly IReadOnlyList<EntryFormRef> All = [.. SsvrForms, .. DeoForms];

    public static IReadOnlyList<EntryFormRef> ForOwner(string ownerRole)
        => ownerRole == RoleCodes.Ssvr ? SsvrForms : ownerRole == RoleCodes.Deo ? DeoForms : [];

    public static IReadOnlyList<EntryFormRef> ForAudit(string ownerRole)
        => ForOwner(ownerRole).Where(form => form.Key != EodPreparation).ToList();

    public static EntryFormRef? Find(string? key)
        => All.FirstOrDefault(form => string.Equals(form.Key, key, StringComparison.OrdinalIgnoreCase));

    public static bool IsAudited(string? key)
        => Find(key) is { } form && form.Key != EodPreparation;

    public static string AttendanceKey(string houseType)
        => houseType == AttendanceTypes.Hoh ? HohAttendance : FohAttendance;
}
