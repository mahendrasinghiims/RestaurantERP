using System.Data;
using Microsoft.Data.SqlClient;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class UserRepository
{
    private readonly SqlHelper _sql;

    public UserRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<AppUser?> GetByUsernameAsync(string username)
    {
        var table = await _sql.QueryAsync("dbo.usp_User_GetByUsername",
            SqlHelper.P("@Username", username, SqlDbType.NVarChar, 50));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0], includeHash: true);
    }

    public async Task<AppUser?> GetByIdAsync(int userId)
    {
        var table = await _sql.QueryAsync("dbo.usp_User_GetById",
            SqlHelper.P("@UserId", userId, SqlDbType.Int));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0], includeHash: false);
    }

    public async Task<IReadOnlyList<AppUser>> GetAllAsync()
    {
        var table = await _sql.QueryAsync("dbo.usp_User_GetAll");
        return table.AsEnumerable().Select(row => Map(row, includeHash: false)).ToList();
    }

    public async Task<IReadOnlyList<AppRole>> GetRolesAsync()
    {
        var table = await _sql.QueryAsync("dbo.usp_Role_GetAll");
        return table.AsEnumerable().Select(row => new AppRole
        {
            RoleId = row.Field<int>("RoleId"),
            RoleCode = row.Field<string>("RoleCode")!,
            RoleName = row.Field<string>("RoleName")!,
            Description = row.Field<string?>("Description")
        }).ToList();
    }

    public async Task UpdateLastLoginAsync(int userId)
        => await _sql.ExecuteAsync("dbo.usp_User_UpdateLastLogin", SqlHelper.P("@UserId", userId, SqlDbType.Int));

    public async Task<string> NextEmployeeCodeAsync()
    {
        var table = await _sql.QueryAsync("dbo.usp_EmployeeProfile_NextCode");
        return table.Rows.Count == 0 ? "EMP00001" : Convert.ToString(table.Rows[0]["EmployeeCode"]) ?? "EMP00001";
    }

    public async Task<(bool Success, string Message, int UserId)> SaveAsync(AppUser user, string? passwordHash, int createdBy)
    {
        var newId = SqlHelper.Output("@NewUserId", SqlDbType.Int);
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);

        await _sql.ExecuteWithOutputsAsync("dbo.usp_User_Save",
        [
            SqlHelper.P("@UserId", user.UserId, SqlDbType.Int),
            SqlHelper.P("@Username", user.Username, SqlDbType.NVarChar, 50),
            SqlHelper.P("@PasswordHash", passwordHash, SqlDbType.NVarChar, 256),
            SqlHelper.P("@FullName", user.FullName, SqlDbType.NVarChar, 120),
            SqlHelper.P("@Email", user.Email, SqlDbType.NVarChar, 120),
            SqlHelper.P("@Mobile", user.Mobile, SqlDbType.NVarChar, 20),
            SqlHelper.P("@RoleId", user.RoleId, SqlDbType.Int),
            SqlHelper.P("@StoreId", user.StoreId, SqlDbType.Int),
            SqlHelper.P("@IsActive", user.IsActive, SqlDbType.Bit),
            SqlHelper.P("@CreatedBy", createdBy, SqlDbType.Int),
            newId, success, message
        ]);

        var userId = Convert.ToInt32(newId.Value);
        var ok = Convert.ToBoolean(success.Value);
        var msg = Convert.ToString(message.Value) ?? string.Empty;
        if (!ok)
        {
            return (false, msg, userId);
        }

        var profileResult = await SaveProfileAsync(userId, user);
        if (!profileResult.Success)
        {
            return profileResult with { UserId = userId };
        }

        return (true, user.UserId == 0 ? "Employee profile created." : "Employee profile updated.", userId);
    }

    public async Task<IReadOnlyList<LookupItem>> GetCountriesAsync()
        => await QueryLookupAsync("SELECT CountryId AS Id, CountryName AS Name FROM dbo.tbl_Country ORDER BY CountryName");

    public async Task<IReadOnlyList<LookupItem>> GetStatesAsync(int countryId)
        => await QueryLookupAsync(
            "SELECT StateId AS Id, StateName AS Name FROM dbo.tbl_State WHERE CountryId = @Id ORDER BY StateName",
            SqlHelper.P("@Id", countryId, SqlDbType.Int));

    public async Task<IReadOnlyList<LookupItem>> GetCitiesAsync(int stateId)
        => await QueryLookupAsync(
            "SELECT CityId AS Id, CityName AS Name FROM dbo.tbl_City WHERE StateId = @Id ORDER BY CityName",
            SqlHelper.P("@Id", stateId, SqlDbType.Int));

    public async Task<IReadOnlyList<LookupItem>> GetDepartmentsAsync()
        => await QueryLookupAsync("SELECT DepartmentId AS Id, DepartmentName AS Name FROM dbo.tbl_Department ORDER BY DepartmentName");

    public async Task<IReadOnlyList<LookupItem>> GetDesignationsAsync(int? departmentId = null)
    {
        if (departmentId is > 0)
        {
            return await QueryLookupAsync(
                "SELECT CAST(DesignationId AS NVARCHAR(20)) AS Id, DesignationName AS Name FROM dbo.tbl_Designation WHERE DepartmentId = @Id ORDER BY DesignationName",
                SqlHelper.P("@Id", departmentId, SqlDbType.Int));
        }

        return await QueryLookupAsync(
            "SELECT CAST(DesignationId AS NVARCHAR(20)) AS Id, DesignationName AS Name FROM dbo.tbl_Designation ORDER BY DesignationName");
    }

    public async Task<IReadOnlyList<LookupItem>> GetPayrollCompaniesAsync()
        => await QueryLookupAsync(
            "SELECT CAST(PayrollCompanyId AS NVARCHAR(20)) AS Id, PayrollCompanyName AS Name FROM dbo.tbl_PayrollCompany ORDER BY PayrollCompanyName");

    private async Task<IReadOnlyList<LookupItem>> QueryLookupAsync(string sql, params SqlParameter[] parameters)
    {
        try
        {
            var table = await _sql.QueryTextAsync(sql, parameters);
            return table.AsEnumerable()
                .Select(row => new LookupItem
                {
                    Id = Convert.ToString(row["Id"]) ?? string.Empty,
                    Name = Convert.ToString(row["Name"]) ?? string.Empty
                })
                .Where(item => !string.IsNullOrWhiteSpace(item.Id))
                .ToList();
        }
        catch (SqlException)
        {
            return [];
        }
    }

    private async Task<(bool Success, string Message, int UserId)> SaveProfileAsync(int userId, AppUser user)
    {
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);

        await _sql.ExecuteWithOutputsAsync("dbo.usp_EmployeeProfile_Save",
        [
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            SqlHelper.P("@EmployeeCode", user.EmployeeCode, SqlDbType.NVarChar, 20),
            SqlHelper.P("@SiteAddress", user.SiteAddress, SqlDbType.NVarChar, 250),
            SqlHelper.P("@CountryId", user.CountryId, SqlDbType.Int),
            SqlHelper.P("@StateId", user.StateId, SqlDbType.Int),
            SqlHelper.P("@CityId", user.CityId, SqlDbType.Int),
            SqlHelper.P("@DepartmentId", user.DepartmentId, SqlDbType.Int),
            SqlHelper.P("@PostalCode", user.PostalCode, SqlDbType.NVarChar, 20),
            SqlHelper.P("@ImmigrationStatus", user.ImmigrationStatus, SqlDbType.NVarChar, 50),
            SqlHelper.P("@EmergencyContactNo", user.EmergencyContactNo, SqlDbType.NVarChar, 50),
            SqlHelper.P("@StandardRatePerHour", user.StandardRatePerHour, SqlDbType.Decimal),
            SqlHelper.P("@Tax", user.Tax, SqlDbType.Decimal),
            SqlHelper.P("@PayrollCompanyId", user.PayrollCompanyId, SqlDbType.NVarChar, 20),
            SqlHelper.P("@TerminatedDate", user.TerminatedDate, SqlDbType.Date),
            SqlHelper.P("@VacationPayPercent", user.VacationPayPercent, SqlDbType.Decimal),
            SqlHelper.P("@HireDate", user.HireDate, SqlDbType.Date),
            SqlHelper.P("@ImmigrationExpiryDate", user.ImmigrationExpiryDate, SqlDbType.Date),
            SqlHelper.P("@PayrollStatus", user.PayrollStatus, SqlDbType.NVarChar, 30),
            SqlHelper.P("@PayrollRate", user.PayrollRate, SqlDbType.Decimal),
            SqlHelper.P("@OtHoursRate", user.OtHoursRate, SqlDbType.Decimal),
            SqlHelper.P("@PayrollType", user.PayrollType, SqlDbType.NVarChar, 50),
            SqlHelper.P("@ResidentialAddress", user.ResidentialAddress, SqlDbType.NVarChar, 250),
            SqlHelper.P("@Sin", user.Sin, SqlDbType.NVarChar, 20),
            SqlHelper.P("@EmergencyContactName", user.EmergencyContactName, SqlDbType.NVarChar, 120),
            SqlHelper.P("@HiringDesignationId", user.HiringDesignationId, SqlDbType.NVarChar, 20),
            SqlHelper.P("@PayrollDesignationId", user.PayrollDesignationId, SqlDbType.NVarChar, 20),
            SqlHelper.P("@CashRate", user.CashRate, SqlDbType.Decimal),
            SqlHelper.P("@StatHoursRate", user.StatHoursRate, SqlDbType.Decimal),
            SqlHelper.P("@IsSiteEmployee", user.IsSiteEmployee, SqlDbType.Bit),
            SqlHelper.P("@IsCashOnly", user.IsCashOnly, SqlDbType.Bit),
            SqlHelper.P("@OtHoursLimit", user.OtHoursLimit, SqlDbType.Decimal),
            SqlHelper.P("@HouseType", string.IsNullOrWhiteSpace(user.HouseType) ? null : user.HouseType, SqlDbType.NVarChar, 10),
            success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty, userId);
    }

    private static AppUser Map(DataRow row, bool includeHash) => new()
    {
        UserId = row.Field<int>("UserId"),
        Username = row.Field<string>("Username")!,
        PasswordHash = includeHash ? row.Field<string>("PasswordHash") ?? string.Empty : string.Empty,
        FullName = row.Field<string>("FullName")!,
        Email = DataConvert.Get<string?>(row["Email"]),
        Mobile = row.Table.Columns.Contains("Mobile") ? DataConvert.Get<string?>(row["Mobile"]) : null,
        RoleId = row.Field<int>("RoleId"),
        RoleCode = row.Field<string>("RoleCode")!,
        RoleName = row.Field<string>("RoleName")!,
        StoreId = DataConvert.Get<int?>(row["StoreId"]),
        StoreName = DataConvert.Get<string?>(row["StoreName"]),
        IsActive = row.Field<bool>("IsActive"),
        LastLoginAt = DataConvert.Get<DateTime?>(row["LastLoginAt"]),
        CreatedAt = row.Table.Columns.Contains("CreatedAt") ? DataConvert.Get<DateTime?>(row["CreatedAt"]) : null,
        EmployeeCode = Col(row, "EmployeeCode"),
        SiteAddress = Col(row, "SiteAddress"),
        CountryId = ColInt(row, "CountryId"),
        StateId = ColInt(row, "StateId"),
        CityId = ColInt(row, "CityId"),
        DepartmentId = ColInt(row, "DepartmentId"),
        PostalCode = Col(row, "PostalCode"),
        ImmigrationStatus = Col(row, "ImmigrationStatus"),
        EmergencyContactNo = Col(row, "EmergencyContactNo"),
        StandardRatePerHour = ColDec(row, "StandardRatePerHour"),
        Tax = ColDec(row, "Tax"),
        PayrollCompanyId = Col(row, "PayrollCompanyId"),
        TerminatedDate = ColDate(row, "TerminatedDate"),
        VacationPayPercent = ColDec(row, "VacationPayPercent"),
        HireDate = ColDate(row, "HireDate"),
        ImmigrationExpiryDate = ColDate(row, "ImmigrationExpiryDate"),
        PayrollStatus = Col(row, "PayrollStatus") ?? "Active",
        PayrollRate = ColDec(row, "PayrollRate"),
        OtHoursRate = ColDec(row, "OtHoursRate"),
        PayrollType = Col(row, "PayrollType"),
        ResidentialAddress = Col(row, "ResidentialAddress"),
        Sin = Col(row, "Sin"),
        EmergencyContactName = Col(row, "EmergencyContactName"),
        HiringDesignationId = Col(row, "HiringDesignationId"),
        PayrollDesignationId = Col(row, "PayrollDesignationId"),
        CashRate = ColDec(row, "CashRate"),
        StatHoursRate = ColDec(row, "StatHoursRate"),
        IsSiteEmployee = row.Table.Columns.Contains("IsSiteEmployee") && row["IsSiteEmployee"] is not DBNull
            ? Convert.ToBoolean(row["IsSiteEmployee"])
            : true,
        IsCashOnly = row.Table.Columns.Contains("IsCashOnly") && row["IsCashOnly"] is not DBNull && Convert.ToBoolean(row["IsCashOnly"]),
        OtHoursLimit = ColDec(row, "OtHoursLimit"),
        HouseType = Col(row, "HouseType")
    };

    private static string? Col(DataRow row, string name)
        => row.Table.Columns.Contains(name) ? DataConvert.Get<string?>(row[name]) : null;

    private static int? ColInt(DataRow row, string name)
        => row.Table.Columns.Contains(name) ? DataConvert.Get<int?>(row[name]) : null;

    private static decimal ColDec(DataRow row, string name)
        => row.Table.Columns.Contains(name) && row[name] is not DBNull ? Convert.ToDecimal(row[name]) : 0;

    private static DateTime? ColDate(DataRow row, string name)
        => row.Table.Columns.Contains(name) ? DataConvert.Get<DateTime?>(row[name]) : null;
}
