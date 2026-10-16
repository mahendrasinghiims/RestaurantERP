using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Controllers;

[Authorize(Roles = RoleCodes.Admin)]
public class PayrollCompaniesController : Controller
{
    private readonly PayrollCompanyRepository _companies;
    private readonly AuditLogRepository _audit;

    public PayrollCompaniesController(PayrollCompanyRepository companies, AuditLogRepository audit)
    {
        _companies = companies;
        _audit = audit;
    }

    public async Task<IActionResult> Index()
        => View(await _companies.GetAllAsync());

    public IActionResult Create() => View("Edit", new PayrollCompany());

    public async Task<IActionResult> Edit(int id)
    {
        var company = await _companies.GetByIdAsync(id);
        return company is null ? NotFound() : View(company);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PayrollCompany model)
    {
        model.CompanyCode = model.CompanyCode?.Trim() ?? string.Empty;
        model.CompanyName = model.CompanyName?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(model.Email))
        {
            model.Email = null;
            ModelState.Remove(nameof(model.Email));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _companies.SaveAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            model.CompanyId == 0 ? "PAYROLL_COMPANY_CREATE" : "PAYROLL_COMPANY_UPDATE",
            "PayrollCompany", result.CompanyId, null, result.Message, HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
