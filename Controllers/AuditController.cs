using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantERP.Data;
using RestaurantERP.Models;

namespace RestaurantERP.Controllers;

[Authorize(Roles = RoleCodes.AuditAndAbove)]
public class AuditController : Controller
{
    private readonly AuditLogRepository _audit;

    public AuditController(AuditLogRepository audit)
    {
        _audit = audit;
    }

    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, string? username, string? actionName)
    {
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Username = username;
        ViewBag.ActionName = actionName;
        var logs = await _audit.ListAsync(fromDate, toDate, username, actionName);
        return View(logs);
    }
}
