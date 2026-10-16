namespace RestaurantERP.Models;

public class AppUser
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Mobile { get; set; }
    public int RoleId { get; set; }
    public string RoleCode { get; set; } = string.Empty;
    public string RoleName { get; set; } = string.Empty;
    public int? StoreId { get; set; }
    public string? StoreName { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public DateTime? CreatedAt { get; set; }

    public string? EmployeeCode { get; set; }
    public string? SiteAddress { get; set; }
    public int? CountryId { get; set; }
    public int? StateId { get; set; }
    public int? CityId { get; set; }
    public int? DepartmentId { get; set; }
    public string? PostalCode { get; set; }
    public string? ImmigrationStatus { get; set; }
    public string? EmergencyContactNo { get; set; }
    public decimal StandardRatePerHour { get; set; }
    public decimal Tax { get; set; }
    public string? PayrollCompanyId { get; set; }
    public DateTime? TerminatedDate { get; set; }
    public decimal VacationPayPercent { get; set; }
    public DateTime? HireDate { get; set; }
    public DateTime? ImmigrationExpiryDate { get; set; }
    public string PayrollStatus { get; set; } = "Active";
    public decimal PayrollRate { get; set; }
    public decimal OtHoursRate { get; set; }
    public string? PayrollType { get; set; }
    public string? ResidentialAddress { get; set; }
    public string? Sin { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? HiringDesignationId { get; set; }
    public string? PayrollDesignationId { get; set; }
    public decimal CashRate { get; set; }
    public decimal StatHoursRate { get; set; }
    public bool IsSiteEmployee { get; set; } = true;
    public bool IsCashOnly { get; set; }
    public decimal OtHoursLimit { get; set; }
    public string? HouseType { get; set; }
}
