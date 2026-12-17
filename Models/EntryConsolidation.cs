namespace RestaurantERP.Models;

public class EntryConsolidation
{
    public bool IsStarted { get; set; }
    public bool SsvrConsolidated { get; set; }
    public bool DeoConsolidated { get; set; }
    public int? SsvrConsolidatedBy { get; set; }
    public string? SsvrConsolidatedByName { get; set; }
    public int? DeoConsolidatedBy { get; set; }
    public string? DeoConsolidatedByName { get; set; }
}
