using System.ComponentModel.DataAnnotations;

namespace RestaurantERP.Models;

public class CommonMasterEntry
{
    public string MasterType { get; set; } = CommonMasterTypes.Role;

    public int Id { get; set; }

    [StringLength(50)]
    public string? Code { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    public int? DepartmentId { get; set; }

    public string? DepartmentName { get; set; }

    public bool IsSystemRole =>
        MasterType == CommonMasterTypes.Role
        && !string.IsNullOrWhiteSpace(Code)
        && RoleCodes.All.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(Code, StringComparer.OrdinalIgnoreCase);
}
