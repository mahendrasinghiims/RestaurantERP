using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantERP.Data;
using RestaurantERP.Models;

namespace RestaurantERP.Controllers;

[Authorize(Roles = RoleCodes.AuditAndAbove)]
public class AuditorController : Controller
{
    private readonly FormReviewRepository _reviews;

    public AuditorController(FormReviewRepository reviews)
    {
        _reviews = reviews;
    }

    public async Task<IActionResult> Index(DateTime? dateFrom, DateTime? dateTo)
    {
        var from = dateFrom?.Date;
        var to = dateTo?.Date;
        if (from is DateTime start && to is DateTime end && start > end)
        {
            (from, to) = (end, start);
        }

        var rows = (await _reviews.ListAsync(null, null, null))
            .Where(row => EntryForms.IsAudited(row.FormKey))
            .Where(row => from is null || row.EntryDate >= from)
            .Where(row => to is null || row.EntryDate <= to)
            .OrderByDescending(row => row.EntryDate)
            .ThenBy(row => row.StoreName)
            .ToList();

        return View(new AuditorBoard
        {
            DateFrom = from,
            DateTo = to,
            DeoForms = Panels(RoleCodes.Deo, rows),
            SsvrForms = Panels(RoleCodes.Ssvr, rows)
        });
    }

    private static IReadOnlyList<AuditorFormPanel> Panels(string ownerRole, IReadOnlyList<FormReviewRow> rows)
        => EntryForms.ForAudit(ownerRole)
            .Select(form => new AuditorFormPanel
            {
                Title = form.Name,
                Rows = rows.Where(row => string.Equals(row.FormKey, form.Key, StringComparison.OrdinalIgnoreCase)).ToList()
            })
            .ToList();
}
