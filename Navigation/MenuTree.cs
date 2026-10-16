using RestaurantERP.Models;

namespace RestaurantERP.Navigation;

public static class MenuTree
{
    public static IReadOnlyList<NavMenuItem> FromFlat(IEnumerable<NavMenuItem> flat)
    {
        var items = flat.OrderBy(item => item.SortOrder).ThenBy(item => item.Title).ToList();
        foreach (var item in items)
        {
            item.Children = [];
        }

        var byId = items.ToDictionary(item => item.MenuId);
        var roots = new List<NavMenuItem>();
        foreach (var item in items)
        {
            if (item.ParentMenuId is int parentId && byId.TryGetValue(parentId, out var parent))
            {
                parent.Children.Add(item);
            }
            else
            {
                roots.Add(item);
            }
        }

        return roots
            .Where(item => item.Children.Count > 0 || !string.IsNullOrWhiteSpace(item.Controller))
            .ToList();
    }

    public static void MarkActive(IEnumerable<NavMenuItem> items, string? controller, string? action)
    {
        var list = items as IList<NavMenuItem> ?? items.ToList();
        MarkLevel(list, controller, action);
    }

    private static void MarkLevel(IList<NavMenuItem> items, string? controller, string? action)
    {
        foreach (var item in items)
        {
            if (item.Children.Count > 0)
            {
                MarkLevel(item.Children, controller, action);
                item.IsActive = item.Children.Any(child => child.IsActive);
                item.IsOpen = item.IsActive || item.Children.Any(child => child.IsOpen);
            }
            else
            {
                item.IsActive = string.Equals(item.Controller, controller, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(item.Action, action, StringComparison.OrdinalIgnoreCase);
            }
        }

        if (items.Any(item => item.IsActive) || string.IsNullOrEmpty(controller))
        {
            return;
        }

        var fallback = items.FirstOrDefault(item =>
            item.Children.Count == 0
            && string.Equals(item.Controller, controller, StringComparison.OrdinalIgnoreCase)
            && string.Equals(item.Action, "Index", StringComparison.OrdinalIgnoreCase));
        if (fallback is not null)
        {
            fallback.IsActive = true;
        }
    }
}
