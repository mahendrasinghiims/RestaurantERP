using System.Security.Claims;

namespace RestaurantERP.Helpers;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
        => int.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");

    public static string GetUsername(this ClaimsPrincipal user)
        => user.Identity?.Name ?? string.Empty;

    public static string GetFullName(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.GivenName) ?? user.Identity?.Name ?? string.Empty;

    public static string GetRoleCode(this ClaimsPrincipal user)
        => user.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    public static string GetRoleName(this ClaimsPrincipal user)
        => user.FindFirstValue("RoleName") ?? user.GetRoleCode();

    public static int? GetStoreId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue("StoreId");
        return string.IsNullOrWhiteSpace(value) ? null : int.Parse(value);
    }

    public static string? GetStoreName(this ClaimsPrincipal user)
        => user.FindFirstValue("StoreName");

    public static bool IsInAnyRole(this ClaimsPrincipal user, params string[] roles)
        => roles.Any(user.IsInRole);
}
