using System.ComponentModel.DataAnnotations;
using RestaurantERP.Helpers;

namespace RestaurantERP.Models;

public class PayrollCompany
{
    public int CompanyId { get; set; }

    [Required, StringLength(20)]
    [Display(Name = "Company code")]
    public string CompanyCode { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [Display(Name = "Company name")]
    public string CompanyName { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "GST number")]
    public string? GstNumber { get; set; }

    [StringLength(50)]
    [Display(Name = "PST number")]
    public string? PstNumber { get; set; }

    [StringLength(200)]
    public string? Address { get; set; }

    [StringLength(50)]
    public string? City { get; set; }

    [StringLength(50)]
    public string? Province { get; set; }

    [StringLength(50)]
    [Display(Name = "Postal code")]
    public string? PostalCode { get; set; }

    [StringLength(50)]
    public string? Phone { get; set; }

    [StringLength(50), EmailAddress]
    public string? Email { get; set; }

    [StringLength(50)]
    [Display(Name = "Payroll number")]
    public string? PayrollNumber { get; set; }

    [StringLength(50)]
    [Display(Name = "Company type")]
    public string? CompanyType { get; set; }

    [StringLength(50)]
    [Display(Name = "Corporate business number")]
    public string? CorporateBusinessNumber { get; set; }

    [OptionalDate]
    [DataType(DataType.Date)]
    [Display(Name = "Registration date")]
    public DateTime? RegistrationDate { get; set; }
}
