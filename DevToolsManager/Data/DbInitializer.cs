using DevToolsManager.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DevToolsManager.Data;

public static class DbInitializer
{
    public static void Initialize(AppDbContext context, IConfiguration configuration, ILogger logger)
    {
        context.Database.EnsureCreated();

        if (context.Users.Any()) return;

        var bootstrapUsername = configuration["BootstrapAdmin:Username"]?.Trim();
        var bootstrapPassword = configuration["BootstrapAdmin:Password"];

        if (string.IsNullOrWhiteSpace(bootstrapUsername) || string.IsNullOrWhiteSpace(bootstrapPassword))
        {
            throw new InvalidOperationException(
                "No users are configured. Set BootstrapAdmin__Username and BootstrapAdmin__Password environment variables before the first run.");
        }

        if (bootstrapPassword.Length < 8)
        {
            throw new InvalidOperationException(
                "BootstrapAdmin__Password must be at least 8 characters long.");
        }

        // Seed bootstrap user from environment-backed configuration
        var admin = new AppUser
        {
            Username = bootstrapUsername,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(bootstrapPassword),
            Role = "Admin",
            CreatedAt = DateTime.UtcNow
        };
        context.Users.Add(admin);

        // Seed products
        var products = new List<Product>
        {
            new() { Name = "Dell Monitor 27\"", Category = "Monitor", Price = 349.99m, Quantity = 8, MinStock = 3, Serial = "MON-DELL-001", Location = "Warehouse A" },
            new() { Name = "Logitech MX Keys", Category = "Keyboard", Price = 119.99m, Quantity = 2, MinStock = 5, Serial = "KB-LOG-001", Location = "Warehouse B" },
            new() { Name = "HP LaserJet M404", Category = "Printer", Price = 289.00m, Quantity = 1, MinStock = 2, Serial = "PRN-HP-001", Location = "Office 1" },
            new() { Name = "Cisco Switch 24P", Category = "Network", Price = 599.00m, Quantity = 4, MinStock = 2, Serial = "NET-CSC-001", Location = "Server Room" },
            new() { Name = "USB-C Hub 7in1", Category = "Cable", Price = 39.99m, Quantity = 0, MinStock = 10, Serial = "CBL-USB-001", Location = "Warehouse B" },
            new() { Name = "Samsung SSD 1TB", Category = "Storage", Price = 109.99m, Quantity = 15, MinStock = 5, Serial = "SSD-SAM-001", Location = "Warehouse A" },
            new() { Name = "Logitech MX Master 3S", Category = "Mouse", Price = 99.99m, Quantity = 6, MinStock = 3, Serial = "MOU-LOG-001", Location = "Warehouse B" },
            new() { Name = "APC UPS 1500VA", Category = "Power", Price = 449.00m, Quantity = 3, MinStock = 2, Serial = "UPS-APC-001", Location = "Server Room" },
            new() { Name = "Cat6 Patch Cable 3m", Category = "Cable", Price = 8.99m, Quantity = 50, MinStock = 20, Serial = "CBL-CAT6-001", Location = "Warehouse A" },
            new() { Name = "Dell Laptop Latitude 5540", Category = "Laptop", Price = 1299.00m, Quantity = 0, MinStock = 3, Serial = "LAP-DELL-001", Location = "Office 2" }
        };
        context.Products.AddRange(products);

        // Seed licenses
        var licenses = new List<License>
        {
            new() { SoftwareName = "Windows 11 Pro", LicenseKey = "W11PR-XXXXX-XXXXX-XXXXX-XXXXX", Status = LicenseStatus.Active, ExpiryDate = new DateTime(2027, 1, 1), AssignedTo = bootstrapUsername, Version = "11 Pro" },
            new() { SoftwareName = "Adobe Creative Cloud Team", LicenseKey = "ADOBE-CC-XXXXX-XXXXX-XXXXX", Status = LicenseStatus.Active, ExpiryDate = DateTime.UtcNow.AddDays(15), AssignedTo = "designer01", Version = "2024", Notes = "Team license - expiring soon" },
            new() { SoftwareName = "Microsoft 365 Business", LicenseKey = "M365B-XXXXX-XXXXX-XXXXX-XXXXX", Status = LicenseStatus.Active, ExpiryDate = new DateTime(2026, 6, 1), AssignedTo = "office-team", Version = "Business Premium" },
            new() { SoftwareName = "Antivirus Corporate", LicenseKey = "AVCRP-XXXXX-XXXXX-XXXXX-XXXXX", Status = LicenseStatus.Expired, ExpiryDate = new DateTime(2025, 1, 1), AssignedTo = "all-devices", Version = "v12" },
            new() { SoftwareName = "Slack Business+", LicenseKey = "SLACK-BIZ-XXXXX-XXXXX-XXXXX", Status = LicenseStatus.Unused, ExpiryDate = new DateTime(2027, 3, 1), Version = "Business+" }
        };
        context.Licenses.AddRange(licenses);

        // Seed some operation logs
        context.OperationLogs.AddRange(
            new OperationLog { Operation = "add", EntityType = "Product", EntityName = "Dell Monitor 27\"", Username = bootstrapUsername, Timestamp = DateTime.UtcNow.AddHours(-2) },
            new OperationLog { Operation = "add", EntityType = "License", EntityName = "Windows 11 Pro", Username = bootstrapUsername, Timestamp = DateTime.UtcNow.AddHours(-1) },
            new OperationLog { Operation = "edit", EntityType = "Product", EntityName = "Logitech MX Keys", Details = "Updated quantity", Username = bootstrapUsername, Timestamp = DateTime.UtcNow.AddMinutes(-30) }
        );

        context.SaveChanges();
        logger.LogInformation("Bootstrap admin account '{Username}' created from environment configuration.", bootstrapUsername);
    }
}
