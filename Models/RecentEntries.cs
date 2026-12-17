namespace RestaurantERP.Models;

public class RecentEntryRow
{
    public DateTime SaleDate { get; set; }
    public bool Selected { get; set; }
    public IReadOnlyList<string> Values { get; set; } = [];
}

public class RecentEntryList
{
    public int StoreId { get; set; }
    public IReadOnlyList<string> Headers { get; set; } = [];
    public IReadOnlyList<RecentEntryRow> Rows { get; set; } = [];

    public static DateTime From(DateTime selected)
    {
        var start = DateTime.Today.AddDays(-29);
        return selected.Date < start ? selected.Date : start;
    }

    public static DateTime To(DateTime selected)
        => selected.Date > DateTime.Today ? selected.Date : DateTime.Today;

    public static string Money(decimal? amount)
        => amount.HasValue ? amount.Value.ToString("0.00") : string.Empty;

    public static string Money(decimal amount)
        => amount.ToString("0.00");

    public static string Percent(decimal amount)
        => amount.ToString("0.00") + "%";

    public static RecentEntryList Create(int storeId, DateTime selected, IReadOnlyList<string> headers, IEnumerable<(DateTime SaleDate, string[] Values)> rows)
        => new()
        {
            StoreId = storeId,
            Headers = headers,
            Rows = rows
                .OrderByDescending(row => row.SaleDate)
                .Select(row => new RecentEntryRow
                {
                    SaleDate = row.SaleDate.Date,
                    Selected = row.SaleDate.Date == selected.Date,
                    Values = row.Values
                })
                .ToList()
        };
}
