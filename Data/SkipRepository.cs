using System.Data;
using System.Text.Json;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class SkipRepository
{
    private readonly SqlHelper _sql;

    public SkipRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<SkipEntry?> GetDayAsync(int storeId, DateTime saleDate)
    {
        var table = await _sql.QueryAsync("dbo.usp_Skip_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", saleDate.Date, SqlDbType.Date));

        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public async Task<IReadOnlyList<SkipEntry>> ListRecentAsync(int storeId, DateTime from, DateTime to)
    {
        var table = await _sql.QueryAsync("dbo.usp_Skip_ListRecent",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@FromDate", from.Date, SqlDbType.Date),
            SqlHelper.P("@ToDate", to.Date, SqlDbType.Date));
        return table.AsEnumerable().Select(Map).ToList();
    }

    private static SkipEntry Map(DataRow row) => new()
    {
            SaleDate = row.Field<DateTime>("SaleDate"),
            GrossEarnings = Money(row, "GrossEarnings"),
            FoodBeverageTotal = Money(row, "FoodBeverageTotal"),
            GrossRevenueSubtotal = Money(row, "GrossRevenueSubtotal"),
            BagFees = Money(row, "BagFees"),
            Adjustments = Money(row, "Adjustments"),
            NetworkAccess = Money(row, "NetworkAccess"),
            FoodBeverageSalesTax = Money(row, "FoodBeverageSalesTax"),
            BagFeesSalesTax = Money(row, "BagFeesSalesTax"),
            PstHeld = Money(row, "PstHeld"),
            TaxPaidByStore = Money(row, "TaxPaidByStore"),
            Gst = Money(row, "Gst"),
            TotalSettlement = Money(row, "TotalSettlement"),
            TotalGstReceived = Money(row, "TotalGstReceived"),
            TotalPstReceived = Money(row, "TotalPstReceived"),
            PosSales = Money(row, "PosSales"),
            TipDiscount = Money(row, "TipDiscount")
        };

    public async Task<(bool Success, string Message)> SaveDayAsync(int storeId, SkipEntry day, int userId)
    {
        var payload = new[]
        {
            new
            {
                grossEarnings = day.GrossEarnings,
                foodBeverageTotal = day.FoodBeverageTotal,
                grossRevenueSubtotal = day.GrossRevenueSubtotal,
                bagFees = day.BagFees,
                adjustments = day.Adjustments,
                networkAccess = day.NetworkAccess,
                foodBeverageSalesTax = day.FoodBeverageSalesTax,
                bagFeesSalesTax = day.BagFeesSalesTax,
                pstHeld = day.PstHeld,
                taxPaidByStore = day.TaxPaidByStore,
                gst = day.Gst,
                totalSettlement = day.TotalSettlement,
                totalGstReceived = day.TotalGstReceived,
                totalPstReceived = day.TotalPstReceived,
                posSales = day.PosSales,
                tipDiscount = day.TipDiscount
            }
        };

        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_Skip_SaveDay",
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
