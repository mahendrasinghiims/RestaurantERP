using System.ComponentModel.DataAnnotations;
using RestaurantERP.Helpers;

namespace RestaurantERP.Models.ViewModels;

public class UserEditViewModel
{
    public int UserId { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Employee ID")]
    public string EmployeeCode { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Username { get; set; } = string.Empty;

    [DataType(DataType.Password)]
    [StringLength(50, MinimumLength = 6)]
    public string? Password { get; set; }

    [Required, StringLength(120)]
    [Display(Name = "Employee Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(120)]
    [Display(Name = "Email Id")]
    public string? Email { get; set; }

    [StringLength(20)]
    [Display(Name = "Contact No")]
    public string? Mobile { get; set; }

    [Required]
    [Display(Name = "Role")]
    public int? RoleId { get; set; }

    [Required]
    [Display(Name = "Site")]
    public int? StoreId { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Site Address")]
    public string? SiteAddress { get; set; }

    [Display(Name = "Country")]
    public int? CountryId { get; set; }

    [Display(Name = "State")]
    public int? StateId { get; set; }

    [Display(Name = "City")]
    public int? CityId { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Postal Code")]
    [StringLength(20)]
    public string? PostalCode { get; set; }

    [Display(Name = "Immigration Status")]
    [StringLength(50)]
    public string? ImmigrationStatus { get; set; }

    [Display(Name = "Emergency Contact No")]
    [StringLength(50)]
    public string? EmergencyContactNo { get; set; }

    [Required]
    [Money(AllowNegative = false)]
    [Display(Name = "Standard Rate Per Hour")]
    public decimal StandardRatePerHour { get; set; }

    [Money(AllowNegative = false)]
    [Display(Name = "Tax")]
    public decimal Tax { get; set; }

    [Required]
    [Display(Name = "Payroll Company")]
    public string? PayrollCompanyId { get; set; }

    [OptionalDate]
    [Display(Name = "Terminated Date")]
    [DataType(DataType.Date)]
    public DateTime? TerminatedDate { get; set; }

    [Money(AllowNegative = false)]
    [Display(Name = "Vacation Pay %")]
    public decimal VacationPayPercent { get; set; }

    [OptionalDate]
    [Display(Name = "Date")]
    [DataType(DataType.Date)]
    public DateTime? HireDate { get; set; }

    [OptionalDate]
    [Display(Name = "Immigration Expiry Date")]
    [DataType(DataType.Date)]
    public DateTime? ImmigrationExpiryDate { get; set; }

    [Required]
    [Display(Name = "Payroll Status")]
    public string PayrollStatus { get; set; } = "Active";

    [Required]
    [Money(AllowNegative = false)]
    [Display(Name = "Payroll Rate")]
    public decimal PayrollRate { get; set; }

    [Money(AllowNegative = false)]
    [Display(Name = "OT Hours Rate")]
    public decimal OtHoursRate { get; set; }

    [Required]
    [Display(Name = "Payroll Type")]
    public string? PayrollType { get; set; }

    [Display(Name = "Residential Address")]
    [StringLength(250)]
    public string? ResidentialAddress { get; set; }

    [Display(Name = "SIN")]
    [StringLength(20)]
    public string? Sin { get; set; }

    [Display(Name = "Emergency Contact Name")]
    [StringLength(120)]
    public string? EmergencyContactName { get; set; }

    [Display(Name = "Hiring Designation")]
    public string? HiringDesignationId { get; set; }

    [Required]
    [Display(Name = "Payroll Designation")]
    public string? PayrollDesignationId { get; set; }

    [Money(AllowNegative = false)]
    [Display(Name = "Cash Rate")]
    public decimal CashRate { get; set; }

    [Money(AllowNegative = false)]
    [Display(Name = "Stat 1.5 Hours Rate")]
    public decimal StatHoursRate { get; set; }

    [Display(Name = "Site Employee")]
    public bool IsSiteEmployee { get; set; } = true;

    [Display(Name = "Cash Only")]
    public bool IsCashOnly { get; set; }

    [Money(AllowNegative = false)]
    [Display(Name = "OT Hours Limit")]
    public decimal OtHoursLimit { get; set; }

    [Display(Name = "Attendance type")]
    [StringLength(10)]
    public string? HouseType { get; set; }
}
