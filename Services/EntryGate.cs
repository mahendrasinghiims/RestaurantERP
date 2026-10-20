using System.Security.Claims;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Services;

public readonly record struct EntryPermission(bool CanEdit, string? Note);

public class EntryGate
{
    public const string SsvrConsolidatedNote = "SSVR consolidated this date. SSVR cannot change it. Super Admin can still change it.";
    public const string DeoConsolidatedNote = "DEO consolidated this date. DEO cannot change it. Super Admin can still change it.";

    private readonly EntryStartRepository _starts;

    public EntryGate(EntryStartRepository starts)
    {
        _starts = starts;
    }

    public Task StartAsync(int storeId, DateTime entryDate, int userId)
        => _starts.StartAsync(storeId, entryDate, userId);

    public Task<bool> IsStartedAsync(int storeId, DateTime entryDate)
        => _starts.IsStartedAsync(storeId, entryDate);

    public Task<IReadOnlyList<DateTime>> ListStartedAsync(int storeId)
        => _starts.ListAsync(storeId);

    public Task<EntryConsolidation> GetConsolidationAsync(int storeId, DateTime entryDate)
        => _starts.GetConsolidationAsync(storeId, entryDate);

    public async Task<bool> IsSsvrConsolidatedAsync(int storeId, DateTime entryDate)
        => (await GetConsolidationAsync(storeId, entryDate)).SsvrConsolidated;

    public async Task<bool> IsDeoConsolidatedAsync(int storeId, DateTime entryDate)
        => (await GetConsolidationAsync(storeId, entryDate)).DeoConsolidated;

    public Task<(bool Success, string Message)> ConsolidateAsync(int storeId, DateTime entryDate, string roleCode, int userId)
        => _starts.ConsolidateAsync(storeId, entryDate, roleCode, userId);

    public async Task<EntryPermission> SsvrTask(ClaimsPrincipal user, int storeId, DateTime entryDate, bool isLocked = false)
    {
        if (await BlocksSsvrEditsAsync(user, storeId, entryDate))
        {
            return new EntryPermission(false, SsvrConsolidatedNote);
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
            return new EntryPermission(false, "Attendance and EOD preparation are entered by SSVR.");
        }

        return new EntryPermission(false, "This form cannot be edited with your current role.");
    }

    public async Task<EntryPermission> TransactionAsync(ClaimsPrincipal user, int storeId, DateTime entryDate)
    {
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

    private async Task<bool> BlocksSsvrEditsAsync(ClaimsPrincipal user, int storeId, DateTime entryDate)
        => storeId > 0
           && !user.IsInRole(RoleCodes.SuperAdmin)
           && await IsSsvrConsolidatedAsync(storeId, entryDate);

    private async Task<bool> BlocksDeoEditsAsync(ClaimsPrincipal user, int storeId, DateTime entryDate)
        => storeId > 0
           && !user.IsInRole(RoleCodes.SuperAdmin)
           && await IsDeoConsolidatedAsync(storeId, entryDate);
}
