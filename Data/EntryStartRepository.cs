using System.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class EntryStartRepository
{
    private readonly SqlHelper _sql;

    public EntryStartRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public Task StartAsync(int storeId, DateTime entryDate, int userId)
        => _sql.ExecuteAsync("dbo.usp_EntryStart_Save",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date),
            SqlHelper.P("@UserId", userId, SqlDbType.Int));

    public async Task<bool> IsStartedAsync(int storeId, DateTime entryDate)
    {
        var table = await _sql.QueryAsync("dbo.usp_EntryStart_Exists",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date));
        return table.Rows.Count > 0 && table.Rows[0].Field<bool>("IsStarted");
    }

    public async Task<IReadOnlyList<DateTime>> ListAsync(int storeId)
    {
        var table = await _sql.QueryAsync("dbo.usp_EntryStart_List",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int));
        return table.AsEnumerable()
            .Select(row => row.Field<DateTime>("EntryDate").Date)
            .ToList();
    }

    public async Task<DateTime?> GetInitialDateAsync(int storeId)
    {
        var table = await _sql.QueryAsync("dbo.usp_EntrySequence_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int));
        return table.Rows.Count == 0
            ? null
            : table.Rows[0].Field<DateTime>("InitialEntryDate").Date;
    }

    public Task SetInitialDateAsync(int storeId, DateTime entryDate, int userId)
        => _sql.ExecuteAsync("dbo.usp_EntrySequence_Save",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@InitialEntryDate", entryDate.Date, SqlDbType.Date),
            SqlHelper.P("@UserId", userId, SqlDbType.Int));

    public async Task<IReadOnlyList<DateTime>> ListOpenAsync(int storeId, string roleCode)
    {
        var table = await _sql.QueryAsync("dbo.usp_EntryStart_ListOpen",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@RoleCode", roleCode, SqlDbType.NVarChar, 20));
        return table.AsEnumerable()
            .Select(row => row.Field<DateTime>("EntryDate").Date)
            .ToList();
    }

    public async Task<EntryConsolidation> GetConsolidationAsync(int storeId, DateTime entryDate)
    {
        var table = await _sql.QueryAsync("dbo.usp_EntryConsolidate_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date));
        if (table.Rows.Count == 0)
        {
            return new EntryConsolidation();
        }

        var row = table.Rows[0];
        return new EntryConsolidation
        {
            IsStarted = row.Field<bool>("IsStarted"),
            SsvrConsolidated = row.Field<bool>("SsvrConsolidated"),
            DeoConsolidated = row.Field<bool>("DeoConsolidated"),
            SsvrConsolidatedBy = Optional<int?>(row, "SsvrConsolidatedBy"),
            SsvrConsolidatedByName = Optional<string?>(row, "SsvrConsolidatedByName"),
            DeoConsolidatedBy = Optional<int?>(row, "DeoConsolidatedBy"),
            DeoConsolidatedByName = Optional<string?>(row, "DeoConsolidatedByName")
        };
    }

    public async Task<(bool Success, string Message)> ConsolidateAsync(int storeId, DateTime entryDate, string roleCode, int userId)
    {
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_EntryConsolidate_Save",
        [
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@EntryDate", entryDate.Date, SqlDbType.Date),
            SqlHelper.P("@RoleCode", roleCode, SqlDbType.NVarChar, 20),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            success,
            message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty);
    }

    private static T? Optional<T>(DataRow row, string column)
        => row.Table.Columns.Contains(column) ? DataConvert.Get<T>(row[column]) : default;
}
