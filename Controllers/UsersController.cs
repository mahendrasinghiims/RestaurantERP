using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Models.ViewModels;

namespace RestaurantERP.Controllers;

[Authorize(Roles = RoleCodes.Admin)]
public class UsersController : Controller
{
    private readonly UserRepository _users;
    private readonly StoreRepository _stores;
    private readonly AuditLogRepository _audit;

    public UsersController(UserRepository users, StoreRepository stores, AuditLogRepository audit)
    {
        _users = users;
        _stores = stores;
        _audit = audit;
    }

    public async Task<IActionResult> Index()
        => View(await _users.GetAllAsync());

    public async Task<IActionResult> Create()
    {
        var code = await _users.NextEmployeeCodeAsync();
        var model = new UserEditViewModel
        {
            EmployeeCode = code,
            Username = code,
            PayrollStatus = "Active",
            IsSiteEmployee = true,
            IsActive = true
        };
        await PopulateLookupsAsync(model);
        return View("Edit", model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var user = await _users.GetByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var model = MapToModel(user);
        if (string.IsNullOrWhiteSpace(model.EmployeeCode))
        {
            model.EmployeeCode = await _users.NextEmployeeCodeAsync();
        }
        await PopulateLookupsAsync(model, user.RoleCode);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserEditViewModel model)
    {
        var existing = model.UserId == 0 ? null : await _users.GetByIdAsync(model.UserId);
        if (string.Equals(model.PayrollStatus, "Terminated", StringComparison.OrdinalIgnoreCase) is false)
        {
            model.TerminatedDate = null;
        }

        await PopulateLookupsAsync(model, existing?.RoleCode);

        if (model.UserId == 0 && string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Password is required for a new employee.");
        }

        if (string.IsNullOrWhiteSpace(model.Username) && !string.IsNullOrWhiteSpace(model.EmployeeCode))
        {
            model.Username = model.EmployeeCode;
            ModelState.Remove(nameof(model.Username));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var roles = await _users.GetRolesAsync();
        var role = roles.FirstOrDefault(r => r.RoleId == model.RoleId);
        if (existing?.RoleCode == RoleCodes.Admin)
        {
            if (role?.RoleCode != RoleCodes.Admin)
            {
                ModelState.AddModelError(nameof(model.RoleId), "The Admin account role cannot be changed.");
                return View(model);
            }
        }
        else if (role is null || string.Equals(role.RoleCode, RoleCodes.Admin, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.RoleId), "Select a role from the role master. Admin cannot be assigned here.");
            return View(model);
        }

        var entity = MapToEntity(model);
        var hash = string.IsNullOrWhiteSpace(model.Password) ? null : PasswordHelper.Hash(model.Password);
        var result = await _users.SaveAsync(entity, hash, User.GetUserId());
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(),
            model.UserId == 0 ? "EMPLOYEE_CREATE" : "EMPLOYEE_UPDATE", "User", result.UserId, model.StoreId, result.Message, HttpContext.Connection.RemoteIpAddress?.ToString());

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> States(int countryId)
        => Json(await _users.GetStatesAsync(countryId));

    [HttpGet]
    public async Task<IActionResult> Cities(int stateId)
        => Json(await _users.GetCitiesAsync(stateId));

    [HttpGet]
    public async Task<IActionResult> Designations(int departmentId)
        => Json(await _users.GetDesignationsAsync(departmentId));

    [HttpGet]
    public async Task<IActionResult> SiteInfo(int storeId)
    {
        var store = await _stores.GetByIdAsync(storeId);
        return Json(new { address = store?.Address ?? string.Empty, city = store?.City ?? string.Empty });
    }

    private async Task PopulateLookupsAsync(UserEditViewModel model, string? currentRoleCode = null)
    {
        var roles = await _users.GetRolesAsync();
        if (string.Equals(currentRoleCode, RoleCodes.Admin, StringComparison.OrdinalIgnoreCase))
        {
            roles = roles.Where(r => r.RoleCode == RoleCodes.Admin).ToList();
        }
        else
        {
            roles = roles.Where(r => !string.Equals(r.RoleCode, RoleCodes.Admin, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        ViewBag.Roles = SelectItems(roles.Select(r => new LookupItem { Id = r.RoleId.ToString(), Name = r.RoleName }), model.RoleId?.ToString());
        ViewBag.Stores = SelectItems((await _stores.GetAllAsync(false)).Select(s => new LookupItem { Id = s.StoreId.ToString(), Name = s.StoreName }), model.StoreId?.ToString());
        ViewBag.Countries = SelectItems(await _users.GetCountriesAsync(), model.CountryId?.ToString());
        ViewBag.States = SelectItems(model.CountryId is > 0 ? await _users.GetStatesAsync(model.CountryId.Value) : [], model.StateId?.ToString());
        ViewBag.Cities = SelectItems(model.StateId is > 0 ? await _users.GetCitiesAsync(model.StateId.Value) : [], model.CityId?.ToString());
        ViewBag.Departments = SelectItems(await _users.GetDepartmentsAsync(), model.DepartmentId?.ToString());
        ViewBag.HiringDesignations = SelectItems(await _users.GetDesignationsAsync(model.DepartmentId), model.HiringDesignationId);
        ViewBag.PayrollDesignations = SelectItems(await _users.GetDesignationsAsync(), model.PayrollDesignationId);
        ViewBag.PayrollCompanies = SelectItems(await _users.GetPayrollCompaniesAsync(), model.PayrollCompanyId);
        ViewBag.ImmigrationStatuses = StringSelect(["Citizen", "Permanent Resident", "Work Permit", "Student Permit", "Other"], model.ImmigrationStatus);
        ViewBag.PayrollStatuses = StringSelect(["Active", "Inactive", "On Leave", "Terminated"], model.PayrollStatus);
        ViewBag.PayrollTypes = StringSelect(["Hourly", "Salary", "Contract"], model.PayrollType);
        ViewBag.HouseTypes = StringSelect(["FOH", "HOH"], model.HouseType);
    }

    private static SelectList SelectItems(IEnumerable<LookupItem> items, string? selected)
        => new(items, "Id", "Name", selected);

    private static SelectList StringSelect(IEnumerable<string> items, string? selected)
        => new(items.Select(value => new LookupItem { Id = value, Name = value }), "Id", "Name", selected);

    private static UserEditViewModel MapToModel(AppUser user) => new()
    {
        UserId = user.UserId,
        Username = user.Username,
        FullName = user.FullName,
        Email = user.Email,
        Mobile = user.Mobile,
        RoleId = user.RoleId,
        StoreId = user.StoreId,
        IsActive = user.IsActive,
        EmployeeCode = user.EmployeeCode ?? string.Empty,
        SiteAddress = user.SiteAddress,
        CountryId = user.CountryId,
        StateId = user.StateId,
        CityId = user.CityId,
        DepartmentId = user.DepartmentId,
        PostalCode = user.PostalCode,
        ImmigrationStatus = user.ImmigrationStatus,
        EmergencyContactNo = user.EmergencyContactNo,
        StandardRatePerHour = user.StandardRatePerHour,
        Tax = user.Tax,
        PayrollCompanyId = user.PayrollCompanyId,
        TerminatedDate = user.TerminatedDate,
        VacationPayPercent = user.VacationPayPercent,
        HireDate = user.HireDate,
        ImmigrationExpiryDate = user.ImmigrationExpiryDate,
        PayrollStatus = string.IsNullOrWhiteSpace(user.PayrollStatus) ? "Active" : user.PayrollStatus,
        PayrollRate = user.PayrollRate,
        OtHoursRate = user.OtHoursRate,
        PayrollType = user.PayrollType,
        ResidentialAddress = user.ResidentialAddress,
        Sin = user.Sin,
        EmergencyContactName = user.EmergencyContactName,
        HiringDesignationId = user.HiringDesignationId,
        PayrollDesignationId = user.PayrollDesignationId,
        CashRate = user.CashRate,
        StatHoursRate = user.StatHoursRate,
        IsSiteEmployee = user.IsSiteEmployee,
        IsCashOnly = user.IsCashOnly,
        OtHoursLimit = user.OtHoursLimit,
        HouseType = user.HouseType
    };

    private static AppUser MapToEntity(UserEditViewModel model) => new()
    {
        UserId = model.UserId,
        Username = model.Username.Trim(),
        FullName = model.FullName.Trim(),
        Email = model.Email,
        Mobile = model.Mobile,
        RoleId = model.RoleId ?? 0,
        StoreId = model.StoreId,
        IsActive = model.IsActive,
        EmployeeCode = model.EmployeeCode.Trim(),
        SiteAddress = model.SiteAddress,
        CountryId = model.CountryId,
        StateId = model.StateId,
        CityId = model.CityId,
        DepartmentId = model.DepartmentId,
        PostalCode = model.PostalCode,
        ImmigrationStatus = model.ImmigrationStatus,
        EmergencyContactNo = model.EmergencyContactNo,
        StandardRatePerHour = model.StandardRatePerHour,
        Tax = model.Tax,
        PayrollCompanyId = model.PayrollCompanyId,
        TerminatedDate = model.TerminatedDate,
        VacationPayPercent = model.VacationPayPercent,
        HireDate = model.HireDate,
        ImmigrationExpiryDate = model.ImmigrationExpiryDate,
        PayrollStatus = model.PayrollStatus,
        PayrollRate = model.PayrollRate,
        OtHoursRate = model.OtHoursRate,
        PayrollType = model.PayrollType,
        ResidentialAddress = model.ResidentialAddress,
        Sin = model.Sin,
        EmergencyContactName = model.EmergencyContactName,
        HiringDesignationId = model.HiringDesignationId,
        PayrollDesignationId = model.PayrollDesignationId,
        CashRate = model.CashRate,
        StatHoursRate = model.StatHoursRate,
        IsSiteEmployee = model.IsSiteEmployee,
        IsCashOnly = model.IsCashOnly,
        OtHoursLimit = model.OtHoursLimit,
        HouseType = string.IsNullOrWhiteSpace(model.HouseType) ? null : model.HouseType
    };
}
