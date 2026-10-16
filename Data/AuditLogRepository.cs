using System.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class AuditLogRepository
{
    private readonly SqlHelper _sql;

    public AuditLogRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public Task InsertAsync(int? userId, string username, string? roleCode, string action, string? entity, int? entityId, int? storeId, string? details, string? ip)
        => _sql.ExecuteAsync("dbo.usp_AuditLog_Insert",
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            SqlHelper.P("@Username", username, SqlDbType.NVarChar, 50),
            SqlHelper.P("@RoleCode", roleCode, SqlDbType.NVarChar, 20),
            SqlHelper.P("@ActionName", action, SqlDbType.NVarChar, 50),
            SqlHelper.P("@EntityName", entity, SqlDbType.NVarChar, 50),
            SqlHelper.P("@EntityId", entityId, SqlDbType.Int),
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@Details", details, SqlDbType.NVarChar, -1),
            SqlHelper.P("@IpAddress", ip, SqlDbType.NVarChar, 50));

    public async Task<IReadOnlyList<AuditLog>> ListAsync(DateTime? fromDate, DateTime? toDate, string? username, string? action)
    {
        var table = await _sql.QueryAsync("dbo.usp_AuditLog_List",
            SqlHelper.P("@FromDate", fromDate, SqlDbType.DateTime2),
            SqlHelper.P("@ToDate", toDate, SqlDbType.DateTime2),
            SqlHelper.P("@Username", string.IsNullOrWhiteSpace(username) ? null : username, SqlDbType.NVarChar, 50),
            SqlHelper.P("@ActionName", string.IsNullOrWhiteSpace(action) ? null : action, SqlDbType.NVarChar, 50));

        return table.AsEnumerable().Select(row => new AuditLog
        {
            LogId = row.Field<long>("LogId"),
            UserId = DataConvert.Get<int?>(row["UserId"]),
            Username = row.Field<string>("Username")!,
            RoleCode = DataConvert.Get<string?>(row["RoleCode"]),
            ActionName = row.Field<string>("ActionName")!,
            EntityName = DataConvert.Get<string?>(row["EntityName"]),
            EntityId = DataConvert.Get<int?>(row["EntityId"]),
            StoreId = DataConvert.Get<int?>(row["StoreId"]),
            Details = DataConvert.Get<string?>(row["Details"]),
            IpAddress = DataConvert.Get<string?>(row["IpAddress"]),
            CreatedAt = row.Field<DateTime>("CreatedAt")
        }).ToList();
    }
}
