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
    private readonly CashReconciliationRepository _cash;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public CashReconciliationController(
        CashReconciliationRepository cash,
        StoreRepository stores,
        AuditLogRepository audit,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _cash = cash;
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

        var access = await _gate.TransactionAsync(User, input.StoreId, saleDate, EntryForms.CashReconciliation);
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
        var access = await _gate.TransactionAsync(User, storeId, saleDate, EntryForms.CashReconciliation);
        ViewBag.EditNote = access.Note;
        return new CashReconciliationPage
        {
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = access.CanEdit,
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

    private async Task PopulateStoresAsync(int selected)
    {
        var stores = User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo)
            ? (await _stores.GetAllAsync()).Where(s => s.StoreId == User.GetStoreId()).ToList()
            : (await _stores.GetAllAsync()).ToList();
        ViewBag.Stores = new SelectList(stores, "StoreId", "StoreName", selected);
    }

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
