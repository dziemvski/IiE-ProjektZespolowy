using Microsoft.AspNetCore.Mvc;

namespace PodrozeMaleIDuze.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        ViewData["Tytul"] = "Podróże Małe i Duże";
        ViewData["Opis"] = "Odkrywaj miejsca, które warto zobaczyć.";
        return View();
    }

    public IActionResult Kontakt()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // GET /Home/StatusCode/{code}
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [ActionName("StatusCode")]
    [Route("Home/StatusCode/{code:int}")]
    public IActionResult StatusCodePage(int code)
    {
        if (code is < 400 or > 599)
            return NotFound();

        Response.StatusCode = code;

        ViewData["Code"] = code;
        return View("StatusCode");
    }
}