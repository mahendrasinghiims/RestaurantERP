namespace RestaurantERP.Models;

public class DashboardStats
{
    public int TodayReports { get; set; }
    public int DraftCount { get; set; }
    public int SubmittedCount { get; set; }
    public int VerifiedCount { get; set; }
    public int AuditedCount { get; set; }
    public int ConsolidatedCount { get; set; }
    public decimal TodaySales { get; set; }
    public decimal TodayCollections { get; set; }
    public decimal WeekSales { get; set; }
    public List<DailyReport> RecentReports { get; set; } = new();
}
