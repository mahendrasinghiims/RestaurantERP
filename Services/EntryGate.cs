using System.Security.Claims;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Services;

public readonly record struct EntryPermission(bool CanEdit, string? Note);

public class EntryGate
{
    public const string SsvrConsolidatedNote = "SSVR sent this form to the auditor. It cannot be changed unless the auditor returns this form to the initiator.";
    public const string DeoConsolidatedNote = "DEO sent this form to the auditor. It cannot be changed unless the auditor returns this form to the initiator.";
    public const string ApprovedNote = "This form is approved and completed. It cannot be changed unless Super Admin reopens this form.";
    public const string UnderReviewNote = "This form is with the auditor. It cannot be changed unless the auditor returns this form to the initiator.";
    public const string ReturnedNote = "The auditor returned this form to the initiator. Correct it, then resubmit this form from the dashboard.";

    private readonly EntryStartRepository _starts;
    private readonly FormReviewRepository _reviews;
    private readonly EntryDateSession _dates;

    public EntryGate(EntryStartRepository starts, FormReviewRepository reviews, EntryDateSession dates)
    {
        _starts = starts;
        _reviews = reviews;
        _dates = dates;
    }

    public Task StartAsync(int storeId, DateTime entryDate, int userId)
        => _starts.StartAsync(storeId, entryDate, userId);

    public Task<bool> IsStartedAsync(int storeId, DateTime entryDate)
        => _starts.IsStartedAsync(storeId, entryDate);

    public Task<IReadOnlyList<DateTime>> ListStartedAsync(int storeId)
        => _starts.ListAsync(storeId);

    public Task SetInitialDateAsync(int storeId, DateTime entryDate, int userId)
        => _starts.SetInitialDateAsync(storeId, entryDate, userId);

    public async Task<EntryDateSequence> SequenceAsync(int storeId, string roleCode)
    {
        var initial = await _starts.GetInitialDateAsync(storeId);
        if (initial is null)
        {
            return EntryDateSequence.Unset;
        }

        var started = (await ListStartedAsync(storeId))
            .Select(date => date.Date)
            .Where(date => date >= initial.Value)
            .ToHashSet();
        var open = (await _starts.ListOpenAsync(storeId, roleCode))
            .Select(date => date.Date)
            .ToHashSet();
        var returned = (await _reviews.ListAsync(storeId, roleCode, FormReviewStatuses.Returned))
            .Where(row => EntryForms.IsAudited(row.FormKey))
            .Select(row => row.EntryDate.Date)
            .ToHashSet();

        var next = initial.Value;
        while (started.Contains(next) && !open.Contains(next) && !returned.Contains(next))
        {
            next = next.AddDays(1);
        }

        return new EntryDateSequence(initial.Value, next);
    }

    public Task<EntryConsolidation> GetConsolidationAsync(int storeId, DateTime entryDate)
        => _starts.GetConsolidationAsync(storeId, entryDate);

    public async Task<bool> IsSsvrConsolidatedAsync(int storeId, DateTime entryDate)
        => (await GetConsolidationAsync(storeId, entryDate)).SsvrConsolidated;

    public async Task<bool> IsDeoConsolidatedAsync(int storeId, DateTime entryDate)
        => (await GetConsolidationAsync(storeId, entryDate)).DeoConsolidated;

    public Task<(bool Success, string Message)> ConsolidateAsync(int storeId, DateTime entryDate, string roleCode, int userId)
        => _starts.ConsolidateAsync(storeId, entryDate, roleCode, userId);

    public async Task<EntryPermission> SsvrTask(ClaimsPrincipal user, int storeId, DateTime entryDate, bool isLocked = false, string? formKey = null)
    {
        var sequenceBlock = await SequenceBlockAsync(user, storeId, entryDate, RoleCodes.Ssvr);
        if (sequenceBlock is EntryPermission blocked)
        {
            return blocked;
        }

        if (!IsEodPreparation(formKey))
        {
            var reviewed = await ReviewedAsync(user, storeId, entryDate, formKey);
            if (reviewed is EntryPermission reviewPermission)
            {
                return reviewPermission;
            }

            if (await BlocksSsvrEditsAsync(user, storeId, entryDate))
            {
                return new EntryPermission(false, SsvrConsolidatedNote);
            }
        }

        if (isLocked && !user.IsInRole(RoleCodes.SuperAdmin))
        {
            return new EntryPermission(false, "This date is locked.");
        }

        if (user.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Auditor, RoleCodes.Admin, RoleCodes.SuperAdmin))
        {
            return new EntryPermission(true, null);
        }

        if (user.IsInRole(RoleCodes.Deo))
        {
            return new EntryPermission(false, "This form is entered by SSVR.");
        }

        return new EntryPermission(false, "This form cannot be edited with your current role.");
    }

    public async Task<EntryPermission> TransactionAsync(ClaimsPrincipal user, int storeId, DateTime entryDate, string? formKey = null)
    {
        var sequenceBlock = await SequenceBlockAsync(user, storeId, entryDate, RoleCodes.Deo);
        if (sequenceBlock is EntryPermission blocked)
        {
            return blocked;
        }

        var reviewed = await ReviewedAsync(user, storeId, entryDate, formKey);
        if (reviewed is EntryPermission reviewPermission)
        {
            return reviewPermission;
        }

        if (await BlocksDeoEditsAsync(user, storeId, entryDate))
        {
            return new EntryPermission(false, DeoConsolidatedNote);
        }

        if (user.IsInAnyRole(RoleCodes.Auditor, RoleCodes.Admin, RoleCodes.SuperAdmin))
        {
            return new EntryPermission(true, null);
        }

        if (user.IsInRole(RoleCodes.Ssvr))
        {
            return new EntryPermission(false, "This form is entered by DEO.");
        }

        if (user.IsInRole(RoleCodes.Deo))
        {
            return new EntryPermission(true, null);
        }

        return new EntryPermission(false, "This form cannot be edited with your current role.");
    }

    private async Task<EntryPermission?> ReviewedAsync(ClaimsPrincipal user, int storeId, DateTime entryDate, string? formKey)
    {
        if (string.IsNullOrWhiteSpace(formKey) || storeId <= 0)
        {
            return null;
        }

        var review = await _reviews.FindAsync(storeId, entryDate, formKey);
        if (review is null)
        {
            return null;
        }

        if (review.Status == FormReviewStatuses.Approved)
        {
            return new EntryPermission(false, ApprovedNote);
        }

        if (review.Status == FormReviewStatuses.Returned)
        {
            var canCorrect = user.IsInRole(RoleCodes.SuperAdmin)
                || user.IsInRole(RoleCodes.Admin)
                || (user.IsInRole(review.OwnerRole) && user.GetStoreId() == storeId)
                || OpenedFromReview(user, storeId, entryDate);
            return canCorrect
                ? new EntryPermission(true, ReturnedNote)
                : new EntryPermission(false, "This form was returned for correction.");
        }

        if (user.IsInRole(RoleCodes.SuperAdmin) || OpenedFromReview(user, storeId, entryDate))
        {
            return new EntryPermission(true, null);
        }

        return new EntryPermission(false, UnderReviewNote);
    }

    private async Task<EntryPermission?> SequenceBlockAsync(ClaimsPrincipal user, int storeId, DateTime entryDate, string roleCode)
    {
        if (storeId <= 0 || !user.IsInRole(roleCode))
        {
            return null;
        }

        var sequence = await SequenceAsync(storeId, roleCode);
        if (!sequence.HasStart || sequence.Allows(entryDate))
        {
            return null;
        }

        return new EntryPermission(false, entryDate.Date < sequence.InitialDate
            ? sequence.ViewOnlyNote
            : sequence.BlockMessage(entryDate));
    }

    private bool OpenedFromReview(ClaimsPrincipal user, int storeId, DateTime entryDate)
        => _dates.IsReviewOpen(storeId, entryDate)
           && user.IsInAnyRole(RoleCodes.Auditor, RoleCodes.Admin, RoleCodes.SuperAdmin);

    private static bool IsEodPreparation(string? formKey)
        => string.Equals(formKey, EntryForms.EodPreparation, StringComparison.OrdinalIgnoreCase);

    private async Task<bool> BlocksSsvrEditsAsync(ClaimsPrincipal user, int storeId, DateTime entryDate)
        => storeId > 0
           && !user.IsInRole(RoleCodes.SuperAdmin)
           && await IsSsvrConsolidatedAsync(storeId, entryDate);

    private async Task<bool> BlocksDeoEditsAsync(ClaimsPrincipal user, int storeId, DateTime entryDate)
        => storeId > 0
           && !user.IsInRole(RoleCodes.SuperAdmin)
           && await IsDeoConsolidatedAsync(storeId, entryDate);
}
