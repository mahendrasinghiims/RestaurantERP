using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Services;

public class EntryFormCheck
{
    private readonly AttendanceRepository _attendance;
    private readonly EodRepository _eod;
    private readonly DailySalesRepository _sales;
    private readonly CashReconciliationRepository _cash;
    private readonly CashManagementRepository _cashManagement;
    private readonly DiscountSummaryRepository _discounts;
    private readonly SettlementRepository _settlements;
    private readonly InvoiceRepository _invoices;
    private readonly UberRepository _uber;
    private readonly SkipRepository _skip;
    private readonly DoorDashRepository _doorDash;

    public EntryFormCheck(
        AttendanceRepository attendance,
        EodRepository eod,
        DailySalesRepository sales,
        CashReconciliationRepository cash,
        CashManagementRepository cashManagement,
        DiscountSummaryRepository discounts,
        SettlementRepository settlements,
        InvoiceRepository invoices,
        UberRepository uber,
        SkipRepository skip,
        DoorDashRepository doorDash)
    {
        _attendance = attendance;
        _eod = eod;
        _sales = sales;
        _cash = cash;
        _cashManagement = cashManagement;
        _discounts = discounts;
        _settlements = settlements;
        _invoices = invoices;
        _uber = uber;
        _skip = skip;
        _doorDash = doorDash;
    }

    public async Task<IReadOnlyList<EntryFormStatus>> ForRoleAsync(int storeId, DateTime entryDate, string roleCode)
    {
        if (roleCode == RoleCodes.Ssvr)
        {
            return await SsvrAsync(storeId, entryDate);
        }

        if (roleCode == RoleCodes.Deo)
        {
            return await DeoAsync(storeId, entryDate);
        }

        return [];
    }

    public async Task<IReadOnlyList<EntryFormStatus>> SsvrAsync(int storeId, DateTime entryDate)
    {
        var (eod, eodFound) = await _eod.GetAsync(storeId, entryDate);
        var foh = await AttendanceReadyAsync(storeId, entryDate, AttendanceTypes.Foh);
        var hoh = await AttendanceReadyAsync(storeId, entryDate, AttendanceTypes.Hoh);
        var preparation = eodFound && EodPreparationRules.Validate(eod, requireMandatoryReports: true).Count == 0;
        var management = await _cashManagement.GetDayAsync(storeId, entryDate);
        var managementSaved = await _cashManagement.HasDayAsync(storeId, entryDate);
        return
        [
            Status(EntryForms.Foh, foh),
            Status(EntryForms.Hoh, hoh),
            Status(EntryForms.Preparation, preparation),
            Status(EntryForms.Management, managementSaved && MoneyOk(management.CashSales, management.TipsPool4, management.TipsPool2Kitchen, management.TipsPool25Host, management.SkipTipDiscount, management.UberTipDiscount, management.StoreSupplies, management.RefundBillIssues, management.SalaryToEmployee, management.CashPaymentToMgt, management.TipsPaidToEmployee, management.OtherCashExpenses, management.CashAddedByMgt, management.Uss))
        ];
    }

    public async Task<IReadOnlyList<EntryFormStatus>> DeoAsync(int storeId, DateTime entryDate)
    {
        var sales = await _sales.GetDayAsync(storeId, entryDate);
        var cash = await _cash.GetDayAsync(storeId, entryDate);
        var uber = await _uber.GetDayAsync(storeId, entryDate);
        var skip = await _skip.GetDayAsync(storeId, entryDate);
        var doorDash = await _doorDash.GetDayAsync(storeId, entryDate);
        var discount = await _discounts.GetDayAsync(storeId, entryDate);
        var settlement = await _settlements.GetDayAsync(storeId, entryDate);
        var invoice = await InvoiceStateAsync(storeId, entryDate);

        return
        [
            invoice,
            Status(EntryForms.Sales, sales is { HasAmount: true } && MoneyOk(sales.Foc, sales.Dra, sales.Be, sales.Wii, sales.Liqu, sales.Reta, sales.NonFee, sales.AprvProm, sales.Delive, sales.Unassign, sales.G, sales.L, sales.P)),
            Status(EntryForms.Cash, cash is { HasAmount: true } && CashReconFields.All.All(field => FieldRules.IsMoney(field.Get(cash)))),
            Status(EntryForms.UberForm, uber is { HasAmount: true, AmountsOk: true }),
            Status(EntryForms.SkipForm, skip is { HasAmount: true, AmountsOk: true }),
            Status(EntryForms.DoorDashForm, doorDash is { HasAmount: true, AmountsOk: true }),
            Status(EntryForms.Discount, discount is not null && (discount.Remarks?.Length ?? 0) <= 500 && MoneyOk(discount.Staff25, discount.Staff50, discount.Staff100, discount.Vip10, discount.ServicePei, discount.ManagerMeal, discount.HouseCoupon, discount.RegionalCoupon, discount.FohWasteFood, discount.OpenDiscount, discount.RpiPizzaOnMe, discount.Comp100, discount.Liquor, discount.WasteLiquor100, discount.HohWasteFood)),
            Status(EntryForms.SettlementForm, settlement is not null && (settlement.Remarks?.Length ?? 0) <= 500 && MoneyOk(settlement.PosVisa, settlement.PosMastercard, settlement.PosAmex, settlement.PosDiscover, settlement.PosGcSold, settlement.PosDebit, settlement.PosMml, settlement.PosGcDiscAdj, settlement.TdVisa, settlement.TdMastercard, settlement.TdDiscover, settlement.TdGcCredit, settlement.TdGcSold, settlement.TdDebit, settlement.TdMml))
        ];
    }

    public static string PendingMessage(IEnumerable<EntryFormStatus> forms)
    {
        var pending = forms.Where(form => !form.IsSubmitted).Select(form => form.Name).ToList();
        return pending.Count == 0
            ? string.Empty
            : "This date was not consolidated. Submit these forms first: " + string.Join(", ", pending) + ".";
    }

    private async Task<bool> AttendanceReadyAsync(int storeId, DateTime entryDate, string houseType)
    {
        var entries = await _attendance.GetEntriesAsync(storeId, houseType, entryDate);
        return entries.Any(entry => entry.PayrollHours.HasValue || entry.MealHours.HasValue)
            && entries.All(entry => FieldRules.IsHours(entry.PayrollHours) && FieldRules.IsHours(entry.MealHours));
    }

    private static EntryFormStatus Status(EntryFormRef form, bool submitted)
        => new()
        {
            FormKey = form.Key,
            Name = form.Name,
            IsSubmitted = submitted,
            State = submitted ? "Submitted" : "Pending"
        };

    private async Task<EntryFormStatus> InvoiceStateAsync(int storeId, DateTime entryDate)
    {
        var invoices = await _invoices.ListAsync(storeId, entryDate);
        var files = (await _eod.GetInvoiceAttachmentsAsync(storeId, entryDate))
            .SelectMany(group => group.Files)
            .ToList();
        if (invoices.Count == 0 && files.Count == 0)
        {
            return new EntryFormStatus
            {
                FormKey = EntryForms.Invoice,
                Name = EntryForms.InvoiceForm.Name,
                IsSubmitted = true,
                State = "Not required"
            };
        }

        return Status(EntryForms.InvoiceForm, await InvoicesValidAsync(invoices, files));
    }

    private async Task<bool> InvoicesValidAsync(IReadOnlyList<EodInvoiceListItem> invoices, IReadOnlyList<EodFileItem> files)
    {

        foreach (var item in invoices)
        {
            var loaded = await _invoices.GetAsync(item.EodInvoiceId);
            if (loaded is not { } invoice || !InvoiceValid(invoice.Entry))
            {
                return false;
            }
        }

        var linked = invoices
            .Where(item => item.EodFileId is > 0)
            .Select(item => item.EodFileId!.Value)
            .ToHashSet();
        return files.All(file => linked.Contains(file.EodFileId));
    }

    private static bool InvoiceValid(EodInvoiceEntry entry)
        => !string.IsNullOrWhiteSpace(entry.ReceiptNo)
           && FieldRules.IsDate(entry.ReceiptDate)
           && entry.ReceiptDate.Year is >= 2000 and <= 2100
           && !string.IsNullOrWhiteSpace(entry.InvoiceNo)
           && entry.InvoiceDate is not null
           && FieldRules.IsDate(entry.InvoiceDate)
           && !string.IsNullOrWhiteSpace(entry.DeliveryDocumentNo)
           && entry.DeliveryDate is not null
           && FieldRules.IsDate(entry.DeliveryDate)
           && entry.VendorId is > 0
           && entry.EodFileId is > 0
           && entry.InvoiceAmount is not null
           && FieldRules.IsMoney(entry.InvoiceAmount.Value, allowNegative: false)
           && entry.InvoiceGstAmount is not null
           && FieldRules.IsMoney(entry.InvoiceGstAmount.Value, allowNegative: false)
           && entry.CheckedByUserId is > 0
           && entry.VerifiedByUserId is > 0
           && (entry.Address?.Length ?? 0) <= 250;

    private static bool MoneyOk(params decimal?[] amounts)
        => amounts.All(amount => FieldRules.IsMoney(amount));
}
