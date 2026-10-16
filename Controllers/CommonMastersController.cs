using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Controllers;

[Authorize(Roles = RoleCodes.Admin)]
public class CommonMastersController : Controller
{
    private static readonly Regex RoleCodePattern = new("^[A-Z0-9]{2,20}$", RegexOptions.Compiled);

    private readonly CommonMasterRepository _masters;
    private readonly AuditLogRepository _audit;

    public CommonMastersController(CommonMasterRepository masters, AuditLogRepository audit)
    {
        _masters = masters;
        _audit = audit;
    }

    public async Task<IActionResult> Index(string? type)
    {
        type = Normalize(type);
        ViewBag.MasterType = type;
        return View(await _masters.GetAllAsync(type));
    }

    public async Task<IActionResult> Create(string? type)
    {
        var model = new CommonMasterEntry { MasterType = Normalize(type) };
        await LoadDepartmentsAsync(model);
        return View("Edit", model);
    }

    public async Task<IActionResult> Edit(string type, int id)
    {
        type = Normalize(type);
        var entry = await _masters.GetByIdAsync(type, id);
        if (entry is null)
        {
            return NotFound();
        }

        await LoadDepartmentsAsync(entry);
        return View(entry);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CommonMasterEntry model)
    {
        model.MasterType = Normalize(model.MasterType);
        model.Name = model.Name?.Trim() ?? string.Empty;
        model.Code = string.IsNullOrWhiteSpace(model.Code) ? null : model.Code.Trim();
        model.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();

        if (model.MasterType != CommonMasterTypes.PayrollDesignation)
        {
            model.DepartmentId = null;
            ModelState.Remove(nameof(model.DepartmentId));
        }

        if (model.MasterType == CommonMasterTypes.Role)
        {
            if (model.Id > 0)
            {
                var existing = await _masters.GetByIdAsync(model.MasterType, model.Id);
                if (existing is null)
                {
                    return NotFound();
                }

                model.Code = existing.Code;
                ModelState.Remove(nameof(model.Code));
            }
            else
            {
                model.Code = model.Code?.ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(model.Code))
                {
                    ModelState.AddModelError(nameof(model.Code), "Role code is required.");
                }
                else if (!RoleCodePattern.IsMatch(model.Code))
                {
                    ModelState.AddModelError(nameof(model.Code), "Use 2 to 20 letters or numbers.");
                }
            }

            if (model.Name.Length > 80)
            {
                ModelState.AddModelError(nameof(model.Name), "Role name cannot exceed 80 characters.");
            }
        }
        else if (model.MasterType == CommonMasterTypes.PayrollDesignation && model.DepartmentId is null or <= 0)
        {
            ModelState.AddModelError(nameof(model.DepartmentId), "Department is required.");
        }

        if (model.MasterType != CommonMasterTypes.Role && model.Code?.Length > 50)
        {
            ModelState.AddModelError(nameof(model.Code), "Short name cannot exceed 50 characters.");
        }

        if (!ModelState.IsValid)
        {
            await LoadDepartmentsAsync(model);
            return View(model);
        }

        var result = await _masters.SaveAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await LoadDepartmentsAsync(model);
            return View(model);
        }

        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            model.Id == 0 ? "COMMON_MASTER_CREATE" : "COMMON_MASTER_UPDATE",
            "CommonMaster", result.Id, null, $"{CommonMasterTypes.Title(model.MasterType)}: {result.Message}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index), new { type = model.MasterType });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string type, int id)
    {
        if (!CommonMasterTypes.IsKnown(type))
        {
            return NotFound();
        }

        type = type.Trim().ToUpperInvariant();
        var result = await _masters.DeleteAsync(type, id);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Index), new { type });
        }

        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            "COMMON_MASTER_DELETE", "CommonMaster", id, null,
            $"{CommonMasterTypes.Title(type)}: {result.Message}",
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index), new { type });
    }

    private async Task LoadDepartmentsAsync(CommonMasterEntry model)
    {
        if (model.MasterType != CommonMasterTypes.PayrollDesignation)
        {
            return;
        }

        var departments = await _masters.GetAllAsync(CommonMasterTypes.Department);
        ViewBag.Departments = new SelectList(departments, nameof(CommonMasterEntry.Id), nameof(CommonMasterEntry.Name), model.DepartmentId);
    }

    private static string Normalize(string? type)
    {
        type = type?.Trim().ToUpperInvariant();
        return CommonMasterTypes.IsKnown(type) ? type! : CommonMasterTypes.Role;
    }
}
