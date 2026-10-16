using System.Data;
using System.Text.Json;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class DailySalesRepository
{
    private readonly SqlHelper _sql;

    public DailySalesRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<IReadOnlyList<DailySaleEntry>> GetMonthAsync(int storeId, int year, int month)
    {
        var table = await _sql.QueryAsync("dbo.usp_DailySales_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@Year", year, SqlDbType.Int),
            SqlHelper.P("@Month", month, SqlDbType.Int));

        return table.AsEnumerable().Select(row => new DailySaleEntry
        {
            SaleDate = row.Field<DateTime>("SaleDate"),
            Foc = Read(row, "Foc"),
            Dra = Read(row, "Dra"),
            Be = Read(row, "Be"),
            Wii = Read(row, "Wii"),
            Liqu = Read(row, "Liqu"),
            Reta = Read(row, "Reta"),
            NonFee = Read(row, "NonFee"),
            AprvProm = Read(row, "AprvProm"),
            Delive = Read(row, "Delive"),
            Unassign = Read(row, "Unassign"),
            G = Read(row, "G"),
            L = Read(row, "L"),
            P = Read(row, "P")
        }).ToList();
    }

    public async Task<bool> HasEntryAsync(int storeId, DateTime date)
    {
        var rows = await GetMonthAsync(storeId, date.Year, date.Month);
        return rows.Any(row => row.SaleDate.Date == date.Date && row.HasAmount);
    }

    public async Task<DailySaleEntry?> GetDayAsync(int storeId, DateTime date)
    {
        var rows = await GetMonthAsync(storeId, date.Year, date.Month);
        return rows.FirstOrDefault(row => row.SaleDate.Date == date.Date);
    }

    public async Task<(bool Success, string Message)> SaveDayAsync(int storeId, DailySaleEntry day, int userId)
    {
        var payload = new[]
        {
            new
            {
                foc = day.Foc,
                dra = day.Dra,
                be = day.Be,
                wii = day.Wii,
                liqu = day.Liqu,
                reta = day.Reta,
                nonFee = day.NonFee,
                aprvProm = day.AprvProm,
                delive = day.Delive,
                unassign = day.Unassign,
                g = day.G,
                l = day.L,
                p = day.P
            }
        };

        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_DailySales_SaveDay",
        [
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", day.SaleDate.Date, SqlDbType.Date),
            SqlHelper.P("@Entry", JsonSerializer.Serialize(payload), SqlDbType.NVarChar, -1),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty);
    }

    private static decimal? Read(DataRow row, string column)
        => row.IsNull(column) ? null : row.Field<decimal>(column);
}
