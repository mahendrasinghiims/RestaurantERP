using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class FormReviewController : Controller
{
    private readonly FormReviewWorkflow _reviews;
    private readonly AuditLogRepository _audit;
    private readonly EntryDateSession _entryDate;

    public FormReviewController(FormReviewWorkflow reviews, AuditLogRepository audit, EntryDateSession entryDate)
    {
        _reviews = reviews;
        _audit = audit;
        _entryDate = entryDate;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Return(int storeId, DateTime entryDate, string formKey, string? remarks, string? board, DateTime? dateFrom, DateTime? dateTo)
        => Act(storeId, entryDate, formKey, remarks, board, dateFrom, dateTo, "FORM_RETURN", _reviews.ReturnAsync);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Approve(int storeId, DateTime entryDate, string formKey, string? remarks, string? board, DateTime? dateFrom, DateTime? dateTo)
        => Act(storeId, entryDate, formKey, remarks, board, dateFrom, dateTo, "FORM_APPROVE", _reviews.ApproveAsync);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Resubmit(int storeId, DateTime entryDate, string formKey, string? remarks, string? board, DateTime? dateFrom, DateTime? dateTo)
        => Act(storeId, entryDate, formKey, remarks, board, dateFrom, dateTo, "FORM_RESUBMIT", _reviews.ResubmitAsync);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Reopen(int storeId, DateTime entryDate, string formKey, string? remarks, string? board, DateTime? dateFrom, DateTime? dateTo)
        => Act(storeId, entryDate, formKey, remarks, board, dateFrom, dateTo, "FORM_REOPEN", _reviews.ReopenAsync);

    private async Task<IActionResult> Act(
        int storeId,
        DateTime entryDate,
        string formKey,
        string? remarks,
        string? board,
        DateTime? dateFrom,
        DateTime? dateTo,
        string actionName,
        Func<System.Security.Claims.ClaimsPrincipal, int, DateTime, string, string?, Task<(bool Success, string Message)>> action)
    {
        if (entryDate.Year is < 2000 or > 2100 || !EntryForms.IsAudited(formKey))
        {
            TempData["Error"] = "Choose a valid form and business date.";
            return Back(board, dateFrom, dateTo);
        }

        var result = await action(User, storeId, entryDate.Date, formKey, remarks);
        if (result.Success)
        {
            _entryDate.Set(entryDate.Date, storeId);
            await _audit.InsertAsync(
                User.GetUserId(),
                User.GetUsername(),
                User.GetRoleCode(),
                actionName,
                "FormReview",
                null,
                storeId,
                $"{formKey}: {result.Message}",
                HttpContext.Connection.RemoteIpAddress?.ToString());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return Back(board, dateFrom, dateTo);
    }

    private IActionResult Back(string? board, DateTime? dateFrom, DateTime? dateTo)
    {
        if (string.Equals(board, "auditor", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction("Index", "Auditor", new
            {
                dateFrom = dateFrom?.ToString("yyyy-MM-dd"),
                dateTo = dateTo?.ToString("yyyy-MM-dd")
            });
        }

        return RedirectToAction("Index", "Dashboard");
    }
}
