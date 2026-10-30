namespace RestaurantERP.Models;

public class EntryFormStatus
{
    public string Name { get; init; } = string.Empty;
    public bool IsSubmitted { get; init; }
    public string State { get; init; } = "Pending";
}
