using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class DiscountSummaryController : Controller
{
    private readonly DiscountSummaryRepository _discounts;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public DiscountSummaryController(
        DiscountSummaryRepository discounts,
        StoreRepository stores,
        AuditLogRepository audit,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _discounts = discounts;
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
    public async Task<IActionResult> Save(DiscountSummarySaveInput input)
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

        var access = await _gate.TransactionAsync(User, input.StoreId, saleDate, EntryForms.DiscountSummary);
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

        var result = await _discounts.SaveDayAsync(input.StoreId, input.Entry, User.GetUserId());
        if (result.Success)
        {
            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "DISCOUNT_SUMMARY_SAVE", "DiscountSummary", null, input.StoreId,
                saleDate.ToString("yyyy-MM-dd"), Ip());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Index), new { storeId = input.StoreId });
    }

    private async Task<DiscountSummaryPage> LoadPageAsync(int storeId, DateTime saleDate, bool storeLocked)
    {
        var saved = await _discounts.GetDayAsync(storeId, saleDate);
        var entry = saved ?? new DiscountSummaryEntry();
        entry.SaleDate = saleDate;

        var store = await _stores.GetByIdAsync(storeId);
        await PopulateStoresAsync(storeId);
        var access = await _gate.TransactionAsync(User, storeId, saleDate, EntryForms.DiscountSummary);
        ViewBag.EditNote = access.Note;
        return new DiscountSummaryPage
        {
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = access.CanEdit,
            SaleDate = saleDate,
            Entry = entry
        };
    }

    private static void Round(DiscountSummaryEntry day)
    {
        day.Staff25 = Money(day.Staff25);
        day.Staff50 = Money(day.Staff50);
        day.Staff100 = Money(day.Staff100);
        day.Vip10 = Money(day.Vip10);
        day.ServicePei = Money(day.ServicePei);
        day.ManagerMeal = Money(day.ManagerMeal);
        day.HouseCoupon = Money(day.HouseCoupon);
        day.RegionalCoupon = Money(day.RegionalCoupon);
        day.FohWasteFood = Money(day.FohWasteFood);
        day.OpenDiscount = Money(day.OpenDiscount);
        day.RpiPizzaOnMe = Money(day.RpiPizzaOnMe);
        day.Comp100 = Money(day.Comp100);
        day.Liquor = Money(day.Liquor);
        day.WasteLiquor100 = Money(day.WasteLiquor100);
        day.HohWasteFood = Money(day.HohWasteFood);
    }

    private static decimal? Money(decimal? amount)
        => amount.HasValue ? decimal.Round(amount.Value, 2, MidpointRounding.AwayFromZero) : null;

    private static bool AmountsOk(DiscountSummaryEntry day)
        => Ok(day.Staff25) && Ok(day.Staff50) && Ok(day.Staff100) && Ok(day.Vip10) && Ok(day.ServicePei)
           && Ok(day.ManagerMeal) && Ok(day.HouseCoupon) && Ok(day.RegionalCoupon) && Ok(day.FohWasteFood)
           && Ok(day.OpenDiscount) && Ok(day.RpiPizzaOnMe) && Ok(day.Comp100) && Ok(day.Liquor)
           && Ok(day.WasteLiquor100) && Ok(day.HohWasteFood);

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
            ? (0, false, "Add a store before entering a discount summary.")
            : (stores[0].StoreId, false, null);
    }

    private static DiscountSummaryPage EmptyPage(DateTime saleDate) => new()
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
