using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using tp1.Models;
using tp1.Services;

namespace tp1.Controllers;

/// <summary>
/// II.5 – Scénario complet : un utilisateur connecté loue un film.
/// Toutes les actions exigent un utilisateur authentifié.
/// </summary>
[Route("Rental")]
[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentals;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentals, UserManager<ApplicationUser> userManager)
    {
        _rentals = rentals;
        _userManager = userManager;
    }

    // POST /Rental/Louer/5
    [HttpPost("Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        var userId = _userManager.GetUserId(User)!;   // utilisateur courant (lu dans le cookie)

        var result = await _rentals.RentAsync(movieId, userId);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(MesLocations));
    }

    // GET /Rental/MesLocations : uniquement les locations de l'utilisateur courant
    [HttpGet("MesLocations")]
    public async Task<IActionResult> MesLocations()
        => View(await _rentals.GetMyRentalsAsync(_userManager.GetUserId(User)!));

    // GET /Rental/Details/3 (Q11) : le service vérifie que la location appartient à l'utilisateur
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var rental = await _rentals.GetRentalDetailsAsync(id, _userManager.GetUserId(User)!, User.IsInRole(Roles.Admin));
        return rental is null ? NotFound() : View(rental);
    }
}
