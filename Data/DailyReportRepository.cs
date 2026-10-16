using System.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;

namespace RestaurantERP.Data;

public class DailyReportRepository
{
    private readonly SqlHelper _sql;

    public DailyReportRepository(SqlHelper sql)
    {
        _sql = sql;
    }

    public async Task<DailyReport?> GetByIdAsync(int reportId)
    {
        var table = await _sql.QueryAsync("dbo.usp_DailyReport_GetById",
            SqlHelper.P("@ReportId", reportId, SqlDbType.Int));
        return table.Rows.Count == 0 ? null : Map(table.Rows[0]);
    }

    public async Task<IReadOnlyList<DailyReport>> ListAsync(int? storeId, DateTime? fromDate, DateTime? toDate, string? status, string roleCode, int? userStoreId)
    {
        var table = await _sql.QueryAsync("dbo.usp_DailyReport_List",
            SqlHelper.P("@StoreId", storeId, SqlDbType.Int),
            SqlHelper.P("@FromDate", fromDate?.Date, SqlDbType.Date),
            SqlHelper.P("@ToDate", toDate?.Date, SqlDbType.Date),
            SqlHelper.P("@Status", string.IsNullOrWhiteSpace(status) ? null : status, SqlDbType.NVarChar, 20),
            SqlHelper.P("@RoleCode", roleCode, SqlDbType.NVarChar, 20),
            SqlHelper.P("@UserStoreId", userStoreId, SqlDbType.Int));
        return table.AsEnumerable().Select(Map).ToList();
    }

    public async Task<(bool Success, string Message, int ReportId)> SaveAsync(DailyReport report, int userId, string roleCode, int? userStoreId)
    {
        var newId = SqlHelper.Output("@NewReportId", SqlDbType.Int);
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);

        await _sql.ExecuteWithOutputsAsync("dbo.usp_DailyReport_Save",
        [
            SqlHelper.P("@ReportId", report.ReportId, SqlDbType.Int),
            SqlHelper.P("@StoreId", report.StoreId, SqlDbType.Int),
            SqlHelper.P("@ReportDate", report.ReportDate.Date, SqlDbType.Date),
            SqlHelper.P("@OpeningCash", report.OpeningCash, SqlDbType.Decimal),
            SqlHelper.P("@GuestCount", report.GuestCount, SqlDbType.Int),
            SqlHelper.P("@DineInSales", report.DineInSales, SqlDbType.Decimal),
            SqlHelper.P("@TakeawaySales", report.TakeawaySales, SqlDbType.Decimal),
            SqlHelper.P("@DeliverySales", report.DeliverySales, SqlDbType.Decimal),
            SqlHelper.P("@OtherSales", report.OtherSales, SqlDbType.Decimal),
            SqlHelper.P("@CashCollected", report.CashCollected, SqlDbType.Decimal),
            SqlHelper.P("@CardCollected", report.CardCollected, SqlDbType.Decimal),
            SqlHelper.P("@UpiCollected", report.UpiCollected, SqlDbType.Decimal),
            SqlHelper.P("@OtherCollected", report.OtherCollected, SqlDbType.Decimal),
            SqlHelper.P("@DiscountAmount", report.DiscountAmount, SqlDbType.Decimal),
            SqlHelper.P("@ComplimentaryAmount", report.ComplimentaryAmount, SqlDbType.Decimal),
            SqlHelper.P("@PettyExpenses", report.PettyExpenses, SqlDbType.Decimal),
            SqlHelper.P("@ClosingCash", report.ClosingCash, SqlDbType.Decimal),
            SqlHelper.P("@Remarks", report.Remarks, SqlDbType.NVarChar, 500),
            SqlHelper.P("@DeoRemarks", report.DeoRemarks, SqlDbType.NVarChar, 500),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            SqlHelper.P("@RoleCode", roleCode, SqlDbType.NVarChar, 20),
            SqlHelper.P("@UserStoreId", userStoreId, SqlDbType.Int),
            newId, success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty, Convert.ToInt32(newId.Value));
    }

    public async Task<(bool Success, string Message)> ChangeStatusAsync(int reportId, string actionName, string? remarks, int userId, string roleCode)
    {
        var success = SqlHelper.Output("@Success", SqlDbType.Bit);
        var message = SqlHelper.Output("@Message", SqlDbType.NVarChar, 250);

        await _sql.ExecuteWithOutputsAsync("dbo.usp_DailyReport_ChangeStatus",
        [
            SqlHelper.P("@ReportId", reportId, SqlDbType.Int),
            SqlHelper.P("@ActionName", actionName, SqlDbType.NVarChar, 20),
            SqlHelper.P("@Remarks", remarks, SqlDbType.NVarChar, 500),
            SqlHelper.P("@UserId", userId, SqlDbType.Int),
            SqlHelper.P("@RoleCode", roleCode, SqlDbType.NVarChar, 20),
            success, message
        ]);

        return (Convert.ToBoolean(success.Value), Convert.ToString(message.Value) ?? string.Empty);
    }

    public async Task<DashboardStats> GetDashboardAsync(string roleCode, int? userStoreId, DateTime today)
    {
        var (statsTable, recentTable) = await _sql.QueryTwoAsync("dbo.usp_Dashboard_GetStats",
            SqlHelper.P("@RoleCode", roleCode, SqlDbType.NVarChar, 20),
            SqlHelper.P("@UserStoreId", userStoreId, SqlDbType.Int),
            SqlHelper.P("@Today", today.Date, SqlDbType.Date));

        var stats = new DashboardStats();
        if (statsTable.Rows.Count > 0)
        {
            var row = statsTable.Rows[0];
            stats.TodayReports = Convert.ToInt32(row["TodayReports"]);
            stats.DraftCount = Convert.ToInt32(row["DraftCount"]);
            stats.SubmittedCount = Convert.ToInt32(row["SubmittedCount"]);
            stats.VerifiedCount = Convert.ToInt32(row["VerifiedCount"]);
            stats.AuditedCount = Convert.ToInt32(row["AuditedCount"]);
            stats.ConsolidatedCount = Convert.ToInt32(row["ConsolidatedCount"]);
            stats.TodaySales = Convert.ToDecimal(row["TodaySales"]);
            stats.TodayCollections = Convert.ToDecimal(row["TodayCollections"]);
            stats.WeekSales = Convert.ToDecimal(row["WeekSales"]);
        }

        stats.RecentReports = recentTable.AsEnumerable().Select(Map).ToList();
        return stats;
    }

    private static DailyReport Map(DataRow row) => new()
    {
        ReportId = row.Field<int>("ReportId"),
        StoreId = row.Field<int>("StoreId"),
        StoreCode = DataConvert.Get<string?>(row["StoreCode"]),
        StoreName = DataConvert.Get<string?>(row["StoreName"]),
        ReportDate = row.Field<DateTime>("ReportDate"),
        Status = row.Field<string>("Status")!,
        OpeningCash = row.Field<decimal>("OpeningCash"),
        GuestCount = row.Field<int>("GuestCount"),
        DineInSales = row.Field<decimal>("DineInSales"),
        TakeawaySales = row.Field<decimal>("TakeawaySales"),
        DeliverySales = row.Field<decimal>("DeliverySales"),
        OtherSales = row.Field<decimal>("OtherSales"),
        CashCollected = row.Field<decimal>("CashCollected"),
        CardCollected = row.Field<decimal>("CardCollected"),
        UpiCollected = row.Field<decimal>("UpiCollected"),
        OtherCollected = row.Field<decimal>("OtherCollected"),
        DiscountAmount = row.Field<decimal>("DiscountAmount"),
        ComplimentaryAmount = row.Field<decimal>("ComplimentaryAmount"),
        PettyExpenses = row.Field<decimal>("PettyExpenses"),
        ClosingCash = row.Field<decimal>("ClosingCash"),
        Remarks = DataConvert.Get<string?>(row["Remarks"]),
        DeoRemarks = DataConvert.Get<string?>(row["DeoRemarks"]),
        AuditorRemarks = DataConvert.Get<string?>(row["AuditorRemarks"]),
        EnteredBy = row.Field<int>("EnteredBy"),
        EnteredByName = DataConvert.Get<string?>(row["EnteredByName"]),
        EnteredAt = row.Field<DateTime>("EnteredAt"),
        VerifiedBy = DataConvert.Get<int?>(row["VerifiedBy"]),
        VerifiedByName = DataConvert.Get<string?>(row["VerifiedByName"]),
        VerifiedAt = DataConvert.Get<DateTime?>(row["VerifiedAt"]),
        AuditedBy = DataConvert.Get<int?>(row["AuditedBy"]),
        AuditedByName = DataConvert.Get<string?>(row["AuditedByName"]),
        AuditedAt = DataConvert.Get<DateTime?>(row["AuditedAt"]),
        ConsolidatedBy = DataConvert.Get<int?>(row["ConsolidatedBy"]),
        ConsolidatedByName = DataConvert.Get<string?>(row["ConsolidatedByName"]),
        ConsolidatedAt = DataConvert.Get<DateTime?>(row["ConsolidatedAt"]),
        IsLocked = row.Field<bool>("IsLocked"),
        UpdatedBy = DataConvert.Get<int?>(row["UpdatedBy"]),
        UpdatedAt = DataConvert.Get<DateTime?>(row["UpdatedAt"]),
        TotalSales = row.Field<decimal>("TotalSales"),
        TotalCollected = row.Field<decimal>("TotalCollected"),
        ExpectedClosingCash = row.Field<decimal>("ExpectedClosingCash")
    };
}
