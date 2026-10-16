namespace RestaurantERP.Models;

public static class CommonMasterTypes
{
    public const string Role = "ROLE";
    public const string Department = "DEPARTMENT";
    public const string PayrollDesignation = "PAYROLL_DESIGNATION";

    public static bool IsKnown(string? type)
        => type is Role or Department or PayrollDesignation;

    public static string Title(string type) => type switch
    {
        Role => "Role",
        Department => "Department",
        PayrollDesignation => "Payroll designation",
        _ => "Common master"
    };

    public static string Plural(string type) => type switch
    {
        Role => "Roles",
        Department => "Departments",
        PayrollDesignation => "Payroll designations",
        _ => "Masters"
    };
}
