using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Controllers;

[Authorize(Roles = RoleCodes.Admin)]
public class VendorsController : Controller
{
    private readonly VendorRepository _vendors;
    private readonly AuditLogRepository _audit;

    public VendorsController(VendorRepository vendors, AuditLogRepository audit)
    {
        _vendors = vendors;
        _audit = audit;
    }

    public async Task<IActionResult> Index()
        => View(await _vendors.GetAllAsync(activeOnly: false));

    public IActionResult Create() => View("Edit", new Vendor());

    public async Task<IActionResult> Edit(int id)
    {
        var vendor = await _vendors.GetByIdAsync(id);
        return vendor is null ? NotFound() : View(vendor);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Vendor model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _vendors.SaveAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            model.VendorId == 0 ? "VENDOR_CREATE" : "VENDOR_UPDATE", "Vendor", result.VendorId, null, result.Message,
            HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
