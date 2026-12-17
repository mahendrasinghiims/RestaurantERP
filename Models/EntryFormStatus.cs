namespace RestaurantERP.Models;

public class EntryFormStatus
{
    public string FormKey { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool IsSubmitted { get; init; }
    public string State { get; set; } = "Pending";
    public string? Remarks { get; set; }
}
