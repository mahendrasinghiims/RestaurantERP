using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Controllers;

[Authorize]
public class AttendanceController : Controller
{
    private readonly AttendanceRepository _attendance;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;

    public AttendanceController(AttendanceRepository attendance, StoreRepository stores, AuditLogRepository audit)
    {
        _attendance = attendance;
        _stores = stores;
        _audit = audit;
    }

    public Task<IActionResult> Foh(int? storeId, string? period)
        => SheetAsync(AttendanceTypes.Foh, storeId, period);

    public Task<IActionResult> Hoh(int? storeId, string? period)
        => SheetAsync(AttendanceTypes.Hoh, storeId, period);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.Operations)]
    public async Task<IActionResult> Save(AttendanceSaveInput input)
    {
        if (!AttendanceTypes.IsValid(input.HouseType))
        {
            return BadRequest();
        }

        if (!OwnsStore(input.StoreId))
        {
            return Forbid();
        }

        if (input.Month is < 1 or > 12 || input.Year is < 2000 or > 2100)
        {
            TempData["Error"] = "Choose a valid month.";
            return RedirectToSheet(input);
        }

        var days = DateTime.DaysInMonth(input.Year, input.Month);
        foreach (var cell in input.Cells)
        {
            if (cell.WorkDate.Year != input.Year || cell.WorkDate.Month != input.Month || cell.WorkDate.Day > days)
            {
                TempData["Error"] = "A day on this sheet is outside the selected month.";
                return RedirectToSheet(input);
            }

            if (!HoursOk(cell.PayrollHours) || !HoursOk(cell.MealHours))
            {
                TempData["Error"] = "Hours must be between 0 and 24.";
                return RedirectToSheet(input);
            }
        }

        var result = await _attendance.SaveAsync(input, User.GetUserId());
        if (result.Success)
        {
            await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
                "ATTENDANCE_SAVE", "Attendance", null, input.StoreId,
                $"{input.HouseType} {input.Year}-{input.Month:00}", Ip());
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }

        return RedirectToSheet(input);
    }

    private async Task<IActionResult> SheetAsync(string houseType, int? storeId, string? period)
    {
        var (year, month) = ParsePeriod(period);
        var store = await ResolveStoreAsync(storeId);
        if (store.Error is not null)
        {
            TempData["Error"] = store.Error;
            return View("Sheet", EmptyPage(houseType, year, month));
        }

        var page = await LoadPageAsync(houseType, store.StoreId, year, month, store.StoreLocked);
        return View("Sheet", page);
    }

    private async Task<AttendanceSheetPage> LoadPageAsync(string houseType, int storeId, int year, int month, bool storeLocked)
    {
        var employees = await _attendance.GetEmployeesAsync(storeId, houseType);
        var entries = await _attendance.GetEntriesAsync(storeId, houseType, year, month);
        var lookup = entries.ToDictionary(entry => (entry.UserId, entry.WorkDate.Date));
        var daysInMonth = DateTime.DaysInMonth(year, month);
        var formIndex = 0;
        var days = Enumerable.Range(1, daysInMonth).Select(day =>
        {
            var date = new DateTime(year, month, day);
            return new AttendanceDayRow
            {
                WorkDate = date,
                Cells = employees.Select(employee =>
                {
                    var entry = lookup.TryGetValue((employee.UserId, date), out var saved)
                        ? saved
                        : new AttendanceEntry { UserId = employee.UserId, WorkDate = date };
                    entry.Index = formIndex++;
                    return entry;
                }).ToList()
            };
        }).ToList();

        var store = await _stores.GetByIdAsync(storeId);
        await PopulateStoresAsync(storeId);
        return new AttendanceSheetPage
        {
            HouseType = houseType,
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = CanEdit(),
            Year = year,
            Month = month,
            Employees = employees,
            Days = days
        };
    }

    private static bool HoursOk(decimal? hours)
        => hours is null || (hours >= 0 && hours <= 24);

    private static (int Year, int Month) ParsePeriod(string? period)
    {
        if (DateTime.TryParseExact(period, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return (date.Year, date.Month);
        }

        var today = DateTime.Today;
        return (today.Year, today.Month);
    }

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

    private static AttendanceSheetPage EmptyPage(string houseType, int year, int month) => new()
    {
        HouseType = houseType,
        Year = year,
        Month = month,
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
            new { storeId = input.StoreId, period = $"{input.Year:0000}-{input.Month:00}" });

    private string? Ip() => HttpContext.Connection.RemoteIpAddress?.ToString();
}
