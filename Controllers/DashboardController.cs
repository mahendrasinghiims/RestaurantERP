using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly DailyReportRepository _reports;
    private readonly DailySalesRepository _sales;
    private readonly CashReconciliationRepository _cash;
    private readonly StoreRepository _stores;
    private readonly EodRepository _eod;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public DashboardController(
        DailyReportRepository reports,
        DailySalesRepository sales,
        CashReconciliationRepository cash,
        StoreRepository stores,
        EodRepository eod,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _reports = reports;
        _sales = sales;
        _cash = cash;
        _stores = stores;
        _eod = eod;
        _gate = gate;
        _entryDate = entryDate;
    }

    public async Task<IActionResult> Index()
    {
        var stats = await _reports.GetDashboardAsync(User.GetRoleCode(), User.GetStoreId(), DateTime.Today);
        var store = await ResolveStoreAsync(_entryDate.StoreId);
        ViewBag.RoleCode = User.GetRoleCode();
        ViewBag.FullName = User.GetFullName();
        ViewBag.RoleName = User.GetRoleName();
        ViewBag.StoreName = User.GetStoreName();
        ViewBag.EntryDate = _entryDate.Date;
        ViewBag.EntryStoreId = store.StoreId;
        ViewBag.EntryStoreLocked = store.StoreLocked;
        ViewBag.EntryStoreName = store.StoreId > 0 ? (await _stores.GetByIdAsync(store.StoreId))?.StoreName : null;
        ViewBag.SalesEntered = false;
        ViewBag.CashEntered = false;
        ViewBag.SsvrConsolidated = false;
        ViewBag.DeoConsolidated = false;
        if (_entryDate.Date is DateTime date && store.StoreId > 0)
        {
            ViewBag.SalesEntered = await _sales.HasEntryAsync(store.StoreId, date);
            ViewBag.CashEntered = await _cash.HasEntryAsync(store.StoreId, date);
            var consolidation = await _gate.GetConsolidationAsync(store.StoreId, date);
            ViewBag.SsvrConsolidated = consolidation.SsvrConsolidated;
            ViewBag.DeoConsolidated = consolidation.DeoConsolidated;
        }

        await PopulateStoresAsync(store.StoreId);
        var started = store.StoreId > 0
            ? await _gate.ListStartedAsync(store.StoreId)
            : Array.Empty<DateTime>();
        ViewBag.StartedDates = started;
        ViewBag.EnteredDates = store.StoreId > 0
            ? await _eod.ListEnteredDatesAsync(store.StoreId)
            : Array.Empty<DateTime>();
        return View(stats);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetEntryDate(DateTime entryDate, int storeId)
    {
        if (entryDate.Year is < 2000 or > 2100)
        {
            TempData["Error"] = "Choose a valid entry date.";
            return RedirectToAction(nameof(Index));
        }

        var store = await ResolveStoreAsync(storeId);
        if (store.Error is not null || store.StoreId <= 0)
        {
            TempData["Error"] = store.Error ?? "Select a store for data entry.";
            return RedirectToAction(nameof(Index));
        }

        if (User.IsInRole(RoleCodes.Ssvr))
        {
            await _gate.StartAsync(store.StoreId, entryDate.Date, User.GetUserId());
            _entryDate.Set(entryDate.Date, store.StoreId);
            TempData["Success"] = $"Entry started for {entryDate:dddd, dd MMM yyyy}. Enter attendance and EOD preparation. DEO enters the other forms for this date.";
            return RedirectToAction(nameof(Index));
        }

        if (User.IsInRole(RoleCodes.Deo))
        {
            _entryDate.Set(entryDate.Date, store.StoreId);
            TempData["Success"] = $"Opened {entryDate:dddd, dd MMM yyyy}. Saved entries for this store are filled in.";
            return RedirectToAction(nameof(Index));
        }

        var current = _entryDate.Date;
        var currentStore = _entryDate.StoreId ?? store.StoreId;
        var savedDates = await _eod.ListEnteredDatesAsync(store.StoreId);
        var openingSavedDay = savedDates.Any(date => date.Date == entryDate.Date);
        var deoConsolidated = current is not null
            && currentStore > 0
            && await _gate.IsDeoConsolidatedAsync(currentStore, current.Value);
        if (current is not null && current.Value.Date != entryDate.Date && currentStore > 0 && !openingSavedDay && !deoConsolidated)
        {
            var salesEntered = await _sales.HasEntryAsync(currentStore, current.Value);
            var cashEntered = await _cash.HasEntryAsync(currentStore, current.Value);
            if (!salesEntered || !cashEntered)
            {
                TempData["Error"] = $"Enter daily sales and cash reconciliation for {current.Value:dd MMM yyyy} before choosing another date.";
                return RedirectToAction(nameof(Index));
            }
        }

        _entryDate.Set(entryDate.Date, store.StoreId);
        TempData["Success"] = openingSavedDay
            ? $"Opened {entryDate:dddd, dd MMM yyyy}. Saved entries for this store are filled in."
            : $"Data entry date is {entryDate:dddd, dd MMM yyyy}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Consolidate()
    {
        if (!User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo))
        {
            return Forbid();
        }

        if (_entryDate.Date is not DateTime entryDate)
        {
            TempData["Error"] = "Choose the data entry date on the dashboard first.";
            return RedirectToAction(nameof(Index));
        }

        var store = await ResolveStoreAsync(_entryDate.StoreId);
        if (store.Error is not null || store.StoreId <= 0)
        {
            TempData["Error"] = store.Error ?? "Select a store for data entry.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _gate.ConsolidateAsync(store.StoreId, entryDate, User.GetRoleCode(), User.GetUserId());
        if (result.Success)
        {
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index));
    }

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
            ? (0, false, "Add a store before starting data entry.")
            : (stores[0].StoreId, false, null);
    }

    private async Task PopulateStoresAsync(int selected)
    {
        var stores = User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo)
            ? (await _stores.GetAllAsync()).Where(s => s.StoreId == User.GetStoreId()).ToList()
            : (await _stores.GetAllAsync()).ToList();
        ViewBag.EntryStores = new SelectList(stores, "StoreId", "StoreName", selected);
    }
}
