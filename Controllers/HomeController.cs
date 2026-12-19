using Microsoft.AspNetCore.Mvc;
using WebKeeper.Models;

namespace WebKeeper.Controllers;

public class HomeController : Controller
{
    // GET /  -> Views/Home/Index.cshtml
    public IActionResult Index()
    {
        // TODO: заменить на реальные данные из БД
        var vm = new DashboardViewModel { Domains = FakeData.Domains() };
        return View(vm);
    }

    // POST /Home/Create  <- форма «Сохранить страницу»
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Create(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            TempData["Error"] = "Это не похоже на адрес страницы. Начните с http:// или https://.";
            return RedirectToAction(nameof(Index));
        }

        // TODO: здесь вызвать ваш ParserManager (лучше в фоне, а не ждать ответа)
        TempData["Ok"] = $"Страница {uri.Host} поставлена в очередь на сохранение.";
        return RedirectToAction(nameof(Index)); // после POST всегда редирект, а не View()
    }
}

