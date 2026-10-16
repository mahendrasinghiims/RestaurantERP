using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Services;

namespace RestaurantERP.Controllers;

[Authorize]
public class AttendanceController : Controller
{
    private readonly AttendanceRepository _attendance;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EntryDateSession _entryDate;

    public AttendanceController(
        AttendanceRepository attendance,
        StoreRepository stores,
        AuditLogRepository audit,
        EntryDateSession entryDate)
    {
        _attendance = attendance;
        _stores = stores;
        _audit = audit;
        _entryDate = entryDate;
    }

    public Task<IActionResult> Foh(int? storeId)
        => SheetAsync(AttendanceTypes.Foh, storeId);

    public Task<IActionResult> Hoh(int? storeId)
        => SheetAsync(AttendanceTypes.Hoh, storeId);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.Operations)]
    public async Task<IActionResult> Save(AttendanceSaveInput input)
    {
        if (_entryDate.Date is not DateTime workDate)
        {
            TempData["Error"] = "Choose the data entry date on the dashboard first.";
            return RedirectToAction("Index", "Dashboard");
        }

        if (!AttendanceTypes.IsValid(input.HouseType))
        {
            return BadRequest();
        }

        if (!OwnsStore(input.StoreId))
        {
            return Forbid();
        }

        foreach (var cell in input.Cells)
        {
            cell.WorkDate = workDate;
            if (!HoursOk(cell.PayrollHours) || !HoursOk(cell.MealHours))
            {
                TempData["Error"] = "Hours must be between 0 and 24.";
                return RedirectToSheet(input);
            }
        }

        var result = await _attendance.SaveAsync(input, User.GetUserId(), workDate);
        if (result.Success)
        {
            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "ATTENDANCE_SAVE", "Attendance", null, input.StoreId,
                $"{input.HouseType} {workDate:yyyy-MM-dd}", Ip());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToSheet(input);
    }

    private async Task<IActionResult> SheetAsync(string houseType, int? storeId)
    {
        if (_entryDate.Date is not DateTime workDate)
        {
            TempData["Error"] = "Choose the data entry date on the dashboard first.";
            return RedirectToAction("Index", "Dashboard");
        }

        var store = await ResolveStoreAsync(storeId ?? _entryDate.StoreId);
        if (store.Error is not null)
        {
            TempData["Error"] = store.Error;
            return View("Sheet", EmptyPage(houseType, workDate));
        }

        var page = await LoadPageAsync(houseType, store.StoreId, workDate, store.StoreLocked);
        return View("Sheet", page);
    }

    private async Task<AttendanceSheetPage> LoadPageAsync(string houseType, int storeId, DateTime workDate, bool storeLocked)
    {
        var employees = await _attendance.GetEmployeesAsync(storeId, houseType);
        var entries = await _attendance.GetEntriesAsync(storeId, houseType, workDate);
        var lookup = entries.ToDictionary(entry => entry.UserId);
        var formIndex = 0;
        var day = new AttendanceDayRow
        {
            WorkDate = workDate.Date,
            Cells = employees.Select(employee =>
            {
                var entry = lookup.TryGetValue(employee.UserId, out var saved)
                    ? saved
                    : new AttendanceEntry { UserId = employee.UserId, WorkDate = workDate.Date };
                entry.WorkDate = workDate.Date;
                entry.Index = formIndex++;
                return entry;
            }).ToList()
        };

        var store = await _stores.GetByIdAsync(storeId);
        await PopulateStoresAsync(storeId);
        return new AttendanceSheetPage
        {
            HouseType = houseType,
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = CanEdit(),
            WorkDate = workDate.Date,
            Employees = employees,
            Days = [day]
        };
    }

    private static bool HoursOk(decimal? hours)
        => hours is null || (hours >= 0 && hours <= 24);

    private async Task<(int StoreId, bool StoreLocked, string? Error)> ResolveStoreAsync(int? requested)
    {
        if (User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo))
        {
            var own = User.GetStoreId();
            return own is null
                ? (0, true, "Your account is not assigned to a store.")
                : (own.Value, true, null);
        }

        if (requested is > 0)
        {
            return (requested.Value, false, null);
        }

        var stores = await _stores.GetAllAsync();
        return stores.Count == 0
            ? (0, false, "Add a store before entering attendance.")
            : (stores[0].StoreId, false, null);
    }

    private static AttendanceSheetPage EmptyPage(string houseType, DateTime workDate) => new()
    {
        HouseType = houseType,
        WorkDate = workDate.Date,
        CanEdit = false,
        StoreLocked = true
    };

    private bool OwnsStore(int storeId)
    {
        if (!User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo))
        {
            return storeId > 0;
        }

        return User.GetStoreId() == storeId;
    }

    private bool CanEdit()
        => User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo, RoleCodes.Admin, RoleCodes.SuperAdmin);

    private async Task PopulateStoresAsync(int selected)
    {
        var stores = User.IsInAnyRole(RoleCodes.Ssvr, RoleCodes.Deo)
            ? (await _stores.GetAllAsync()).Where(s => s.StoreId == User.GetStoreId()).ToList()
            : (await _stores.GetAllAsync()).ToList();
        ViewBag.Stores = new SelectList(stores, "StoreId", "StoreName", selected);
    }

    private IActionResult RedirectToSheet(AttendanceSaveInput input)
        => RedirectToAction(input.HouseType == AttendanceTypes.Hoh ? nameof(Hoh) : nameof(Foh),
            new { storeId = input.StoreId });

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
