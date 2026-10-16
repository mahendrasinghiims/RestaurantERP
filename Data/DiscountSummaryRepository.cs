using System.Data;
using System.Text.Json;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class DiscountSummaryRepository
{
    private readonly SqlHelper _sql;

    public DiscountSummaryRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<DiscountSummaryEntry?> GetDayAsync(int storeId, DateTime saleDate)
    {
        var table = await _sql.QueryAsync("dbo.usp_DiscountSummary_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", saleDate.Date, SqlDbType.Date));

        if (table.Rows.Count == 0)
        {
            return null;
        }

        var row = table.Rows[0];
        return new DiscountSummaryEntry
        {
            SaleDate = row.Field<DateTime>("SaleDate"),
            Staff25 = Money(row, "Staff25"),
            Staff50 = Money(row, "Staff50"),
            Staff100 = Money(row, "Staff100"),
            Vip10 = Money(row, "Vip10"),
            ServicePei = Money(row, "ServicePei"),
            ManagerMeal = Money(row, "ManagerMeal"),
            HouseCoupon = Money(row, "HouseCoupon"),
            RegionalCoupon = Money(row, "RegionalCoupon"),
            FohWasteFood = Money(row, "FohWasteFood"),
            OpenDiscount = Money(row, "OpenDiscount"),
            RpiPizzaOnMe = Money(row, "RpiPizzaOnMe"),
            Comp100 = Money(row, "Comp100"),
            Liquor = Money(row, "Liquor"),
            WasteLiquor100 = Money(row, "WasteLiquor100"),
            HohWasteFood = Money(row, "HohWasteFood"),
            Remarks = row.Field<string?>("Remarks")
        };
    }

    public async Task<(bool Success, string Message)> SaveDayAsync(int storeId, DiscountSummaryEntry day, int userId)
    {
        var payload = new[]
        {
            new
            {
                staff25 = day.Staff25,
                staff50 = day.Staff50,
                staff100 = day.Staff100,
                vip10 = day.Vip10,
                servicePei = day.ServicePei,
                managerMeal = day.ManagerMeal,
                houseCoupon = day.HouseCoupon,
                regionalCoupon = day.RegionalCoupon,
                fohWasteFood = day.FohWasteFood,
                openDiscount = day.OpenDiscount,
                rpiPizzaOnMe = day.RpiPizzaOnMe,
                comp100 = day.Comp100,
                liquor = day.Liquor,
                wasteLiquor100 = day.WasteLiquor100,
                hohWasteFood = day.HohWasteFood,
                remarks = day.Remarks
            }
        };

        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_DiscountSummary_SaveDay",
        [
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", day.SaleDate.Date, SqlDbType.Date),
            SqlHelper.P("@Entry", JsonSerializer.Serialize(payload), SqlDbType.NVarChar, -1),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty);
    }

    private static decimal? Money(System.Data.DataRow row, string column)
        => row.IsNull(column) ? null : row.Field<decimal>(column);
}
