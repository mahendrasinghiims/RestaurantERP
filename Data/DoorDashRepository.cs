using System.Data;
using System.Text.Json;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class DoorDashRepository
{
    private readonly SqlHelper _sql;

    public DoorDashRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<DoorDashEntry?> GetDayAsync(int storeId, DateTime saleDate)
    {
        var table = await _sql.QueryAsync("dbo.usp_DoorDashPayout_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", saleDate.Date, SqlDbType.Date));

        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public async Task<IReadOnlyList<DoorDashEntry>> ListRecentAsync(int storeId, DateTime from, DateTime to)
    {
        var table = await _sql.QueryAsync("dbo.usp_DoorDashPayout_ListRecent",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@FromDate", from.Date, SqlDbType.Date),
            SqlHelper.P("@ToDate", to.Date, SqlDbType.Date));
        return table.AsEnumerable().Select(Map).ToList();
    }

    private static DoorDashEntry Map(DataRow row) => new()
    {
            SaleDate = row.Field<DateTime>("SaleDate"),
            Sales = Money(row, "Sales"),
            PayoutSales = Money(row, "PayoutSales"),
            Subtotal = Money(row, "Subtotal"),
            Tax = Money(row, "Tax"),
            CustomerFees = Money(row, "CustomerFees"),
            TaxOnCustomerFees = Money(row, "TaxOnCustomerFees"),
            Commission = Money(row, "Commission"),
            TaxOnCommission = Money(row, "TaxOnCommission"),
            MerchantFees = Money(row, "MerchantFees"),
            TaxOnMerchantFees = Money(row, "TaxOnMerchantFees"),
            MarketingFees = Money(row, "MarketingFees"),
            CustomerDiscount = Money(row, "CustomerDiscount"),
            MarketingCredit = Money(row, "MarketingCredit"),
            ErrorCharges = Money(row, "ErrorCharges"),
            Adjustments = Money(row, "Adjustments"),
            TotalGstReceived = Money(row, "TotalGstReceived"),
            AdFees = Money(row, "AdFees"),
            MonthlyCommission = Money(row, "MonthlyCommission"),
            MonthlyMarketingFees = Money(row, "MonthlyMarketingFees"),
            GstPaidToDoorDash = Money(row, "GstPaidToDoorDash"),
            PstPaidToDoorDash = Money(row, "PstPaidToDoorDash"),
            PosSales = Money(row, "PosSales"),
            TipDiscount = Money(row, "TipDiscount")
        };

    public async Task<(bool Success, string Message)> SaveDayAsync(int storeId, DoorDashEntry day, int userId)
    {
        var payload = new[]
        {
            new
            {
                sales = day.Sales,
                payoutSales = day.PayoutSales,
                subtotal = day.Subtotal,
                tax = day.Tax,
                customerFees = day.CustomerFees,
                taxOnCustomerFees = day.TaxOnCustomerFees,
                commission = day.Commission,
                taxOnCommission = day.TaxOnCommission,
                merchantFees = day.MerchantFees,
                taxOnMerchantFees = day.TaxOnMerchantFees,
                marketingFees = day.MarketingFees,
                customerDiscount = day.CustomerDiscount,
                marketingCredit = day.MarketingCredit,
                errorCharges = day.ErrorCharges,
                adjustments = day.Adjustments,
                totalGstReceived = day.TotalGstReceived,
                adFees = day.AdFees,
                monthlyCommission = day.MonthlyCommission,
                monthlyMarketingFees = day.MonthlyMarketingFees,
                gstPaidToDoorDash = day.GstPaidToDoorDash,
                pstPaidToDoorDash = day.PstPaidToDoorDash,
                posSales = day.PosSales,
                tipDiscount = day.TipDiscount
            }
        };

        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_DoorDashPayout_SaveDay",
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
