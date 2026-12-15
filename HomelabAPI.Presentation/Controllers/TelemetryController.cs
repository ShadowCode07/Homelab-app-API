using Microsoft.AspNetCore.Mvc;

namespace HomelabAPI.Controllers;

public class TelemetryController : Controller
{
    // GET
    public IActionResult Index()
    {
        return View();
    }
}