using Microsoft.AspNetCore.Mvc;
using DevToolsManager.Services;

namespace DevToolsManager.Controllers;

[Route("history")]
public class HistoryController : Controller
{
    private readonly ILogService _logService;

    public HistoryController(ILogService logService)
    {
        _logService = logService;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int page = 1)
    {
        ViewData["Title"] = "History";
        const int pageSize = 20;
        var (logs, totalCount) = await _logService.GetLogsAsync(page, pageSize);

        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / pageSize);
        ViewBag.TotalCount = totalCount;

        return View(logs);
    }

    [HttpPost("clear")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Clear()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (role != "Admin")
        {
            return Forbid();
        }

        await _logService.ClearLogsAsync();
        TempData["SuccessMessage"] = "History cleared";
        return RedirectToAction(nameof(Index));
    }
}
