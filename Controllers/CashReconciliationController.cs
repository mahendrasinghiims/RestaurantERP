using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class CashReconciliationController : Controller
{
    private const decimal MaxAmount = 99999999.99m;

    private readonly CashReconciliationRepository _cash;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EntryDateSession _entryDate;

    public CashReconciliationController(
        CashReconciliationRepository cash,
        StoreRepository stores,
        AuditLogRepository audit,
        EntryDateSession entryDate)
    {
        _cash = cash;
        _stores = stores;
        _audit = audit;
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
    [Authorize(Roles = RoleCodes.Operations)]
    public async Task<IActionResult> Save(CashReconciliationSaveInput input)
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

        input.Entry.SaleDate = saleDate;
        Round(input.Entry);
        if (!AmountsOk(input.Entry))
        {
            TempData["Error"] = "Each amount must be between -99,999,999.99 and 99,999,999.99.";
            return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
        }

        var result = await _cash.SaveDayAsync(input.StoreId, input.Entry, User.GetUserId());
        if (result.Success)
        {
            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "CASH_RECON_SAVE", "CashReconciliation", null, input.StoreId,
                saleDate.ToString("yyyy-MM-dd"), Ip());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
    }

    private async Task<CashReconciliationPage> LoadPageAsync(int storeId, DateTime saleDate, bool storeLocked)
    {
        var saved = await _cash.GetDayAsync(storeId, saleDate);
        var entry = saved ?? new CashReconciliationEntry();
        entry.SaleDate = saleDate;

        var store = await _stores.GetByIdAsync(storeId);
        await PopulateStoresAsync(storeId);
        return new CashReconciliationPage
        {
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = CanEdit(),
            SaleDate = saleDate,
            Entry = entry
        };
    }

    private static void Round(CashReconciliationEntry day)
    {
        foreach (var field in CashReconFields.All)
        {
            field.Set(day, Money(field.Get(day)));
        }
    }

    private static decimal? Money(decimal? amount)
        => amount.HasValue ? decimal.Round(amount.Value, 2, MidpointRounding.AwayFromZero) : null;

    private static bool AmountsOk(CashReconciliationEntry day)
        => CashReconFields.All.All(field => Ok(field.Get(day)));

    private static bool Ok(decimal? amount)
        => amount is null || (amount >= -MaxAmount && amount <= MaxAmount);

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
            ? (0, false, "Add a store before entering cash reconciliation.")
            : (stores[0].StoreId, false, null);
    }

    private static CashReconciliationPage EmptyPage(DateTime saleDate) => new()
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

    private bool CanEdit()
        => User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo, RoleCodes.Admin, RoleCodes.SuperAdmin);

    private async Task PopulateStoresAsync(int selected)
    {
        var stores = User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo)
            ? (await _stores.GetAllAsync()).Where(s => s.StoreId == User.GetStoreId()).ToList()
            : (await _stores.GetAllAsync()).ToList();
        ViewBag.Stores = new SelectList(stores, "StoreId", "StoreName", selected);
    }

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
