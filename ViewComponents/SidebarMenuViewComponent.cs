using Microsoft.AspNetCore.Mvc;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Navigation;

namespace RestaurantERP.ViewComponents;

public class SidebarMenuViewComponent : ViewComponent
{
    private readonly MenuRepository _menus;

    public SidebarMenuViewComponent(MenuRepository menus)
    {
        _menus = menus;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var items = await _menus.GetTreeForRoleAsync(UserClaimsPrincipal.GetRoleCode());
        var controller = ViewContext.RouteData.Values["controller"]?.ToString();
        var action = ViewContext.RouteData.Values["action"]?.ToString();
        MenuTree.MarkActive(items, controller, action);

        return View(new SidebarMenuViewModel
        {
            Items = items
        });
    }
}
