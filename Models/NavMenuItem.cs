namespace RestaurantERP.Models;

public class NavMenuItem
{
    public int MenuId { get; set; }
    public int? ParentMenuId { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? Controller { get; set; }
    public string? Action { get; set; }
    public int SortOrder { get; set; }
    public string[] Roles { get; set; } = [];
    public bool IsActive { get; set; }
    public bool IsOpen { get; set; }
    public List<NavMenuItem> Children { get; set; } = [];
}

public class SidebarMenuViewModel
{
    public IReadOnlyList<NavMenuItem> Items { get; init; } = [];
}
