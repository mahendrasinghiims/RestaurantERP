using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class UberController : Controller
{
    private readonly UberRepository _uber;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public UberController(
        UberRepository uber,
        StoreRepository stores,
        AuditLogRepository audit,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _uber = uber;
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
    public async Task<IActionResult> Save(UberSaveInput input)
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

        var access = await _gate.TransactionAsync(User, input.StoreId, saleDate, EntryForms.Uber);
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

        var result = await _uber.SaveDayAsync(input.StoreId, input.Entry, User.GetUserId());
        if (result.Success)
        {
            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "UBER_SAVE", "Uber", null, input.StoreId,
                saleDate.ToString("yyyy-MM-dd"), Ip());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
    }

    private async Task<UberPage> LoadPageAsync(int storeId, DateTime saleDate, bool storeLocked)
    {
        var saved = await _uber.GetDayAsync(storeId, saleDate);
        var entry = saved ?? new UberEntry();
        entry.SaleDate = saleDate;

        var store = await _stores.GetByIdAsync(storeId);
        await PopulateStoresAsync(storeId);
        var access = await _gate.TransactionAsync(User, storeId, saleDate, EntryForms.Uber);
        ViewBag.EditNote = access.Note;
        var recent = await _uber.ListRecentAsync(storeId, RecentEntryList.From(saleDate), RecentEntryList.To(saleDate));
        return new UberPage
        {
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = access.CanEdit,
            SaleDate = saleDate,
            Entry = entry,
            Recent = RecentEntryLists.Uber(storeId, saleDate, recent)
        };
    }

    private static void Round(UberEntry day)
    {
        day.GrossSales = Money(day.GrossSales);
        day.Sales = Money(day.Sales);
        day.TaxOnSales = Money(day.TaxOnSales);
        day.Marketing = Money(day.Marketing);
        day.UberFee = Money(day.UberFee);
        day.DeliveryByUber = Money(day.DeliveryByUber);
        day.TaxOnDelivery = Money(day.TaxOnDelivery);
        day.PickUp = Money(day.PickUp);
        day.TaxOnPickUp = Money(day.TaxOnPickUp);
        day.Amendments = Money(day.Amendments);
        day.PayoutGrossSales = Money(day.PayoutGrossSales);
        day.PayoutSales = Money(day.PayoutSales);
        day.PayoutTaxOnSales = Money(day.PayoutTaxOnSales);
        day.PayoutMarketing = Money(day.PayoutMarketing);
        day.PayoutUberFees = Money(day.PayoutUberFees);
        day.PayoutDelivery = Money(day.PayoutDelivery);
        day.PayoutTaxOnDelivery = Money(day.PayoutTaxOnDelivery);
        day.PayoutPickUp = Money(day.PayoutPickUp);
        day.PayoutTaxOnPickUp = Money(day.PayoutTaxOnPickUp);
        day.PayoutAmendments = Money(day.PayoutAmendments);
        day.TotalGstReceived = Money(day.TotalGstReceived);
        day.InvoiceNetAmount = Money(day.InvoiceNetAmount);
        day.InvoiceGst = Money(day.InvoiceGst);
        day.InvoicePst = Money(day.InvoicePst);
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
            ? (0, false, "Add a store before entering Uber.")
            : (stores[0].StoreId, false, null);
    }

    private static UberPage EmptyPage(DateTime saleDate) => new()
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
