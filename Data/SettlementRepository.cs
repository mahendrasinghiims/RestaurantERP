using System.Data;
using System.Text.Json;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class SettlementRepository
{
    private readonly SqlHelper _sql;

    public SettlementRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<SettlementEntry?> GetDayAsync(int storeId, DateTime saleDate)
    {
        var table = await _sql.QueryAsync("dbo.usp_Settlement_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", saleDate.Date, SqlDbType.Date));

        if (table.Rows.Count == 0)
        {
            return null;
        }

        var row = table.Rows[0];
        return new SettlementEntry
        {
            SaleDate = row.Field<DateTime>("SaleDate"),
            PosVisa = Money(row, "PosVisa"),
            PosMastercard = Money(row, "PosMastercard"),
            PosAmex = Money(row, "PosAmex"),
            PosDiscover = Money(row, "PosDiscover"),
            PosGcSold = Money(row, "PosGcSold"),
            PosDebit = Money(row, "PosDebit"),
            PosMml = Money(row, "PosMml"),
            PosGcDiscAdj = Money(row, "PosGcDiscAdj"),
            TdVisa = Money(row, "TdVisa"),
            TdMastercard = Money(row, "TdMastercard"),
            TdDiscover = Money(row, "TdDiscover"),
            TdGcCredit = Money(row, "TdGcCredit"),
            TdGcSold = Money(row, "TdGcSold"),
            TdDebit = Money(row, "TdDebit"),
            TdMml = Money(row, "TdMml"),
            Remarks = row.Field<string?>("Remarks")
        };
    }

    public async Task<(bool Success, string Message)> SaveDayAsync(int storeId, SettlementEntry day, int userId)
    {
        var payload = new[]
        {
            new
            {
                posVisa = day.PosVisa,
                posMastercard = day.PosMastercard,
                posAmex = day.PosAmex,
                posDiscover = day.PosDiscover,
                posGcSold = day.PosGcSold,
                posDebit = day.PosDebit,
                posMml = day.PosMml,
                posGcDiscAdj = day.PosGcDiscAdj,
                tdVisa = day.TdVisa,
                tdMastercard = day.TdMastercard,
                tdDiscover = day.TdDiscover,
                tdGcCredit = day.TdGcCredit,
                tdGcSold = day.TdGcSold,
                tdDebit = day.TdDebit,
                tdMml = day.TdMml,
                remarks = day.Remarks
            }
        };

        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_Settlement_SaveDay",
        [
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", day.SaleDate.Date, SqlDbType.Date),
            SqlHelper.P("@Entry", JsonSerializer.Serialize(payload), SqlDbType.NVarChar, -1),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty);
    }

    private static decimal? Money(DataRow row, string column)
        => row.IsNull(column) ? null : row.Field<decimal>(column);
}
