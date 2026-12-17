using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class CashManagementController : Controller
{
    private readonly CashManagementRepository _cash;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EodRepository _eod;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public CashManagementController(
        CashManagementRepository cash,
        StoreRepository stores,
        AuditLogRepository audit,
        EodRepository eod,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _cash = cash;
        _stores = stores;
        _audit = audit;
        _eod = eod;
        _gate = gate;
        _entryDate = entryDate;
    }

    public async Task<IActionResult> Index(int? storeId)
    {
        if (_entryDate.Date is not DateTime saleDate)
        {
            TempData["Error"] = "Choose the data entry date on the dashboard first.";
            return RedirectToAction("Index", "Dashboard");
        }

        var store = await ResolveStoreAsync(storeId ?? _entryDate.StoreId);
        if (store.Error is not null)
        {
            TempData["Error"] = store.Error;
            return View(EmptyPage(saleDate));
        }

        var page = await LoadPageAsync(store.StoreId, saleDate, store.StoreLocked);
        return View(page);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.SsvrTasks)]
    public async Task<IActionResult> Save(CashManagementSaveInput input)
    {
        if (_entryDate.Date is not DateTime saleDate)
        {
            TempData["Error"] = "Choose the data entry date on the dashboard first.";
            return RedirectToAction("Index", "Dashboard");
        }

        if (!OwnsStore(input.StoreId))
        {
            return Forbid();
        }

        var access = await _gate.SsvrTask(User, input.StoreId, saleDate, formKey: EntryForms.CashManagement);
        if (!access.CanEdit)
        {
            TempData["Error"] = access.Note;
            return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = FieldRules.BindingMessage(ModelState);
            return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
        }

        input.Entry.SaleDate = saleDate;
        if (!AmountsOk(input.Entry))
        {
            TempData["Error"] = FieldRules.MoneyMessage;
            return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
        }

        Round(input.Entry);

        var result = await _cash.SaveDayAsync(input.StoreId, input.Entry, User.GetUserId());
        if (result.Success)
        {
            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "CASH_MANAGEMENT_SAVE", "CashManagement", null, input.StoreId,
                saleDate.ToString("yyyy-MM-dd"), Ip());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
    }

    private async Task<CashManagementPage> LoadPageAsync(int storeId, DateTime saleDate, bool storeLocked)
    {
        var entry = await _cash.GetDayAsync(storeId, saleDate);
        entry.SaleDate = saleDate;

        var store = await _stores.GetByIdAsync(storeId);
        await PopulateStoresAsync(storeId);
        var access = await _gate.SsvrTask(User, storeId, saleDate, formKey: EntryForms.CashManagement);
        ViewBag.EditNote = access.Note;
        var recent = await _cash.ListRecentAsync(storeId, RecentEntryList.From(saleDate), RecentEntryList.To(saleDate));
        return new CashManagementPage
        {
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = access.CanEdit,
            SaleDate = saleDate,
            Entry = entry,
            Attachments = await _eod.GetCashManagementAttachmentsAsync(storeId, saleDate),
            Recent = RecentEntryLists.CashManagement(storeId, saleDate, recent)
        };
    }

    private static void Round(CashManagementEntry day)
    {
        day.CashSales = Money(day.CashSales);
        day.TipsPool4 = Money(day.TipsPool4);
        day.TipsPool2Kitchen = Money(day.TipsPool2Kitchen);
        day.TipsPool25Host = Money(day.TipsPool25Host);
        day.SkipTipDiscount = Money(day.SkipTipDiscount);
        day.UberTipDiscount = Money(day.UberTipDiscount);
        day.StoreSupplies = Money(day.StoreSupplies);
        day.RefundBillIssues = Money(day.RefundBillIssues);
        day.SalaryToEmployee = Money(day.SalaryToEmployee);
        day.CashPaymentToMgt = Money(day.CashPaymentToMgt);
        day.TipsPaidToEmployee = Money(day.TipsPaidToEmployee);
        day.OtherCashExpenses = Money(day.OtherCashExpenses);
        day.CashAddedByMgt = Money(day.CashAddedByMgt);
        day.Uss = Money(day.Uss);
    }

    private static decimal? Money(decimal? amount)
        => amount.HasValue ? decimal.Round(amount.Value, 2, MidpointRounding.AwayFromZero) : null;

    private static bool AmountsOk(CashManagementEntry day)
        => Ok(day.CashSales) && Ok(day.TipsPool4) && Ok(day.TipsPool2Kitchen) && Ok(day.TipsPool25Host)
           && Ok(day.SkipTipDiscount) && Ok(day.UberTipDiscount) && Ok(day.StoreSupplies)
           && Ok(day.RefundBillIssues) && Ok(day.SalaryToEmployee) && Ok(day.CashPaymentToMgt)
           && Ok(day.TipsPaidToEmployee) && Ok(day.OtherCashExpenses) && Ok(day.CashAddedByMgt)
           && Ok(day.Uss);

    private static bool Ok(decimal? amount) => FieldRules.IsMoney(amount);

    private async Task<(int StoreId, bool StoreLocked, string? Error)> ResolveStoreAsync(int? requested)
    {
        if (User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo))
        {
            var own = User.GetStoreId();
            return own is null
                ? (0, true, "Your account is not assigned to a store.")
                : (own.Value, true, null);
        }

        if (requested is > 0)
        {
            return (requested.Value, false, null);
        }

        var stores = await _stores.GetAllAsync();
        return stores.Count == 0
            ? (0, false, "Add a store before entering cash management.")
            : (stores[0].StoreId, false, null);
    }

    private static CashManagementPage EmptyPage(DateTime saleDate) => new()
    {
        SaleDate = saleDate,
        CanEdit = false,
        StoreLocked = true
    };

    private bool OwnsStore(int storeId)
    {
        if (!User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo))
        {
            return storeId > 0;
        }

        return User.GetStoreId() == storeId;
    }

    private async Task PopulateStoresAsync(int selected)
    {
        var stores = User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo)
            ? (await _stores.GetAllAsync()).Where(s => s.StoreId == User.GetStoreId()).ToList()
            : (await _stores.GetAllAsync()).ToList();
        ViewBag.Stores = new SelectList(stores, "StoreId", "StoreName", selected);
    }

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
