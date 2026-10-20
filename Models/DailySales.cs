namespace RestaurantERP.Models;

public class DailySaleEntry
{
    public int Index { get; set; }
    public DateTime SaleDate { get; set; }
    public decimal? Foc { get; set; }
    public decimal? Dra { get; set; }
    public decimal? Be { get; set; }
    public decimal? Wii { get; set; }
    public decimal? Liqu { get; set; }
    public decimal? Reta { get; set; }
    public decimal? NonFee { get; set; }
    public decimal? AprvProm { get; set; }
    public decimal? Delive { get; set; }
    public decimal? Unassign { get; set; }
    public decimal? G { get; set; }
    public decimal? L { get; set; }
    public decimal? P { get; set; }

    public bool HasAmount =>
        Foc.HasValue || Dra.HasValue || Be.HasValue || Wii.HasValue || Liqu.HasValue || Reta.HasValue
        || NonFee.HasValue || AprvProm.HasValue || Delive.HasValue || Unassign.HasValue
        || G.HasValue || L.HasValue || P.HasValue;

    public decimal NetSales =>
        (Foc ?? 0) + (Dra ?? 0) + (Be ?? 0) + (Wii ?? 0) + (Liqu ?? 0) + (Reta ?? 0)
        + (NonFee ?? 0) + (AprvProm ?? 0) + (Delive ?? 0) + (Unassign ?? 0);

    public decimal TotalTi => (G ?? 0) + (L ?? 0) + (P ?? 0);
}

public class DailySalesPage
{
    public int StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool StoreLocked { get; set; }
    public bool CanEdit { get; set; }
    public DateTime SaleDate { get; set; }
    public DailySaleEntry Entry { get; set; } = new();
    public IReadOnlyList<EodAttachmentGroup> Attachments { get; set; } = [];
}

public class DailySalesSaveInput
{
    public int StoreId { get; set; }
    public DailySaleEntry Entry { get; set; } = new();
}
