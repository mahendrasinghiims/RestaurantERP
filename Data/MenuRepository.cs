using System.Data;
using Microsoft.Data.SqlClient;
using RestaurantERP.Models;
using RestaurantERP.Navigation;

namespace RestaurantERP.Data;

public class MenuRepository
{
    private readonly SqlHelper _sql;
    private readonly ILogger<MenuRepository> _logger;

    public MenuRepository(SqlHelper sql, ILogger<MenuRepository> logger)
    {
        _sql = sql;
        _logger = logger;
    }

    public async Task<IReadOnlyList<NavMenuItem>> GetTreeForRoleAsync(string roleCode)
    {
        try
        {
            var table = await _sql.QueryAsync("dbo.usp_Menu_GetByRole",
                SqlHelper.P("@RoleCode", roleCode, SqlDbType.NVarChar, 20));
            var flat = table.AsEnumerable().Select(Map).ToList();
            return MenuTree.FromFlat(flat);
        }
        catch (SqlException ex) when (ex.Number is 208 or 2812)
        {
            _logger.LogWarning("Menu tables are not available. Using the built-in role menu.");
            return MenuCatalog.ForRole(roleCode);
        }
    }

    private static NavMenuItem Map(DataRow row) => new()
    {
        MenuId = row.Field<int>("MenuId"),
        ParentMenuId = row.Field<int?>("ParentMenuId"),
        Key = row.Field<string>("MenuKey") ?? string.Empty,
        Title = row.Field<string>("Title") ?? string.Empty,
        Icon = row.Field<string?>("Icon"),
        Controller = row.Field<string?>("ControllerName"),
        Action = row.Field<string?>("ActionName"),
        SortOrder = row.Field<int>("SortOrder")
    };
}
