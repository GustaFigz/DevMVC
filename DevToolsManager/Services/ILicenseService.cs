using DevToolsManager.Models;

namespace DevToolsManager.Services;

public interface ILicenseService
{
    Task<IEnumerable<License>> GetAllAsync();
    Task<License?> GetByIdAsync(int id);
    Task<License> CreateAsync(License license);
    Task<License> UpdateAsync(License license);
    Task DeleteAsync(int id);
    Task<string?> GetKeyAsync(int id);
}
