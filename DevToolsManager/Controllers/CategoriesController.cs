using Microsoft.AspNetCore.Mvc;
using DevToolsManager.Services;

namespace DevToolsManager.Controllers;

[Route("categories")]
public class CategoriesController : Controller
{
    private readonly IProductService _productService;

    public CategoriesController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet("list-json")]
    public async Task<IActionResult> ListJson()
    {
        var categories = await _productService.GetCategoriesAsync();
        return Json(categories);
    }
}
