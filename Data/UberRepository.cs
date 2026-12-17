using System.Data;
using System.Text.Json;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class UberRepository
{
    private readonly SqlHelper _sql;

    public UberRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<UberEntry?> GetDayAsync(int storeId, DateTime saleDate)
    {
        var table = await _sql.QueryAsync("dbo.usp_Uber_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", saleDate.Date, SqlDbType.Date));

        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public async Task<IReadOnlyList<UberEntry>> ListRecentAsync(int storeId, DateTime from, DateTime to)
    {
        var table = await _sql.QueryAsync("dbo.usp_Uber_ListRecent",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@FromDate", from.Date, SqlDbType.Date),
            SqlHelper.P("@ToDate", to.Date, SqlDbType.Date));
        return table.AsEnumerable().Select(Map).ToList();
    }

    private static UberEntry Map(DataRow row) => new()
    {
            SaleDate = row.Field<DateTime>("SaleDate"),
            GrossSales = Money(row, "GrossSales"),
            Sales = Money(row, "Sales"),
            TaxOnSales = Money(row, "TaxOnSales"),
            Marketing = Money(row, "Marketing"),
            UberFee = Money(row, "UberFee"),
            DeliveryByUber = Money(row, "DeliveryByUber"),
            TaxOnDelivery = Money(row, "TaxOnDelivery"),
            PickUp = Money(row, "PickUp"),
            TaxOnPickUp = Money(row, "TaxOnPickUp"),
            Amendments = Money(row, "Amendments"),
            PayoutGrossSales = Money(row, "PayoutGrossSales"),
            PayoutSales = Money(row, "PayoutSales"),
            PayoutTaxOnSales = Money(row, "PayoutTaxOnSales"),
            PayoutMarketing = Money(row, "PayoutMarketing"),
            PayoutUberFees = Money(row, "PayoutUberFees"),
            PayoutDelivery = Money(row, "PayoutDelivery"),
            PayoutTaxOnDelivery = Money(row, "PayoutTaxOnDelivery"),
            PayoutPickUp = Money(row, "PayoutPickUp"),
            PayoutTaxOnPickUp = Money(row, "PayoutTaxOnPickUp"),
            PayoutAmendments = Money(row, "PayoutAmendments"),
            TotalGstReceived = Money(row, "TotalGstReceived"),
            InvoiceNetAmount = Money(row, "InvoiceNetAmount"),
            InvoiceGst = Money(row, "InvoiceGst"),
            InvoicePst = Money(row, "InvoicePst"),
            PosSales = Money(row, "PosSales"),
            TipDiscount = Money(row, "TipDiscount")
        };

    public async Task<(bool Success, string Message)> SaveDayAsync(int storeId, UberEntry day, int userId)
    {
        var payload = new[]
        {
            new
            {
                grossSales = day.GrossSales,
                sales = day.Sales,
                taxOnSales = day.TaxOnSales,
                marketing = day.Marketing,
                uberFee = day.UberFee,
                deliveryByUber = day.DeliveryByUber,
                taxOnDelivery = day.TaxOnDelivery,
                pickUp = day.PickUp,
                taxOnPickUp = day.TaxOnPickUp,
                amendments = day.Amendments,
                payoutGrossSales = day.PayoutGrossSales,
                payoutSales = day.PayoutSales,
                payoutTaxOnSales = day.PayoutTaxOnSales,
                payoutMarketing = day.PayoutMarketing,
                payoutUberFees = day.PayoutUberFees,
                payoutDelivery = day.PayoutDelivery,
                payoutTaxOnDelivery = day.PayoutTaxOnDelivery,
                payoutPickUp = day.PayoutPickUp,
                payoutTaxOnPickUp = day.PayoutTaxOnPickUp,
                payoutAmendments = day.PayoutAmendments,
                totalGstReceived = day.TotalGstReceived,
                invoiceNetAmount = day.InvoiceNetAmount,
                invoiceGst = day.InvoiceGst,
                invoicePst = day.InvoicePst,
                posSales = day.PosSales,
                tipDiscount = day.TipDiscount
            }
        };

        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_Uber_SaveDay",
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
