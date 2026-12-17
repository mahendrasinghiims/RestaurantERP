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
    private readonly EntryFormCheck _forms;
    private readonly EntryDateSession _entryDate;
    private readonly FormReviewWorkflow _reviews;

    public DashboardController(
        DailyReportRepository reports,
        DailySalesRepository sales,
        CashReconciliationRepository cash,
        StoreRepository stores,
        EodRepository eod,
        EntryGate gate,
        EntryFormCheck forms,
        EntryDateSession entryDate,
        FormReviewWorkflow reviews)
    {
        _reports = reports;
        _sales = sales;
        _cash = cash;
        _stores = stores;
        _eod = eod;
        _gate = gate;
        _forms = forms;
        _entryDate = entryDate;
        _reviews = reviews;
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
        ViewBag.SsvrForms = Array.Empty<EntryFormStatus>();
        ViewBag.DeoForms = Array.Empty<EntryFormStatus>();
        EntryConsolidation? consolidation = null;
        if (_entryDate.Date is DateTime date && store.StoreId > 0)
        {
            ViewBag.SalesEntered = await _sales.HasEntryAsync(store.StoreId, date);
            ViewBag.CashEntered = await _cash.HasEntryAsync(store.StoreId, date);
            consolidation = await _gate.GetConsolidationAsync(store.StoreId, date);
            ViewBag.SsvrConsolidated = consolidation.SsvrConsolidated;
            ViewBag.DeoConsolidated = consolidation.DeoConsolidated;
            var role = User.GetRoleCode();
            if (role is RoleCodes.Ssvr or RoleCodes.Auditor or RoleCodes.Admin or RoleCodes.SuperAdmin)
            {
                ViewBag.SsvrForms = await _forms.SsvrAsync(store.StoreId, date);
            }

            if (role is RoleCodes.Deo or RoleCodes.Auditor or RoleCodes.Admin or RoleCodes.SuperAdmin)
            {
                ViewBag.DeoForms = await _forms.DeoAsync(store.StoreId, date);
            }
        }

        var review = await _reviews.ForDashboardAsync(User, store.StoreId, _entryDate.Date, consolidation);
        FormReviewWorkflow.Apply((IEnumerable<EntryFormStatus>)ViewBag.SsvrForms, review.AllDateForms);
        FormReviewWorkflow.Apply((IEnumerable<EntryFormStatus>)ViewBag.DeoForms, review.AllDateForms);
        ViewBag.Review = review;
        ViewBag.EntrySequence = store.StoreId > 0 && User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo)
            ? await _gate.SequenceAsync(store.StoreId, User.GetRoleCode())
            : EntryDateSequence.Unset;

        await PopulateStoresAsync(store.StoreId);
        return View(stats);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetEntryDate(DateTime entryDate, int storeId, bool openReview = false, bool fromHistory = false, string? returnUrl = null)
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

        var savedDates = await _eod.ListEnteredDatesAsync(store.StoreId);
        var openingSavedDay = savedDates.Any(date => date.Date == entryDate.Date);
        var openedMessage = fromHistory
            ? $"Opened {entryDate:dddd, dd MMM yyyy}."
            : openingSavedDay
                ? $"Opened {entryDate:dddd, dd MMM yyyy}. Saved entries for this date are shown."
                : $"Opened {entryDate:dddd, dd MMM yyyy}. Enter new data for this date.";

        if (User.IsInRole(RoleCodes.Ssvr) || User.IsInRole(RoleCodes.Deo))
        {
            var sequence = await _gate.SequenceAsync(store.StoreId, User.GetRoleCode());
            if (!sequence.HasStart)
            {
                await _gate.SetInitialDateAsync(store.StoreId, entryDate.Date, User.GetUserId());
                openedMessage = $"Initial data entry date is {entryDate:dddd, dd MMM yyyy}. Each following day opens after this date is finished.";
            }
            else if (!sequence.CanView(entryDate))
            {
                TempData["Error"] = sequence.BlockMessage(entryDate);
                return RedirectToAction(nameof(Index));
            }
            else if (entryDate.Date < sequence.InitialDate)
            {
                openedMessage = $"Opened {entryDate:dddd, dd MMM yyyy}. {sequence.ViewOnlyNote}";
                return Opened(entryDate, store.StoreId, openedMessage, returnUrl, openReview);
            }

            if (User.IsInRole(RoleCodes.Ssvr))
            {
                await _gate.StartAsync(store.StoreId, entryDate.Date, User.GetUserId());
            }

            return Opened(entryDate, store.StoreId, openedMessage, returnUrl, openReview);
        }

        var current = _entryDate.Date;
        var currentStore = _entryDate.StoreId ?? store.StoreId;
        var deoConsolidated = current is not null
            && currentStore > 0
            && await _gate.IsDeoConsolidatedAsync(currentStore, current.Value);
        var openingReview = openReview && await _reviews.HasAnyAsync(store.StoreId, entryDate.Date);
        if (current is not null && current.Value.Date != entryDate.Date && currentStore > 0 && !openingSavedDay && !deoConsolidated && !openingReview && !fromHistory)
        {
            var salesEntered = await _sales.HasEntryAsync(currentStore, current.Value);
            var cashEntered = await _cash.HasEntryAsync(currentStore, current.Value);
            if (!salesEntered || !cashEntered)
            {
                TempData["Error"] = $"Enter daily sales and cash reconciliation for {current.Value:dd MMM yyyy} before choosing another date.";
                return RedirectToAction(nameof(Index));
            }
        }

        return Opened(entryDate, store.StoreId, openedMessage, returnUrl, openReview);
    }

    private IActionResult Opened(DateTime entryDate, int storeId, string message, string? returnUrl, bool openReview)
    {
        _entryDate.Set(entryDate.Date, storeId, openReview);
        TempData["Success"] = message;
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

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

        var sequence = await _gate.SequenceAsync(store.StoreId, User.GetRoleCode());
        if (sequence.HasStart && !sequence.Allows(entryDate))
        {
            TempData["Error"] = sequence.BlockMessage(entryDate);
            return RedirectToAction(nameof(Index));
        }

        var forms = await _forms.ForRoleAsync(store.StoreId, entryDate, User.GetRoleCode());
        var pending = EntryFormCheck.PendingMessage(forms);
        if (pending.Length > 0)
        {
            TempData["Error"] = pending;
            return RedirectToAction(nameof(Index));
        }

        var result = await _gate.ConsolidateAsync(store.StoreId, entryDate, User.GetRoleCode(), User.GetUserId());
        if (result.Success)
        {
            var forwarded = await _reviews.OpenConsolidatedAsync(store.StoreId, entryDate, User.GetRoleCode(), User.GetUserId(), User.GetFullName());
            TempData["Success"] = forwarded.Success
                ? result.Message
                : result.Message + " " + forwarded.Message;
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
