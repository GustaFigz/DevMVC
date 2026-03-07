using DevToolsManager.Models;
using Microsoft.AspNetCore.Http;

namespace DevToolsManager.Services;

public interface IAuthService
{
    Task<AppUser?> LoginAsync(string username, string password);
    Task<AppUser> RegisterAsync(string username, string password);
    Task<AppUser> CreateUserAsync(string username, string password, string role = "User");
    Task<IReadOnlyList<AppUser>> GetAllUsersAsync();
    Task<bool> ChangePasswordAsync(int userId, string oldPassword, string newPassword);
    bool IsAuthenticated(HttpContext context);
    AppUser? GetCurrentUser(HttpContext context);
}
