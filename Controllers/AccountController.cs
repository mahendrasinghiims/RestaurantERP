using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestaurantERP.Data;
using RestaurantERP.Helpers;
using RestaurantERP.Models;
using RestaurantERP.Models.ViewModels;

namespace RestaurantERP.Controllers;

public class AccountController : Controller
{
    private readonly UserRepository _users;
    private readonly AuditLogRepository _audit;

    public AccountController(UserRepository users, AuditLogRepository audit)
    {
        _users = users;
        _audit = audit;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Index(string? returnUrl = null) => Login(returnUrl);

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View("Login", new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View("Login", model);
        }

        var user = await _users.GetByUsernameAsync(model.Username.Trim());
        if (user is null || !user.IsActive || !PasswordHelper.Verify(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            await _audit.InsertAsync(user?.UserId, model.Username.Trim(), user?.RoleCode, "LOGIN_FAILED", "User", user?.UserId, user?.StoreId, "Invalid credentials", HttpContext.Connection.RemoteIpAddress?.ToString());
            return View("Login", model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.GivenName, user.FullName),
            new(ClaimTypes.Role, user.RoleCode),
            new("RoleName", user.RoleName),
            new("StoreId", user.StoreId?.ToString() ?? string.Empty),
            new("StoreName", user.StoreName ?? string.Empty)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var properties = new AuthenticationProperties
        {
            IsPersistent = model.RememberMe,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(model.RememberMe ? 12 : 8)
        };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties);
        await _users.UpdateLastLoginAsync(user.UserId);
        await _audit.InsertAsync(user.UserId, user.Username, user.RoleCode, "LOGIN", "User", user.UserId, user.StoreId, "Successful login", HttpContext.Connection.RemoteIpAddress?.ToString());

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _audit.InsertAsync(User.GetUserId(), User.GetUsername(), User.GetRoleCode(), "LOGOUT", "User", User.GetUserId(), User.GetStoreId(), "User signed out", HttpContext.Connection.RemoteIpAddress?.ToString());
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();
}
