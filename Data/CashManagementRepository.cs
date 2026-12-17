using System.Data;
using System.Text.Json;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class CashManagementRepository
{
    private readonly SqlHelper _sql;

    public CashManagementRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<bool> HasDayAsync(int storeId, DateTime saleDate)
    {
        var table = await QueryDayAsync(storeId, saleDate);
        return table.Rows.Count > 0;
    }

    public async Task<CashManagementEntry> GetDayAsync(int storeId, DateTime saleDate)
    {
        var table = await QueryDayAsync(storeId, saleDate);

        if (table.Rows.Count == 0)
        {
            return new CashManagementEntry { SaleDate = saleDate.Date };
        }

        return Map(table.Rows[0]);
    }

    public async Task<IReadOnlyList<CashManagementEntry>> ListRecentAsync(int storeId, DateTime from, DateTime to)
    {
        var table = await _sql.QueryAsync("dbo.usp_CashManagement_ListRecent",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@FromDate", from.Date, SqlDbType.Date),
            SqlHelper.P("@ToDate", to.Date, SqlDbType.Date));
        return table.AsEnumerable().Select(Map).ToList();
    }

    private static CashManagementEntry Map(DataRow row) => new()
    {
            SaleDate = row.Field<DateTime>("SaleDate"),
            CashSales = Money(row, "CashSales"),
            TipsPool4 = Money(row, "TipsPool4"),
            TipsPool2Kitchen = Money(row, "TipsPool2Kitchen"),
            TipsPool25Host = Money(row, "TipsPool25Host"),
            SkipTipDiscount = Money(row, "SkipTipDiscount"),
            UberTipDiscount = Money(row, "UberTipDiscount"),
            StoreSupplies = Money(row, "StoreSupplies"),
            RefundBillIssues = Money(row, "RefundBillIssues"),
            SalaryToEmployee = Money(row, "SalaryToEmployee"),
            CashPaymentToMgt = Money(row, "CashPaymentToMgt"),
            TipsPaidToEmployee = Money(row, "TipsPaidToEmployee"),
            OtherCashExpenses = Money(row, "OtherCashExpenses"),
            CashAddedByMgt = Money(row, "CashAddedByMgt"),
            Uss = Money(row, "Uss"),
            PriorFinal = Money(row, "PriorFinal") ?? 0
        };

    public async Task<(bool Success, string Message)> SaveDayAsync(int storeId, CashManagementEntry day, int userId)
    {
        var payload = new[]
        {
            new
            {
                cashSales = day.CashSales,
                tipsPool4 = day.TipsPool4,
                tipsPool2Kitchen = day.TipsPool2Kitchen,
                tipsPool25Host = day.TipsPool25Host,
                skipTipDiscount = day.SkipTipDiscount,
                uberTipDiscount = day.UberTipDiscount,
                storeSupplies = day.StoreSupplies,
                refundBillIssues = day.RefundBillIssues,
                salaryToEmployee = day.SalaryToEmployee,
                cashPaymentToMgt = day.CashPaymentToMgt,
                tipsPaidToEmployee = day.TipsPaidToEmployee,
                otherCashExpenses = day.OtherCashExpenses,
                cashAddedByMgt = day.CashAddedByMgt,
                uss = day.Uss
            }
        };

        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);
        await _sql.ExecuteWithOutputsAsync("dbo.usp_CashManagement_SaveDay",
        [
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", day.SaleDate.Date, SqlDbType.Date),
            SqlHelper.P("@Entry", JsonSerializer.Serialize(payload), SqlDbType.NVarChar, -1),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty);
    }

    private Task<DataTable> QueryDayAsync(int storeId, DateTime saleDate)
        => _sql.QueryAsync("dbo.usp_CashManagement_Get",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@SaleDate", saleDate.Date, SqlDbType.Date));

    private static decimal? Money(DataRow row, string column)
        => row.IsNull(column) ? null : row.Field<decimal>(column);
}
