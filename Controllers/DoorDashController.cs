using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class DoorDashController : Controller
{
    private readonly DoorDashRepository _doorDash;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public DoorDashController(
        DoorDashRepository doorDash,
        StoreRepository stores,
        AuditLogRepository audit,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _doorDash = doorDash;
        _stores = stores;
        _audit = audit;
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
    [Authorize(Roles = RoleCodes.DeoTasks)]
    public async Task<IActionResult> Save(DoorDashSaveInput input)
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

        var access = await _gate.TransactionAsync(User, input.StoreId, saleDate, EntryForms.DoorDash);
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
        if (!input.Entry.AmountsOk)
        {
            TempData["Error"] = FieldRules.MoneyMessage;
            return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
        }

        Round(input.Entry);

        var result = await _doorDash.SaveDayAsync(input.StoreId, input.Entry, User.GetUserId());
        if (result.Success)
        {
            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "DOORDASH_SAVE", "DoorDash", null, input.StoreId,
                saleDate.ToString("yyyy-MM-dd"), Ip());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
    }

    private async Task<DoorDashPage> LoadPageAsync(int storeId, DateTime saleDate, bool storeLocked)
    {
        var saved = await _doorDash.GetDayAsync(storeId, saleDate);
        var entry = saved ?? new DoorDashEntry();
        entry.SaleDate = saleDate;

        var store = await _stores.GetByIdAsync(storeId);
        await PopulateStoresAsync(storeId);
        var access = await _gate.TransactionAsync(User, storeId, saleDate, EntryForms.DoorDash);
        ViewBag.EditNote = access.Note;
        var recent = await _doorDash.ListRecentAsync(storeId, RecentEntryList.From(saleDate), RecentEntryList.To(saleDate));
        return new DoorDashPage
        {
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = access.CanEdit,
            SaleDate = saleDate,
            Entry = entry,
            Recent = RecentEntryLists.DoorDash(storeId, saleDate, recent)
        };
    }

    private static void Round(DoorDashEntry day)
    {
        day.Sales = Money(day.Sales);
        day.PayoutSales = Money(day.PayoutSales);
        day.Subtotal = Money(day.Subtotal);
        day.Tax = Money(day.Tax);
        day.CustomerFees = Money(day.CustomerFees);
        day.TaxOnCustomerFees = Money(day.TaxOnCustomerFees);
        day.Commission = Money(day.Commission);
        day.TaxOnCommission = Money(day.TaxOnCommission);
        day.MerchantFees = Money(day.MerchantFees);
        day.TaxOnMerchantFees = Money(day.TaxOnMerchantFees);
        day.MarketingFees = Money(day.MarketingFees);
        day.CustomerDiscount = Money(day.CustomerDiscount);
        day.MarketingCredit = Money(day.MarketingCredit);
        day.ErrorCharges = Money(day.ErrorCharges);
        day.Adjustments = Money(day.Adjustments);
        day.TotalGstReceived = Money(day.TotalGstReceived);
        day.AdFees = Money(day.AdFees);
        day.MonthlyCommission = Money(day.MonthlyCommission);
        day.MonthlyMarketingFees = Money(day.MonthlyMarketingFees);
        day.GstPaidToDoorDash = Money(day.GstPaidToDoorDash);
        day.PstPaidToDoorDash = Money(day.PstPaidToDoorDash);
        day.PosSales = Money(day.PosSales);
        day.TipDiscount = Money(day.TipDiscount);
    }

    private static decimal? Money(decimal? amount)
        => amount.HasValue ? decimal.Round(amount.Value, 2, MidpointRounding.AwayFromZero) : null;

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
            ? (0, false, "Add a store before entering DoorDash.")
            : (stores[0].StoreId, false, null);
    }

    private static DoorDashPage EmptyPage(DateTime saleDate) => new()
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
