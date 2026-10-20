using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class DailyReportController : Controller
{
    private readonly DailyReportRepository _reports;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public DailyReportController(
        DailyReportRepository reports,
        StoreRepository stores,
        AuditLogRepository audit,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _reports = reports;
        _stores = stores;
        _audit = audit;
        _gate = gate;
        _entryDate = entryDate;
    }

    public async Task<IActionResult> Index(int? storeId, string? status)
    {
        if (_entryDate.Date is not DateTime reportDate)
        {
            return MissingEntryDate();
        }

        await PopulateLookupsAsync(storeId, status);
        var list = await _reports.ListAsync(storeId, reportDate, reportDate, status, User.GetRoleCode(), User.GetStoreId());
        ViewBag.EntryDate = reportDate;
        return View(list);
    }

    [Authorize(Roles = RoleCodes.ReportCreators)]
    public async Task<IActionResult> Create()
    {
        if (_entryDate.Date is not DateTime reportDate)
        {
            return MissingEntryDate();
        }

        var model = new DailyReport
        {
            ReportDate = reportDate,
            StoreId = User.GetStoreId() ?? _entryDate.StoreId ?? 0
        };
        var access = await _gate.TransactionAsync(User, model.StoreId, reportDate);
        if (!access.CanEdit)
        {
            TempData["Error"] = access.Note;
            return RedirectToAction(nameof(Index));
        }

        await PopulateStoresAsync(model.StoreId, canEdit: true);
        return View("Edit", model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (_entryDate.Date is not DateTime reportDate)
        {
            return MissingEntryDate();
        }

        var report = await _reports.GetByIdAsync(id);
        if (report is null)
        {
            return NotFound();
        }

        if (!CanView(report))
        {
            return Forbid();
        }

        if (report.ReportDate.Date != reportDate)
        {
            TempData["Error"] = "That report is for a different date. Choose that date on the dashboard first.";
            return RedirectToAction(nameof(Index));
        }

        var canEdit = await CanEditReportAsync(report);
        ViewBag.EditNote = await ReportNoteAsync(report, canEdit);
        await PopulateStoresAsync(report.StoreId, canEdit);
        return View(report);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.DeoTasks)]
    public async Task<IActionResult> Edit(DailyReport model)
    {
        if (_entryDate.Date is not DateTime reportDate)
        {
            return MissingEntryDate();
        }

        model.ReportDate = reportDate;
        await PopulateStoresAsync(model.StoreId, canEdit: true);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.ReportId > 0)
        {
            var existing = await _reports.GetByIdAsync(model.ReportId);
            if (existing is not null && existing.ReportDate.Date != reportDate)
            {
                TempData["Error"] = "That report is for a different date. Choose that date on the dashboard first.";
                return RedirectToAction(nameof(Index));
            }

            if (existing is not null && !await CanEditReportAsync(existing))
            {
                TempData["Error"] = await ReportNoteAsync(existing, false) ?? "This report cannot be changed.";
                return RedirectToAction(nameof(Edit), new { id = model.ReportId });
            }
        }
        else
        {
            var access = await _gate.TransactionAsync(User, model.StoreId, reportDate);
            if (!access.CanEdit)
            {
                TempData["Error"] = access.Note;
                return RedirectToAction(nameof(Index));
            }
        }

        var result = await _reports.SaveAsync(model, User.GetUserId(), User.GetRoleCode(), User.GetStoreId());
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            model.ReportId == 0 ? "REPORT_CREATE" : (User.IsInRole(RoleCodes.SuperAdmin) ? "SUPERADMIN_EDIT" : "REPORT_UPDATE"),
            "DailyReport", result.ReportId, model.StoreId, result.Message, Ip());

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Edit), new { id = result.ReportId });
    }

    public async Task<IActionResult> Details(int id)
    {
        if (_entryDate.Date is not DateTime reportDate)
        {
            return MissingEntryDate();
        }

        var report = await _reports.GetByIdAsync(id);
        if (report is null)
        {
            return NotFound();
        }

        if (!CanView(report))
        {
            return Forbid();
        }

        if (report.ReportDate.Date != reportDate)
        {
            TempData["Error"] = "That report is for a different date. Choose that date on the dashboard first.";
            return RedirectToAction(nameof(Index));
        }

        return View(report);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, string actionName, string? remarks)
    {
        if (User.IsInRole(RoleCodes.Ssvr))
        {
            TempData["Error"] = "Daily reports are entered by DEO.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var current = await _reports.GetByIdAsync(id);
        if (current is not null
            && User.IsInRole(RoleCodes.Deo)
            && await _gate.IsDeoConsolidatedAsync(current.StoreId, current.ReportDate))
        {
            TempData["Error"] = EntryGate.DeoConsolidatedNote;
            return RedirectToAction(nameof(Details), new { id });
        }

        var result = await _reports.ChangeStatusAsync(id, actionName, remarks, User.GetUserId(), User.GetRoleCode());
        if (result.Success)
        {
            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                actionName, "DailyReport", id, User.GetStoreId(), result.Message, Ip());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private bool CanView(DailyReport report)
    {
        if (!User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo))
        {
            return true;
        }

        return User.GetStoreId() == report.StoreId;
    }

    private async Task PopulateStoresAsync(int selected, bool canEdit)
    {
        var stores = User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo)
            ? (await _stores.GetAllAsync()).Where(s => s.StoreId == User.GetStoreId()).ToList()
            : (await _stores.GetAllAsync()).ToList();
        ViewBag.Stores = new SelectList(stores, "StoreId", "StoreName", selected);
        ViewBag.CanEdit = canEdit;
    }

    private async Task<bool> CanEditReportAsync(DailyReport report)
    {
        if (User.IsInRole(RoleCodes.SuperAdmin))
        {
            return true;
        }

        if (await _gate.IsDeoConsolidatedAsync(report.StoreId, report.ReportDate))
        {
            return false;
        }

        if (report.IsLocked || report.Status == ReportStatuses.Consolidated)
        {
            return false;
        }

        if (User.IsInAnyRole(RoleCodes.Auditor, RoleCodes.Admin))
        {
            return true;
        }

        if (!User.IsInRole(RoleCodes.Deo) || User.GetStoreId() != report.StoreId)
        {
            return false;
        }

        return report.Status is ReportStatuses.Draft or ReportStatuses.Submitted or ReportStatuses.Verified;
    }

    private async Task<string?> ReportNoteAsync(DailyReport report, bool canEdit)
    {
        if (canEdit)
        {
            return null;
        }

        if (await _gate.IsDeoConsolidatedAsync(report.StoreId, report.ReportDate))
        {
            return EntryGate.DeoConsolidatedNote;
        }

        if (User.IsInRole(RoleCodes.Ssvr))
        {
            return "Daily reports are entered by DEO.";
        }

        return null;
    }

    private async Task PopulateLookupsAsync(int? storeId, string? status)
    {
        var stores = User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo)
            ? (await _stores.GetAllAsync()).Where(s => s.StoreId == User.GetStoreId()).ToList()
            : (await _stores.GetAllAsync(false)).ToList();
        ViewBag.Stores = new SelectList(stores, "StoreId", "StoreName", storeId);
        ViewBag.Statuses = new SelectList(new[]
        {
            ReportStatuses.Draft, ReportStatuses.Submitted, ReportStatuses.Verified,
            ReportStatuses.Audited, ReportStatuses.Consolidated
        }, status);
    }

    private IActionResult MissingEntryDate()
    {
        TempData["Error"] = "Choose the data entry date on the dashboard first.";
        return RedirectToAction("Index", "Dashboard");
    }

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
