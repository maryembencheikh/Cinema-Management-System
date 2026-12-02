using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp1.Models;
using tp1.Services;

namespace tp1.Controllers;

/// <summary>Création et suppression réservées à l'Admin ; la liste reste publique.</summary>
[Route("Genre")]
[Authorize(Roles = Roles.Admin)]
public class GenreController : Controller
{
    private readonly IGenreService _genres;

    public GenreController(IGenreService genres) => _genres = genres;

    [AllowAnonymous]
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index() => View(await _genres.GetListAsync());

    [HttpGet("Create")]
    public IActionResult Create() => View();

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (!string.IsNullOrWhiteSpace(genre.Name) && await _genres.NameExistsAsync(genre.Name))
            ModelState.AddModelError(nameof(Genre.Name), "Ce genre existe déjà.");

        if (!ModelState.IsValid) return View(genre);

        await _genres.CreateAsync(genre);
        TempData["Success"] = $"Le genre « {genre.Name} » a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    // Un genre ne peut être supprimé que s'il ne contient aucun film (CanDeleteGenreAsync, requête n°8).
    [HttpPost("Delete/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await _genres.DeleteAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
