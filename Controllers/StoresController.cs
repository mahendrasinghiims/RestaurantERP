using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Controllers;

[Authorize(Roles = RoleCodes.Admin)]
public class StoresController : Controller
{
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;

    public StoresController(StoreRepository stores, AuditLogRepository audit)
    {
        _stores = stores;
        _audit = audit;
    }

    public async Task<IActionResult> Index()
        => View(await _stores.GetAllAsync(false));

    public IActionResult Create() => View("Edit", new Store());

    public async Task<IActionResult> Edit(int id)
    {
        var store = await _stores.GetByIdAsync(id);
        return store is null ? NotFound() : View(store);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Store model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _stores.SaveAsync(model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            model.StoreId == 0 ? "STORE_CREATE" : "STORE_UPDATE", "Store", result.StoreId, result.StoreId, result.Message, HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
