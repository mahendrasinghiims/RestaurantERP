using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class SettlementController : Controller
{
    private readonly SettlementRepository _settlements;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EodRepository _eod;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public SettlementController(
        SettlementRepository settlements,
        StoreRepository stores,
        AuditLogRepository audit,
        EodRepository eod,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _settlements = settlements;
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
    [Authorize(Roles = RoleCodes.DeoTasks)]
    public async Task<IActionResult> Save(SettlementSaveInput input)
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

        var access = await _gate.TransactionAsync(User, input.StoreId, saleDate, EntryForms.Settlement);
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
        input.Entry.Remarks = input.Entry.Remarks?.Trim();
        if (!AmountsOk(input.Entry))
        {
            TempData["Error"] = FieldRules.MoneyMessage;
            return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
        }

        Round(input.Entry);

        if (input.Entry.Remarks?.Length > 500)
        {
            TempData["Error"] = "Remarks must be 500 characters or less.";
            return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
        }

        var result = await _settlements.SaveDayAsync(input.StoreId, input.Entry, User.GetUserId());
        if (result.Success)
        {
            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "SETTLEMENT_SAVE", "Settlement", null, input.StoreId,
                saleDate.ToString("yyyy-MM-dd"), Ip());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
    }

    private async Task<SettlementPage> LoadPageAsync(int storeId, DateTime saleDate, bool storeLocked)
    {
        var saved = await _settlements.GetDayAsync(storeId, saleDate);
        var entry = saved ?? new SettlementEntry();
        entry.SaleDate = saleDate;

        var store = await _stores.GetByIdAsync(storeId);
        await PopulateStoresAsync(storeId);
        var access = await _gate.TransactionAsync(User, storeId, saleDate, EntryForms.Settlement);
        ViewBag.EditNote = access.Note;
        return new SettlementPage
        {
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = access.CanEdit,
            SaleDate = saleDate,
            Entry = entry,
            Attachments = await _eod.GetAttachmentsAsync(storeId, saleDate, forSettlement: true)
        };
    }

    private static void Round(SettlementEntry day)
    {
        day.PosVisa = Money(day.PosVisa);
        day.PosMastercard = Money(day.PosMastercard);
        day.PosAmex = Money(day.PosAmex);
        day.PosDiscover = Money(day.PosDiscover);
        day.PosGcSold = Money(day.PosGcSold);
        day.PosDebit = Money(day.PosDebit);
        day.PosMml = Money(day.PosMml);
        day.PosGcDiscAdj = Money(day.PosGcDiscAdj);
        day.TdVisa = Money(day.TdVisa);
        day.TdMastercard = Money(day.TdMastercard);
        day.TdDiscover = Money(day.TdDiscover);
        day.TdGcCredit = Money(day.TdGcCredit);
        day.TdGcSold = Money(day.TdGcSold);
        day.TdDebit = Money(day.TdDebit);
        day.TdMml = Money(day.TdMml);
    }

    private static decimal? Money(decimal? amount)
        => amount.HasValue ? decimal.Round(amount.Value, 2, MidpointRounding.AwayFromZero) : null;

    private static bool AmountsOk(SettlementEntry day)
        => Ok(day.PosVisa) && Ok(day.PosMastercard) && Ok(day.PosAmex) && Ok(day.PosDiscover)
           && Ok(day.PosGcSold) && Ok(day.PosDebit) && Ok(day.PosMml) && Ok(day.PosGcDiscAdj)
           && Ok(day.TdVisa) && Ok(day.TdMastercard) && Ok(day.TdDiscover) && Ok(day.TdGcCredit)
           && Ok(day.TdGcSold) && Ok(day.TdDebit) && Ok(day.TdMml);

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
            ? (0, false, "Add a store before entering a settlement.")
            : (stores[0].StoreId, false, null);
    }

    private static SettlementPage EmptyPage(DateTime saleDate) => new()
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
