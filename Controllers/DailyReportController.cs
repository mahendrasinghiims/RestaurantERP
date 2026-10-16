using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Controllers;

[Authorize]
public class DailyReportController : Controller
{
    private readonly DailyReportRepository _reports;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;

    public DailyReportController(DailyReportRepository reports, StoreRepository stores, AuditLogRepository audit)
    {
        _reports = reports;
        _stores = stores;
        _audit = audit;
    }

    public async Task<IActionResult> Index(int? storeId, DateTime? fromDate, DateTime? toDate, string? status)
    {
        await PopulateLookupsAsync(storeId, status);
        var list = await _reports.ListAsync(storeId, fromDate, toDate, status, User.GetRoleCode(), User.GetStoreId());
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        return View(list);
    }

    [Authorize(Roles = RoleCodes.Operations)]
    public async Task<IActionResult> Create()
    {
        var model = new DailyReport
        {
            ReportDate = DateTime.Today,
            StoreId = User.GetStoreId() ?? 0
        };
        await PopulateStoresAsync(model.StoreId, canEdit: true);
        return View("Edit", model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var report = await _reports.GetByIdAsync(id);
        if (report is null)
        {
            return NotFound();
        }

        if (!CanView(report))
        {
            return Forbid();
        }

        await PopulateStoresAsync(report.StoreId, CanEditReport(report));
        return View(report);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.Operations + "," + RoleCodes.SuperAdmin)]
    public async Task<IActionResult> Edit(DailyReport model)
    {
        await PopulateStoresAsync(model.StoreId, canEdit: true);

        if (!ModelState.IsValid)
        {
            return View(model);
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
        var report = await _reports.GetByIdAsync(id);
        if (report is null)
        {
            return NotFound();
        }

        if (!CanView(report))
        {
            return Forbid();
        }

        return View(report);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, string actionName, string? remarks)
    {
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

    private bool CanEditReport(DailyReport report)
    {
        var role = User.GetRoleCode();
        if (role == RoleCodes.SuperAdmin)
        {
            return true;
        }

        if (report.IsLocked || role == RoleCodes.Auditor)
        {
            return false;
        }

        if (User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo) && User.GetStoreId() != report.StoreId)
        {
            return false;
        }

        return role switch
        {
            RoleCodes.Ssvr => report.Status is ReportStatuses.Draft or ReportStatuses.Submitted,
            RoleCodes.Deo => report.Status is ReportStatuses.Draft or ReportStatuses.Submitted or ReportStatuses.Verified,
            RoleCodes.Admin => report.Status != ReportStatuses.Consolidated,
            _ => false
        };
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

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
