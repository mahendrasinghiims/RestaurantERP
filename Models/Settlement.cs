namespace RestaurantERP.Models;

public class SettlementEntry
{
    public DateTime SaleDate { get; set; }
    public decimal? PosVisa { get; set; }
    public decimal? PosMastercard { get; set; }
    public decimal? PosAmex { get; set; }
    public decimal? PosDiscover { get; set; }
    public decimal? PosGcSold { get; set; }
    public decimal? PosDebit { get; set; }
    public decimal? PosMml { get; set; }
    public decimal? PosGcDiscAdj { get; set; }
    public decimal? TdVisa { get; set; }
    public decimal? TdMastercard { get; set; }
    public decimal? TdDiscover { get; set; }
    public decimal? TdGcCredit { get; set; }
    public decimal? TdGcSold { get; set; }
    public decimal? TdDebit { get; set; }
    public decimal? TdMml { get; set; }
    public string? Remarks { get; set; }

    public decimal DiffVisa => (PosVisa ?? 0) + (TdVisa ?? 0);
    public decimal DiffMastercard => (PosMastercard ?? 0) + (TdMastercard ?? 0);
    public decimal DiffAmex => PosAmex ?? 0;
    public decimal DiffDiscover => (PosDiscover ?? 0) + (TdDiscover ?? 0);
    public decimal DiffGcCredit => TdGcCredit ?? 0;
    public decimal DiffGcSold => (PosGcSold ?? 0) + (TdGcSold ?? 0);
    public decimal DiffDebit => (PosDebit ?? 0) + (TdDebit ?? 0);
    public decimal DiffMml => (PosMml ?? 0) + (TdMml ?? 0) + (PosGcDiscAdj ?? 0);

    public decimal TotalDiff =>
        DiffVisa + DiffMastercard + DiffAmex + DiffDiscover + DiffGcCredit + DiffGcSold + DiffDebit + DiffMml;
}

public class SettlementPage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool StoreLocked { get; set; }
    public bool CanEdit { get; set; }
    public DateTime SaleDate { get; set; }
    public SettlementEntry Entry { get; set; } = new();
    public IReadOnlyList<EodAttachmentGroup> Attachments { get; set; } = [];
}

public class SettlementSaveInput
{
    public int StoreId { get; set; }
    public SettlementEntry Entry { get; set; } = new();
}
