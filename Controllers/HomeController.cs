using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using tp1.Models;

namespace tp1.Controllers;

// Routé de façon CONVENTIONNELLE ({controller=Home}/{action=Index}/{id?}) : aucun attribut [Route].
public class HomeController : Controller
{
    public IActionResult Index() => View();

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
