using VogueVaultPOE.Services;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

public class HomeController : Controller
{
    private readonly TableService _tableService;

    public HomeController(TableService tableService)
    {
        _tableService = tableService;
    }

    public async Task<IActionResult> Index()
    {
        var products = await _tableService.GetProductsAsync();
        return View(products);
    }
}
