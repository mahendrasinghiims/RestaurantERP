namespace RestaurantERP.Models;

public static class FormReviewStatuses
{
    public const string Submitted = "Submitted";
    public const string UnderReview = "Under Review";
    public const string Returned = "Returned";
    public const string Approved = "Approved";

    public static string Display(string? status)
        => status == Approved ? "Approved/Completed" : status ?? string.Empty;

    public static string BadgeClass(string? status) => status switch
    {
        Returned => "status-returned",
        UnderReview => "status-underreview",
        Approved => "status-approved",
        _ => "status-submitted"
    };
}

public static class FormReviewActions
{
    public const string Consolidated = "Consolidated";
    public const string Returned = "Returned";
    public const string Resubmitted = "Resubmitted";
    public const string Approved = "Approved";
    public const string Reopened = "Reopened";
}

public static class FormReviewParty
{
    public static string Name(string? roleCode) => roleCode switch
    {
        RoleCodes.Auditor => "Auditor",
        RoleCodes.Deo => "DEO",
        RoleCodes.Admin => "Management",
        RoleCodes.Ssvr => "SSVR",
        RoleCodes.SuperAdmin => "Super Admin",
        _ => roleCode ?? string.Empty
    };
}

public class FormReviewRow
{
    public int StoreId { get; set; }
    public string StoreName { get; set; } = string.Empty;
    public DateTime EntryDate { get; set; }
    public string FormKey { get; set; } = string.Empty;
    public string FormName { get; set; } = string.Empty;
    public string OwnerRole { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public DateTime UpdatedAt { get; set; }

    public EntryFormRef? Form => EntryForms.Find(FormKey);
}

public class FormReviewHistoryRow
{
    public long FormReviewHistoryId { get; set; }
    public int StoreId { get; set; }
    public DateTime EntryDate { get; set; }
    public string FormKey { get; set; } = string.Empty;
    public string FormName { get; set; } = string.Empty;
    public string RaisedByName { get; set; } = string.Empty;
    public string RaisedByRole { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public string ActionTaken { get; set; } = string.Empty;
    public string PreviousStatus { get; set; } = string.Empty;
    public string NewStatus { get; set; } = string.Empty;
    public DateTime ActionAt { get; set; }

    public DateTime ActionAtLocal => DateTime.SpecifyKind(ActionAt, DateTimeKind.Utc).ToLocalTime();
}

public class FormReviewQueueItem
{
    public int StoreId { get; set; }
    public string StoreName { get; set; } = string.Empty;
    public DateTime EntryDate { get; set; }
    public int FormCount { get; set; }
}

public class AuditorFormPanel
{
    public string Title { get; init; } = string.Empty;
    public IReadOnlyList<FormReviewRow> Rows { get; init; } = [];
}

public class AuditorBoard
{
    public DateTime? DateFrom { get; init; }
    public DateTime? DateTo { get; init; }
    public IReadOnlyList<AuditorFormPanel> DeoForms { get; init; } = [];
    public IReadOnlyList<AuditorFormPanel> SsvrForms { get; init; } = [];
}

public class DashboardReview
{
    public static DashboardReview Empty { get; } = new();

    public IReadOnlyList<FormReviewRow> Alerts { get; init; } = [];
    public IReadOnlyList<FormReviewRow> AllDateForms { get; init; } = [];
    public IReadOnlyList<FormReviewRow> DeskForms { get; init; } = [];
    public IReadOnlyList<FormReviewHistoryRow> History { get; init; } = [];
    public IReadOnlyList<FormReviewQueueItem> Queue { get; init; } = [];
    public bool ShowDesk { get; init; }
    public bool ShowQueue { get; init; }
}
