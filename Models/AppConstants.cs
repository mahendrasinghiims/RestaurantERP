namespace RestaurantERP.Models;

public static class RoleCodes
{
    public const string Deo = "DEO";
    public const string Ssvr = "SSVR";
    public const string Auditor = "AUDITOR";
    public const string Admin = "ADMIN";
    public const string SuperAdmin = "SUPERADMIN";

    public const string All = "DEO,SSVR,AUDITOR,ADMIN,SUPERADMIN";
    public const string Operations = "DEO,SSVR,ADMIN,SUPERADMIN";
    public const string Management = "ADMIN";
    public const string AuditAndAbove = "AUDITOR,ADMIN,SUPERADMIN";
}

public static class ReportStatuses
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string Verified = "Verified";
    public const string Audited = "Audited";
    public const string Consolidated = "Consolidated";
}
