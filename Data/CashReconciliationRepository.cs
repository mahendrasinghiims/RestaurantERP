using System.Data;
using System.Text.Json;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class CashReconciliationRepository
{
    private readonly SqlHelper _sql;

    public CashReconciliationRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<IReadOnlyList<CashReconciliationEntry>> GetMonthAsync(int storeId, int year, int month)
    {
        var table = await _sql.QueryAsync("dbo.usp_CashReconciliation_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@Year", year, SqlDbType.Int),
            SqlHelper.P("@Month", month, SqlDbType.Int));

        return table.AsEnumerable().Select(row =>
        {
            var entry = new CashReconciliationEntry { SaleDate = row.Field<DateTime>("SaleDate") };
            foreach (var field in CashReconFields.All)
            {
                field.Set(entry, row.IsNull(field.Key) ? null : row.Field<decimal>(field.Key));
            }

            return entry;
        }).ToList();
    }

    public async Task<bool> HasEntryAsync(int storeId, DateTime date)
    {
        var rows = await GetMonthAsync(storeId, date.Year, date.Month);
        return rows.Any(row => row.SaleDate.Date == date.Date && row.HasAmount);
    }

    public async Task<CashReconciliationEntry?> GetDayAsync(int storeId, DateTime date)
    {
        var rows = await GetMonthAsync(storeId, date.Year, date.Month);
        return rows.FirstOrDefault(row => row.SaleDate.Date == date.Date);
    }

    public async Task<(bool Success, string Message)> SaveDayAsync(int storeId, CashReconciliationEntry day, int userId)
    {
        var row = new Dictionary<string, object?>();
        foreach (var field in CashReconFields.All)
        {
            row[JsonNamingPolicy.CamelCase.ConvertName(field.Key)] = field.Get(day);
        }

        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_CashReconciliation_SaveDay",
        [
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", day.SaleDate.Date, SqlDbType.Date),
            SqlHelper.P("@Entry", JsonSerializer.Serialize(new[] { row }), SqlDbType.NVarChar, -1),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty);
    }
}
