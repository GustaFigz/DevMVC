using Microsoft.AspNetCore.Mvc;
using DevToolsManager.Services;
using DevToolsManager.ViewModels;

namespace DevToolsManager.Controllers;

[Route("auth")]
public class AuthController : Controller
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpGet("login")]
    public IActionResult Login()
    {
        if (_authService.IsAuthenticated(HttpContext))
            return Redirect("/");
        return View();
    }

    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _authService.LoginAsync(model.Username, model.Password);
        if (user == null)
        {
            ModelState.AddModelError("", "Invalid username or password");
            return View(model);
        }

        HttpContext.Session.SetInt32("UserId", user.Id);
        HttpContext.Session.SetString("Username", user.Username);
        HttpContext.Session.SetString("UserRole", user.Role);

        return Redirect("/");
    }

    [HttpGet("register")]
    public IActionResult Register()
    {
        if (!_authService.IsAuthenticated(HttpContext))
            return Redirect("/auth/login");

        if (!string.Equals(HttpContext.Session.GetString("UserRole"), "Admin", StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = "Only administrators can create new accounts.";
            return Redirect("/");
        }

        return RedirectToAction("Index", "Users");
    }

    [HttpPost("register")]
    [ValidateAntiForgeryToken]
    public IActionResult Register(RegisterViewModel model)
    {
        if (!_authService.IsAuthenticated(HttpContext))
            return Redirect("/auth/login");

        if (!string.Equals(HttpContext.Session.GetString("UserRole"), "Admin", StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = "Only administrators can create new accounts.";
            return Redirect("/");
        }

        return RedirectToAction("Index", "Users");
    }

    [HttpGet("change-password")]
    public IActionResult ChangePassword()
    {
        if (!_authService.IsAuthenticated(HttpContext))
            return Redirect("/auth/login");
        return View();
    }

    [HttpPost("change-password")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!_authService.IsAuthenticated(HttpContext))
            return Redirect("/auth/login");

        if (!ModelState.IsValid) return View(model);

        var userId = HttpContext.Session.GetInt32("UserId")!.Value;
        var success = await _authService.ChangePasswordAsync(userId, model.OldPassword, model.NewPassword);

        if (!success)
        {
            ModelState.AddModelError("", "Current password is incorrect");
            return View(model);
        }

        TempData["SuccessMessage"] = "Password changed successfully";
        return Redirect("/");
    }

    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        HttpContext.Session.Clear();
        return Redirect("/auth/login");
    }
}
