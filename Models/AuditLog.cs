namespace RestaurantERP.Models;

public class AuditLog
{
    public long LogId { get; set; }
    public int? UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? RoleCode { get; set; }
    public string ActionName { get; set; } = string.Empty;
    public string? EntityName { get; set; }
    public int? EntityId { get; set; }
    public int? StoreId { get; set; }
    public string? Details { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}
