using System.Data;
using System.Text.Json;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class AttendanceRepository
{
    private readonly SqlHelper _sql;

    public AttendanceRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<IReadOnlyList<AttendanceEmployee>> GetEmployeesAsync(int storeId, string houseType)
    {
        var table = await _sql.QueryAsync("dbo.usp_Attendance_Employees",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@HouseType", houseType, SqlDbType.NVarChar, 10));

        return table.AsEnumerable().Select(row => new AttendanceEmployee
        {
            UserId = row.Field<int>("UserId"),
            FullName = row.Field<string>("FullName") ?? string.Empty,
            EmployeeCode = row.Field<string?>("EmployeeCode")
        }).ToList();
    }

    public async Task<IReadOnlyList<AttendanceEntry>> GetEntriesAsync(int storeId, string houseType, int year, int month)
    {
        var table = await _sql.QueryAsync("dbo.usp_Attendance_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@HouseType", houseType, SqlDbType.NVarChar, 10),
            SqlHelper.P("@Year", year, SqlDbType.Int),
            SqlHelper.P("@Month", month, SqlDbType.Int));

        return table.AsEnumerable().Select(row => new AttendanceEntry
        {
            UserId = row.Field<int>("UserId"),
            WorkDate = row.Field<DateTime>("WorkDate"),
            PayrollHours = row.IsNull("PayrollHours") ? null : row.Field<decimal>("PayrollHours"),
            MealHours = row.IsNull("MealHours") ? null : row.Field<decimal>("MealHours")
        }).ToList();
    }

    public async Task<(bool Success, string Message)> SaveAsync(AttendanceSaveInput input, int userId)
    {
        var payload = input.Cells
            .Where(cell => cell.PayrollHours.HasValue || cell.MealHours.HasValue)
            .Select(cell => new
            {
                userId = cell.UserId,
                workDate = cell.WorkDate.ToString("yyyy-MM-dd"),
                payrollHours = cell.PayrollHours,
                mealHours = cell.MealHours
            });

        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_Attendance_Save",
        [
            SqlHelper.P("@StoreId", input.StoreId, SqlDbType.Int),
            SqlHelper.P("@HouseType", input.HouseType, SqlDbType.NVarChar, 10),
            SqlHelper.P("@Year", input.Year, SqlDbType.Int),
            SqlHelper.P("@Month", input.Month, SqlDbType.Int),
            SqlHelper.P("@Entries", JsonSerializer.Serialize(payload), SqlDbType.NVarChar, -1),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty);
    }
}
