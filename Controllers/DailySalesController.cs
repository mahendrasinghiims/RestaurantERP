using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class DailySalesController : Controller
{
    private readonly DailySalesRepository _sales;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EodRepository _eod;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public DailySalesController(
        DailySalesRepository sales,
        StoreRepository stores,
        AuditLogRepository audit,
        EodRepository eod,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _sales = sales;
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
    public async Task<IActionResult> Save(DailySalesSaveInput input)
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

        var access = await _gate.TransactionAsync(User, input.StoreId, saleDate, EntryForms.DailySales);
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

        var result = await _sales.SaveDayAsync(input.StoreId, input.Entry, User.GetUserId());
        if (result.Success)
        {
            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "DAILY_SALES_SAVE", "DailySales", null, input.StoreId,
                saleDate.ToString("yyyy-MM-dd"), Ip());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
    }

    private async Task<DailySalesPage> LoadPageAsync(int storeId, DateTime saleDate, bool storeLocked)
    {
        var saved = await _sales.GetDayAsync(storeId, saleDate);
        var entry = saved ?? new DailySaleEntry();
        entry.SaleDate = saleDate;

        var store = await _stores.GetByIdAsync(storeId);
        await PopulateStoresAsync(storeId);
        var access = await _gate.TransactionAsync(User, storeId, saleDate, EntryForms.DailySales);
        ViewBag.EditNote = access.Note;
        return new DailySalesPage
        {
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = access.CanEdit,
            SaleDate = saleDate,
            Entry = entry,
            Attachments = await _eod.GetAttachmentsAsync(storeId, saleDate, forSettlement: false)
        };
    }

    private static void Round(DailySaleEntry day)
    {
        day.Foc = Money(day.Foc);
        day.Dra = Money(day.Dra);
        day.Be = Money(day.Be);
        day.Wii = Money(day.Wii);
        day.Liqu = Money(day.Liqu);
        day.Reta = Money(day.Reta);
        day.NonFee = Money(day.NonFee);
        day.AprvProm = Money(day.AprvProm);
        day.Delive = Money(day.Delive);
        day.Unassign = Money(day.Unassign);
        day.G = Money(day.G);
        day.L = Money(day.L);
        day.P = Money(day.P);
    }

    private static decimal? Money(decimal? amount)
        => amount.HasValue ? decimal.Round(amount.Value, 2, MidpointRounding.AwayFromZero) : null;

    private static bool AmountsOk(DailySaleEntry day)
        => Ok(day.Foc) && Ok(day.Dra) && Ok(day.Be) && Ok(day.Wii) && Ok(day.Liqu) && Ok(day.Reta)
           && Ok(day.NonFee) && Ok(day.AprvProm) && Ok(day.Delive) && Ok(day.Unassign)
           && Ok(day.G) && Ok(day.L) && Ok(day.P);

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
            ? (0, false, "Add a store before entering daily sales.")
            : (stores[0].StoreId, false, null);
    }

    private static DailySalesPage EmptyPage(DateTime saleDate) => new()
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
