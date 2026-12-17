using System.Globalization;

namespace RestaurantERP.Services;

public class EntryDateSession
{
    public const string DateKey = "EntryDate";
    public const string StoreKey = "EntryStoreId";
    public const string ReviewKey = "EntryReviewOpen";

    private readonly IHttpContextAccessor _http;

    public EntryDateSession(IHttpContextAccessor http)
    {
        _http = http;
    }

    public DateTime? Date
    {
        get
        {
            var raw = _http.HttpContext?.Session.GetString(DateKey);
            return DateTime.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                ? date.Date
                : null;
        }
    }

    public int? StoreId
    {
        get
        {
            var raw = _http.HttpContext?.Session.GetInt32(StoreKey);
            return raw is > 0 ? raw : null;
        }
    }

    public bool IsReviewOpen(int storeId, DateTime date)
        => string.Equals(ReviewToken(), Token(storeId, date), StringComparison.Ordinal);

    public void Set(DateTime date, int storeId, bool openReview = false)
    {
        var session = _http.HttpContext?.Session
            ?? throw new InvalidOperationException("Session is not available.");
        session.SetString(DateKey, date.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        session.SetInt32(StoreKey, storeId);
        if (openReview)
        {
            session.SetString(ReviewKey, Token(storeId, date));
        }
        else
        {
            session.Remove(ReviewKey);
        }
    }

    private string? ReviewToken()
        => _http.HttpContext?.Session.GetString(ReviewKey);

    private static string Token(int storeId, DateTime date)
        => storeId + "|" + date.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
