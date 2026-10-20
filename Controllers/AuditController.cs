using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantERP.Data;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize(Roles = RoleCodes.AuditAndAbove)]
public class AuditController : Controller
{
    private readonly AuditLogRepository _audit;
    private readonly EntryDateSession _entryDate;

    public AuditController(AuditLogRepository audit, EntryDateSession entryDate)
    {
        _audit = audit;
        _entryDate = entryDate;
    }

    public async Task<IActionResult> Index(string? username, string? actionName)
    {
        if (_entryDate.Date is not DateTime entryDate)
        {
            TempData["Error"] = "Choose the data entry date on the dashboard first.";
            return RedirectToAction("Index", "Dashboard");
        }

        ViewBag.EntryDate = entryDate;
        ViewBag.Username = username;
        ViewBag.ActionName = actionName;
        var from = entryDate.Date;
        var to = from.AddDays(1).AddTicks(-1);
        var logs = await _audit.ListAsync(from, to, username, actionName);
        return View(logs);
    }
}
