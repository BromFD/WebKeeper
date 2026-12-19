using Microsoft.AspNetCore.Mvc;
using WebKeeper.Models;

namespace WebKeeper.Controllers;

public class DomainsController : Controller
{
    // GET /Domains/Details/habr.com  -> Views/Domains/Details.cshtml
    // «habr.com» из адреса попадает в параметр id (так устроен маршрут по умолчанию)
    public IActionResult Details(string id)
    {
        // TODO: достать домен и его снимки из БД; если нет — NotFound()
        if (!FakeData.Domains().Any(d => d.Name == id)) return NotFound();
        return View(FakeData.Details(id));
    }
}
