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
    private readonly EodRepository _eod;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;
    private readonly EntryGate _gate;
    private readonly EntryDateSession _entryDate;

    public AttendanceController(
        AttendanceRepository attendance,
        EodRepository eod,
        StoreRepository stores,
        AuditLogRepository audit,
        EntryGate gate,
        EntryDateSession entryDate)
    {
        _attendance = attendance;
        _eod = eod;
        _stores = stores;
        _audit = audit;
        _gate = gate;
        _entryDate = entryDate;
    }

    public Task<IActionResult> Foh(int? storeId)
        => SheetAsync(AttendanceTypes.Foh, storeId);

    public Task<IActionResult> Hoh(int? storeId)
        => SheetAsync(AttendanceTypes.Hoh, storeId);

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleCodes.SsvrTasks)]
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

        var access = await _gate.SsvrTask(User, input.StoreId, workDate, formKey: EntryForms.AttendanceKey(input.HouseType));
        if (!access.CanEdit)
        {
            TempData["Error"] = access.Note;
            return RedirectToSheet(input);
        }

        if (!ModelState.IsValid)
        {
            TempData["Error"] = FieldRules.BindingMessage(ModelState);
            return RedirectToSheet(input);
        }

        foreach (var cell in input.Cells)
        {
            cell.WorkDate = workDate;
            if (!HoursOk(cell.PayrollHours) || !HoursOk(cell.MealHours))
            {
                TempData["Error"] = FieldRules.HoursMessage;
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
        var access = await _gate.SsvrTask(User, storeId, workDate, formKey: EntryForms.AttendanceKey(houseType));
        ViewBag.EditNote = access.Note;
        var page = new AttendanceSheetPage
        {
            HouseType = houseType,
            StoreId = storeId,
            StoreName = store?.StoreName,
            StoreLocked = storeLocked,
            CanEdit = access.CanEdit,
            WorkDate = workDate.Date,
            Employees = employees,
            Days = [day]
        };

        var otherHouse = houseType == AttendanceTypes.Hoh ? AttendanceTypes.Foh : AttendanceTypes.Hoh;
        var otherEntries = await _attendance.GetEntriesAsync(storeId, otherHouse, workDate);
        var (eod, _) = await _eod.GetAsync(storeId, workDate);
        page.ShowLabor = true;
        page.OtherHousePayrollHours = otherEntries.Sum(entry => entry.PayrollHours ?? 0m);
        page.RestaurantNetSale = NetSale(eod.Sales, "Restaurant");
        page.SkipNetSale = NetSale(eod.Sales, "Skip");
        page.UberNetSale = NetSale(eod.Sales, "Uber");
        page.DoordashNetSale = NetSale(eod.Sales, "Doordash");

        return page;
    }

    private static decimal NetSale(IEnumerable<EodSaleLine> sales, string saleType)
        => sales.FirstOrDefault(line => string.Equals(line.SaleType, saleType, StringComparison.OrdinalIgnoreCase))?.NetSale ?? 0m;

    private static bool HoursOk(decimal? hours) => FieldRules.IsHours(hours);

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
