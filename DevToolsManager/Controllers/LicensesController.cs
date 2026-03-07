using DevToolsManager.Models;
using DevToolsManager.Services;
using DevToolsManager.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace DevToolsManager.Controllers;

[Route("licenses")]
public class LicensesController : Controller
{
    private readonly ILicenseService _licenseService;
    private readonly ILogService _logService;

    public LicensesController(ILicenseService licenseService, ILogService logService)
    {
        _licenseService = licenseService;
        _logService = logService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, string? statusFilter, string? assignmentFilter)
    {
        ViewData["Title"] = "Licenses";

        var allLicenses = (await _licenseService.GetAllAsync()).ToList();
        IEnumerable<License> query = allLicenses;

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(license =>
                license.SoftwareName.ToLowerInvariant().Contains(term) ||
                (!string.IsNullOrWhiteSpace(license.AssignedTo) && license.AssignedTo.ToLowerInvariant().Contains(term)) ||
                (!string.IsNullOrWhiteSpace(license.Version) && license.Version.ToLowerInvariant().Contains(term)) ||
                license.LicenseKey.ToLowerInvariant().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(statusFilter))
        {
            query = statusFilter.ToLowerInvariant() switch
            {
                "expired" => query.Where(license => license.IsExpired),
                "expiring" => query.Where(license => !license.IsExpired && license.IsExpiringSoon),
                "perpetual" => query.Where(license => !license.ExpiryDate.HasValue),
                "active" => query.Where(license => !license.IsExpired && !license.IsExpiringSoon && license.Status == LicenseStatus.Active),
                _ => query
            };
        }

        if (!string.IsNullOrWhiteSpace(assignmentFilter))
        {
            query = assignmentFilter.ToLowerInvariant() switch
            {
                "assigned" => query.Where(license => !string.IsNullOrWhiteSpace(license.AssignedTo)),
                "unassigned" => query.Where(license => string.IsNullOrWhiteSpace(license.AssignedTo)),
                _ => query
            };
        }

        var activeFilterCount = 0;
        activeFilterCount += string.IsNullOrWhiteSpace(search) ? 0 : 1;
        activeFilterCount += string.IsNullOrWhiteSpace(statusFilter) ? 0 : 1;
        activeFilterCount += string.IsNullOrWhiteSpace(assignmentFilter) ? 0 : 1;

        var filteredLicenses = query.ToList();
        var viewModel = new LicenseListViewModel
        {
            Licenses = filteredLicenses,
            SearchTerm = search ?? string.Empty,
            StatusFilter = statusFilter ?? string.Empty,
            AssignmentFilter = assignmentFilter ?? string.Empty,
            ActiveFilterCount = activeFilterCount,
            TotalLicenseCount = allLicenses.Count,
            TotalExpiredCount = allLicenses.Count(license => license.IsExpired),
            TotalExpiringCount = allLicenses.Count(license => !license.IsExpired && license.IsExpiringSoon),
            TotalPerpetualCount = allLicenses.Count(license => !license.ExpiryDate.HasValue),
            TotalAssignedCount = allLicenses.Count(license => !string.IsNullOrWhiteSpace(license.AssignedTo)),
            TotalUnassignedCount = allLicenses.Count(license => string.IsNullOrWhiteSpace(license.AssignedTo)),
            TotalHealthyActiveCount = allLicenses.Count(license => !license.IsExpired && !license.IsExpiringSoon && license.Status == LicenseStatus.Active)
        };

        return View(viewModel);
    }

    [HttpGet("create")]
    public IActionResult Create()
    {
        ViewData["Title"] = "Add License";
        return View(new LicenseFormViewModel());
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LicenseFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var license = new License
        {
            SoftwareName = model.SoftwareName,
            LicenseKey = model.LicenseKey,
            AssignedTo = model.AssignedTo,
            Version = model.Version,
            Status = model.Status,
            ExpiryDate = model.ExpiryDate,
            Notes = model.Notes
        };

        await _licenseService.CreateAsync(license);
        var username = HttpContext.Session.GetString("Username");
        await _logService.LogAsync("add", "License", license.SoftwareName, null, username);

        TempData["SuccessMessage"] = $"License '{license.SoftwareName}' created successfully";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("edit/{id}")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewData["Title"] = "Edit License";
        var license = await _licenseService.GetByIdAsync(id);
        if (license == null) return NotFound();

        var viewModel = new LicenseFormViewModel
        {
            Id = license.Id,
            SoftwareName = license.SoftwareName,
            LicenseKey = license.LicenseKey,
            AssignedTo = license.AssignedTo,
            Version = license.Version,
            Status = license.Status,
            ExpiryDate = license.ExpiryDate,
            Notes = license.Notes
        };

        return View(viewModel);
    }

    [HttpPost("edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LicenseFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var license = await _licenseService.GetByIdAsync(id);
        if (license == null) return NotFound();

        license.SoftwareName = model.SoftwareName;
        license.LicenseKey = model.LicenseKey;
        license.AssignedTo = model.AssignedTo;
        license.Version = model.Version;
        license.Status = model.Status;
        license.ExpiryDate = model.ExpiryDate;
        license.Notes = model.Notes;

        await _licenseService.UpdateAsync(license);
        var username = HttpContext.Session.GetString("Username");
        await _logService.LogAsync("edit", "License", license.SoftwareName, null, username);

        TempData["SuccessMessage"] = $"License '{license.SoftwareName}' updated successfully";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("delete/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var license = await _licenseService.GetByIdAsync(id);
        if (license == null) return NotFound();

        var name = license.SoftwareName;
        await _licenseService.DeleteAsync(id);
        var username = HttpContext.Session.GetString("Username");
        await _logService.LogAsync("delete", "License", name, null, username);

        TempData["SuccessMessage"] = $"License '{name}' deleted";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("get-key/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GetKey(int id)
    {
        var key = await _licenseService.GetKeyAsync(id);
        if (key == null) return NotFound();
        return Json(new { key });
    }
}
