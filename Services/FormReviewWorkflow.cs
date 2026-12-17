using System.Security.Claims;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Services;

public class FormReviewWorkflow
{
    private readonly FormReviewRepository _reviews;
    private readonly EntryFormCheck _forms;

    public FormReviewWorkflow(FormReviewRepository reviews, EntryFormCheck forms)
    {
        _reviews = reviews;
        _forms = forms;
    }

    public Task<bool> HasAnyAsync(int storeId, DateTime entryDate)
        => _reviews.HasAnyAsync(storeId, entryDate);

    public async Task<(bool Success, string Message)> OpenConsolidatedAsync(
        int storeId,
        DateTime entryDate,
        string roleCode,
        int userId,
        string fullName)
    {
        foreach (var form in EntryForms.ForAudit(roleCode))
        {
            var opened = await _reviews.OpenAsync(storeId, entryDate, form, userId, fullName, roleCode);
            if (!opened.Success)
            {
                return opened;
            }
        }

        return (true, string.Empty);
    }

    public async Task<DashboardReview> ForDashboardAsync(
        ClaimsPrincipal user,
        int storeId,
        DateTime? entryDate,
        EntryConsolidation? consolidation)
    {
        if (storeId > 0 && entryDate is DateTime date && consolidation is not null)
        {
            if (consolidation.SsvrConsolidated)
            {
                await EnsureOpenedAsync(storeId, date, RoleCodes.Ssvr, consolidation.SsvrConsolidatedBy, consolidation.SsvrConsolidatedByName, user);
            }

            if (consolidation.DeoConsolidated)
            {
                await EnsureOpenedAsync(storeId, date, RoleCodes.Deo, consolidation.DeoConsolidatedBy, consolidation.DeoConsolidatedByName, user);
            }
        }

        var alerts = Audited(await AlertsForAsync(user));
        var showQueue = user.IsInAnyRole(RoleCodes.Auditor, RoleCodes.SuperAdmin);
        var queue = showQueue
            ? Queue(Audited(await _reviews.ListAsync(null, null, FormReviewStatuses.UnderReview)))
            : [];

        IReadOnlyList<FormReviewRow> dateForms = [];
        IReadOnlyList<FormReviewHistoryRow> history = [];
        if (storeId > 0 && entryDate is DateTime openDate && CanAccessStore(user, storeId))
        {
            dateForms = Audited(await _reviews.ForDateAsync(storeId, openDate));
            history = (await _reviews.HistoryAsync(storeId, openDate, HistoryOwner(user)))
                .Where(row => EntryForms.IsAudited(row.FormKey))
                .ToList();
        }

        var desk = Visible(user, dateForms);
        var showDesk = entryDate is not null && storeId > 0 && (desk.Count > 0 || showQueue);
        return new DashboardReview
        {
            Alerts = alerts,
            AllDateForms = dateForms,
            DeskForms = desk,
            History = history,
            Queue = queue,
            ShowDesk = showDesk,
            ShowQueue = showQueue
        };
    }

    public static void Apply(IEnumerable<EntryFormStatus> forms, IReadOnlyList<FormReviewRow> reviews)
    {
        foreach (var form in forms)
        {
            var review = reviews.FirstOrDefault(row => string.Equals(row.FormKey, form.FormKey, StringComparison.OrdinalIgnoreCase));
            if (review is null)
            {
                continue;
            }

            form.State = FormReviewStatuses.Display(review.Status);
            form.Remarks = review.Remarks;
        }
    }

    public Task<(bool Success, string Message)> ReturnAsync(ClaimsPrincipal user, int storeId, DateTime entryDate, string formKey, string? remarks)
        => ReviewAsync(user, storeId, entryDate, formKey, remarks, FormReviewActions.Returned, remarksRequired: true);

    public Task<(bool Success, string Message)> ApproveAsync(ClaimsPrincipal user, int storeId, DateTime entryDate, string formKey, string? remarks)
        => ReviewAsync(user, storeId, entryDate, formKey, remarks, FormReviewActions.Approved, remarksRequired: false);

    public async Task<(bool Success, string Message)> ResubmitAsync(ClaimsPrincipal user, int storeId, DateTime entryDate, string formKey, string? remarks)
    {
        var remarksError = CheckRemarks(remarks, required: true);
        if (remarksError is not null)
        {
            return (false, remarksError);
        }

        if (!CanAccessStore(user, storeId) || !EntryForms.IsAudited(formKey))
        {
            return (false, "That form is not part of the auditor review.");
        }

        var review = await _reviews.FindAsync(storeId, entryDate, formKey);
        if (review is null)
        {
            return (false, "That form is not with the auditor yet.");
        }

        if (!CanCorrect(user, review))
        {
            return (false, "You cannot resubmit this form.");
        }

        if (review.Status != FormReviewStatuses.Returned)
        {
            return (false, "This form is not waiting for a correction.");
        }

        var forms = review.OwnerRole == RoleCodes.Ssvr
            ? await _forms.SsvrAsync(storeId, entryDate)
            : await _forms.DeoAsync(storeId, entryDate);
        if (forms.FirstOrDefault(item => string.Equals(item.FormKey, formKey, StringComparison.OrdinalIgnoreCase)) is not { IsSubmitted: true })
        {
            return (false, "Finish this form before sending it back to the auditor.");
        }

        return await ActAsync(user, storeId, entryDate, formKey, FormReviewActions.Resubmitted, remarks);
    }

    public async Task<(bool Success, string Message)> ReopenAsync(ClaimsPrincipal user, int storeId, DateTime entryDate, string formKey, string? remarks)
    {
        if (!user.IsInRole(RoleCodes.SuperAdmin))
        {
            return (false, "Only Super Admin can reopen an approved form.");
        }

        var remarksError = CheckRemarks(remarks, required: true);
        if (remarksError is not null)
        {
            return (false, remarksError);
        }

        if (!EntryForms.IsAudited(formKey))
        {
            return (false, "That form is not part of the auditor review.");
        }

        var review = await _reviews.FindAsync(storeId, entryDate, formKey);
        if (review is null || review.Status != FormReviewStatuses.Approved)
        {
            return (false, "Only an approved form can be reopened.");
        }

        return await ActAsync(user, storeId, entryDate, formKey, FormReviewActions.Reopened, remarks);
    }

    private Task<(bool Success, string Message)> ReviewAsync(
        ClaimsPrincipal user,
        int storeId,
        DateTime entryDate,
        string formKey,
        string? remarks,
        string action,
        bool remarksRequired)
    {
        if (!user.IsInAnyRole(RoleCodes.Auditor, RoleCodes.SuperAdmin))
        {
            return Task.FromResult((false, "Only the auditor can review this form."));
        }

        var remarksError = CheckRemarks(remarks, remarksRequired);
        if (remarksError is not null)
        {
            return Task.FromResult((false, remarksError));
        }

        if (!CanAccessStore(user, storeId) || !EntryForms.IsAudited(formKey))
        {
            return Task.FromResult((false, "That form is not part of the auditor review."));
        }

        return ActAsync(user, storeId, entryDate, formKey, action, remarks);
    }

    private Task<(bool Success, string Message)> ActAsync(
        ClaimsPrincipal user,
        int storeId,
        DateTime entryDate,
        string formKey,
        string action,
        string? remarks)
        => _reviews.ActAsync(
            storeId,
            entryDate,
            formKey,
            user.GetUserId(),
            user.GetFullName(),
            user.GetRoleCode(),
            action,
            remarks);

    private async Task EnsureOpenedAsync(
        int storeId,
        DateTime entryDate,
        string ownerRole,
        int? consolidatedBy,
        string? consolidatedByName,
        ClaimsPrincipal viewer)
    {
        var userId = consolidatedBy is > 0 ? consolidatedBy.Value : viewer.GetUserId();
        if (userId <= 0)
        {
            return;
        }

        var raisedName = string.IsNullOrWhiteSpace(consolidatedByName) ? viewer.GetFullName() : consolidatedByName;
        if (string.IsNullOrWhiteSpace(raisedName))
        {
            raisedName = FormReviewParty.Name(ownerRole);
        }

        var existing = await _reviews.ForDateAsync(storeId, entryDate);
        var keys = existing.Select(row => row.FormKey).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var form in EntryForms.ForAudit(ownerRole))
        {
            if (keys.Contains(form.Key))
            {
                continue;
            }

            await _reviews.OpenAsync(storeId, entryDate, form, userId, raisedName, ownerRole);
        }
    }

    private async Task<IReadOnlyList<FormReviewRow>> AlertsForAsync(ClaimsPrincipal user)
    {
        if (user.IsInRole(RoleCodes.Auditor))
        {
            return [];
        }

        if (user.IsInRole(RoleCodes.Deo) || user.IsInRole(RoleCodes.Ssvr))
        {
            var storeId = user.GetStoreId();
            if (storeId is null)
            {
                return [];
            }

            var owner = user.IsInRole(RoleCodes.Deo) ? RoleCodes.Deo : RoleCodes.Ssvr;
            return await _reviews.ListAsync(storeId, owner, FormReviewStatuses.Returned);
        }

        if (user.IsInAnyRole(RoleCodes.Admin, RoleCodes.SuperAdmin))
        {
            return await _reviews.ListAsync(null, null, FormReviewStatuses.Returned);
        }

        return [];
    }

    private static IReadOnlyList<FormReviewQueueItem> Queue(IReadOnlyList<FormReviewRow> rows)
        => rows
            .GroupBy(row => (row.StoreId, row.EntryDate.Date, row.StoreName))
            .Select(group => new FormReviewQueueItem
            {
                StoreId = group.Key.StoreId,
                StoreName = group.Key.StoreName,
                EntryDate = group.Key.Date,
                FormCount = group.Count()
            })
            .OrderBy(item => item.EntryDate)
            .ThenBy(item => item.StoreName)
            .ToList();

    private static IReadOnlyList<FormReviewRow> Visible(ClaimsPrincipal user, IReadOnlyList<FormReviewRow> rows)
    {
        if (user.IsInRole(RoleCodes.Deo))
        {
            return rows.Where(row => row.OwnerRole == RoleCodes.Deo).ToList();
        }

        if (user.IsInRole(RoleCodes.Ssvr))
        {
            return rows.Where(row => row.OwnerRole == RoleCodes.Ssvr).ToList();
        }

        return rows;
    }

    private static string? HistoryOwner(ClaimsPrincipal user)
    {
        if (user.IsInRole(RoleCodes.Deo))
        {
            return RoleCodes.Deo;
        }

        if (user.IsInRole(RoleCodes.Ssvr))
        {
            return RoleCodes.Ssvr;
        }

        return null;
    }

    private static List<FormReviewRow> Audited(IReadOnlyList<FormReviewRow> rows)
        => rows.Where(row => EntryForms.IsAudited(row.FormKey)).ToList();

    private static bool CanAccessStore(ClaimsPrincipal user, int storeId)
    {
        if (storeId <= 0)
        {
            return false;
        }

        if (user.IsInAnyRole(RoleCodes.Admin, RoleCodes.SuperAdmin, RoleCodes.Auditor))
        {
            return true;
        }

        return user.GetStoreId() == storeId;
    }

    private static bool CanCorrect(ClaimsPrincipal user, FormReviewRow review)
    {
        if (!CanAccessStore(user, review.StoreId))
        {
            return false;
        }

        if (user.IsInAnyRole(RoleCodes.Admin, RoleCodes.SuperAdmin))
        {
            return true;
        }

        return user.IsInRole(review.OwnerRole) && user.GetStoreId() == review.StoreId;
    }

    private static string? CheckRemarks(string? remarks, bool required)
    {
        var clean = remarks?.Trim() ?? string.Empty;
        if (required && clean.Length == 0)
        {
            return "Enter remarks before continuing.";
        }

        if (clean.Length > 1000)
        {
            return "Remarks cannot be longer than 1000 characters.";
        }

        return null;
    }
}
