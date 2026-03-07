using DevToolsManager.Data;
using DevToolsManager.Models;
using Microsoft.EntityFrameworkCore;

namespace DevToolsManager.Services;

public class LicenseService : ILicenseService
{
    private readonly AppDbContext _context;

    public LicenseService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<License>> GetAllAsync()
    {
        return await _context.Licenses
            .OrderBy(l => l.SoftwareName)
            .ToListAsync();
    }

    public async Task<License?> GetByIdAsync(int id)
    {
        return await _context.Licenses.FindAsync(id);
    }

    public async Task<License> CreateAsync(License license)
    {
        license.CreatedAt = DateTime.UtcNow;
        _context.Licenses.Add(license);
        await _context.SaveChangesAsync();
        return license;
    }

    public async Task<License> UpdateAsync(License license)
    {
        var existing = await _context.Licenses.FindAsync(license.Id)
            ?? throw new KeyNotFoundException($"License with ID {license.Id} not found.");

        existing.SoftwareName = license.SoftwareName;
        existing.LicenseKey = license.LicenseKey;
        existing.AssignedTo = license.AssignedTo;
        existing.Version = license.Version;
        existing.Status = license.Status;
        existing.ExpiryDate = license.ExpiryDate;
        existing.Notes = license.Notes;

        await _context.SaveChangesAsync();
        return existing;
    }

    public async Task DeleteAsync(int id)
    {
        var license = await _context.Licenses.FindAsync(id)
            ?? throw new KeyNotFoundException($"License with ID {id} not found.");

        _context.Licenses.Remove(license);
        await _context.SaveChangesAsync();
    }

    public async Task<string?> GetKeyAsync(int id)
    {
        var license = await _context.Licenses.FindAsync(id);
        return license?.LicenseKey;
    }
}
