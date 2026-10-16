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
    private readonly EntryDateSession _entryDate;

    public DashboardController(
        DailyReportRepository reports,
        DailySalesRepository sales,
        CashReconciliationRepository cash,
        StoreRepository stores,
        EntryDateSession entryDate)
    {
        _reports = reports;
        _sales = sales;
        _cash = cash;
        _stores = stores;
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
        if (_entryDate.Date is DateTime date && store.StoreId > 0)
        {
            ViewBag.SalesEntered = await _sales.HasEntryAsync(store.StoreId, date);
            ViewBag.CashEntered = await _cash.HasEntryAsync(store.StoreId, date);
        }

        await PopulateStoresAsync(store.StoreId);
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

        var current = _entryDate.Date;
        var currentStore = _entryDate.StoreId ?? store.StoreId;
        if (current is not null && current.Value.Date != entryDate.Date && currentStore > 0)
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
        TempData["Success"] = $"Data entry date is {entryDate:dddd, dd MMM yyyy}.";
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
