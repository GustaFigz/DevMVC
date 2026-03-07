using DevToolsManager.Data;
using DevToolsManager.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace DevToolsManager.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _context;

    public AuthService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AppUser?> LoginAsync(string username, string password)
    {
        var normalizedUsername = username?.Trim() ?? string.Empty;
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Username.ToLower() == normalizedUsername.ToLower());

        if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            return null;

        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return user;
    }

    public async Task<AppUser> RegisterAsync(string username, string password)
    {
        return await CreateUserAsync(username, password, "User");
    }

    public async Task<AppUser> CreateUserAsync(string username, string password, string role = "User")
    {
        var normalizedUsername = username?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(normalizedUsername))
        {
            throw new InvalidOperationException("Username is required.");
        }

        var exists = await _context.Users
            .AnyAsync(u => u.Username.ToLower() == normalizedUsername.ToLower());

        if (exists)
            throw new InvalidOperationException($"Username '{normalizedUsername}' is already taken.");

        var normalizedRole = string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase)
            ? "Admin"
            : "User";

        var user = new AppUser
        {
            Username = normalizedUsername,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = normalizedRole,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task<IReadOnlyList<AppUser>> GetAllUsersAsync()
    {
        return await _context.Users
            .OrderByDescending(user => user.Role == "Admin")
            .ThenBy(user => user.Username)
            .ToListAsync();
    }

    public async Task<bool> ChangePasswordAsync(int userId, string oldPassword, string newPassword)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return false;

        if (!BCrypt.Net.BCrypt.Verify(oldPassword, user.PasswordHash))
            return false;

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await _context.SaveChangesAsync();
        return true;
    }

    public bool IsAuthenticated(HttpContext context)
    {
        return context.Session.GetInt32("UserId") != null;
    }

    public AppUser? GetCurrentUser(HttpContext context)
    {
        var userId = context.Session.GetInt32("UserId");
        if (userId == null) return null;

        return new AppUser
        {
            Id = userId.Value,
            Username = context.Session.GetString("Username") ?? "",
            Role = context.Session.GetString("UserRole") ?? "User"
        };
    }
}
