using RestaurantERP.Models;

namespace RestaurantERP.Navigation;

/// <summary>
/// Built-in menu used to seed the database and as a fallback when menu tables are not available.
/// Role lists use the same codes as <see cref="RoleCodes"/>. An empty role list on a group
/// means the group is shown when the user can see at least one child.
/// </summary>
public static class MenuCatalog
{
    private static readonly string[] AllRoles = Split(RoleCodes.All);
    private static readonly string[] AuditRoles = Split(RoleCodes.AuditAndAbove);
    private static readonly string[] AdminRoles = Split(RoleCodes.Management);
    private static readonly string[] SsvrTaskRoles = Split(RoleCodes.SsvrTasks);
    private static readonly string[] DeoTaskRoles = Split(RoleCodes.DeoTasks);
    private static readonly string[] ReportCreatorRoles = Split(RoleCodes.ReportCreators);

    public static IReadOnlyList<NavMenuItem> All { get; } =
    [
        Link("dashboard", "Dashboard", "bi-grid-1x2", "Dashboard", "Index", 10, AllRoles),
        Link("auditor-review", "Auditor review", "bi-clipboard-data", "Auditor", "Index", 15, AuditRoles),
        Group("reports", "Daily reports", "bi-journal-text", 20,
        [
            Link("reports-list", "All reports", "bi-list-ul", "DailyReport", "Index", 10, DeoTaskRoles),
            Link("reports-new", "New report", "bi-plus-circle", "DailyReport", "Create", 20, ReportCreatorRoles)
        ]),
        Group("eod", "EOD", "bi-moon-stars", 25,
        [
            Link("eod-invoice", "Invoice", "bi-receipt", "Eod", "Invoice", 10, DeoTaskRoles),
            Link("reports-sales", "Daily sales", "bi-table", "DailySales", "Index", 12, DeoTaskRoles),
            Link("reports-cash", "Cash reconciliation", "bi-cash-coin", "CashReconciliation", "Index", 14, DeoTaskRoles),
            Link("eod-cash-management", "Cash management", "bi-wallet2", "CashManagement", "Index", 16, SsvrTaskRoles),
            Link("eod-preparation", "EOD Preparation", "bi-clipboard-check", "Eod", "Preparation", 20, SsvrTaskRoles),
            Link("eod-uber", "Uber", "bi-car-front", "Uber", "Index", 22, DeoTaskRoles),
            Link("eod-skip", "Skip", "bi-bag", "Skip", "Index", 24, DeoTaskRoles),
            Link("eod-doordash", "DoorDash", "bi-bag-check", "DoorDash", "Index", 26, DeoTaskRoles),
            Link("eod-discount", "Discount summary", "bi-percent", "DiscountSummary", "Index", 30, DeoTaskRoles),
            Link("eod-settlement", "Settlement", "bi-bank", "Settlement", "Index", 40, DeoTaskRoles)
        ]),
        Group("attendance", "Attendance", "bi-calendar3", 27,
        [
            Link("attendance-foh", "FOH Attendance", "bi-person-workspace", "Attendance", "Foh", 10, SsvrTaskRoles),
            Link("attendance-hoh", "HOH Attendance", "bi-cup-hot", "Attendance", "Hoh", 20, SsvrTaskRoles)
        ]),
        Group("admin", "Administration", "bi-gear", 30,
        [
            Link("admin-users", "Employees", "bi-people", "Users", "Index", 10, AdminRoles),
            Link("admin-stores", "Stores", "bi-shop", "Stores", "Index", 20, AdminRoles),
            Link("admin-vendors", "Vendors", "bi-truck", "Vendors", "Index", 25, AdminRoles),
            Link("admin-payroll", "Payroll companies", "bi-building", "PayrollCompanies", "Index", 30, AdminRoles),
            Link("admin-common", "Common masters", "bi-collection", "CommonMasters", "Index", 40, AdminRoles)
        ]),
        Link("audit-trail", "Audit trail", "bi-shield-check", "Audit", "Index", 40, AuditRoles)
    ];

    public static IReadOnlyList<NavMenuItem> ForRole(string roleCode)
    {
        return All
            .Select(item => CloneIfVisible(item, roleCode))
            .Where(item => item is not null)
            .Cast<NavMenuItem>()
            .ToList();
    }

    private static NavMenuItem? CloneIfVisible(NavMenuItem source, string roleCode)
    {
        var children = source.Children
            .Select(child => CloneIfVisible(child, roleCode))
            .Where(child => child is not null)
            .Cast<NavMenuItem>()
            .ToList();

        var allowed = source.Roles.Length == 0
            || source.Roles.Contains(roleCode, StringComparer.OrdinalIgnoreCase);

        if (source.Children.Count > 0)
        {
            if (!allowed || children.Count == 0)
            {
                return null;
            }

            return Copy(source, children);
        }

        if (!allowed || string.IsNullOrWhiteSpace(source.Controller))
        {
            return null;
        }

        return Copy(source, []);
    }

    private static NavMenuItem Copy(NavMenuItem source, List<NavMenuItem> children) => new()
    {
        Key = source.Key,
        Title = source.Title,
        Icon = source.Icon,
        Controller = source.Controller,
        Action = source.Action,
        SortOrder = source.SortOrder,
        Roles = source.Roles,
        Children = children
    };

    private static NavMenuItem Link(string key, string title, string icon, string controller, string action, int sortOrder, string[] roles)
        => new()
        {
            Key = key,
            Title = title,
            Icon = icon,
            Controller = controller,
            Action = action,
            SortOrder = sortOrder,
            Roles = roles
        };

    private static NavMenuItem Group(string key, string title, string icon, int sortOrder, NavMenuItem[] children)
        => new()
        {
            Key = key,
            Title = title,
            Icon = icon,
            SortOrder = sortOrder,
            Children = children.ToList()
        };

    private static string[] Split(string roles)
        => roles.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
