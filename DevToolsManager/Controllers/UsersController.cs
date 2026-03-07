using DevToolsManager.Services;
using DevToolsManager.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DevToolsManager.Controllers;

[Route("users")]
public class UsersController : Controller
{
    private readonly IAuthService _authService;
    private readonly ILogService _logService;

    public UsersController(IAuthService authService, ILogService logService)
    {
        _authService = authService;
        _logService = logService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var guard = EnsureAdminAccess();
        if (guard != null)
        {
            return guard;
        }

        return View(await BuildViewModelAsync());
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserManagementViewModel model)
    {
        var guard = EnsureAdminAccess();
        if (guard != null)
        {
            return guard;
        }

        if (!ModelState.IsValid)
        {
            SetPageMeta();
            model.Users = (await _authService.GetAllUsersAsync()).ToList();
            return View("Index", model);
        }

        try
        {
            var user = await _authService.CreateUserAsync(model.Username, model.Password, model.Role);
            var actor = HttpContext.Session.GetString("Username");
            await _logService.LogAsync("add", "User", user.Username, $"Role: {user.Role}", actor);
            TempData["SuccessMessage"] = $"Account '{user.Username}' created successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            SetPageMeta();
            model.Users = (await _authService.GetAllUsersAsync()).ToList();
            return View("Index", model);
        }
    }

    private async Task<UserManagementViewModel> BuildViewModelAsync()
    {
        SetPageMeta();
        return new UserManagementViewModel
        {
            Role = "User",
            Users = (await _authService.GetAllUsersAsync()).ToList()
        };
    }

    private IActionResult? EnsureAdminAccess()
    {
        if (!string.Equals(HttpContext.Session.GetString("UserRole"), "Admin", StringComparison.OrdinalIgnoreCase))
        {
            TempData["ErrorMessage"] = "Only administrators can manage accounts.";
            return Redirect("/");
        }

        return null;
    }

    private void SetPageMeta()
    {
        ViewData["ActivePage"] = "Users";
        ViewData["Title"] = "Users";
        ViewData["PageSubtitle"] = "Create new accounts, review roles, and keep workspace access under control.";
    }
}
