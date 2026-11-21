using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tp1.Data;
using tp1.Models;

namespace tp1.Controllers;

[Route("Genre")]
public class GenreController : Controller
{
    private readonly ApplicationDbContext _db;

    // Injection explicite du contexte (TP2 §II)
    public GenreController(ApplicationDbContext db) => _db = db;

    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index()
        => View(await _db.Genres.AsNoTracking()
                                .Include(g => g.Movies)
                                .OrderBy(g => g.Name)
                                .ToListAsync());

    [HttpGet("Create")]
    public IActionResult Create() => View();

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name")] Genre genre)
    {
        if (await _db.Genres.AnyAsync(g => g.Name == genre.Name))
            ModelState.AddModelError(nameof(Genre.Name), "Ce genre existe déjà.");

        if (!ModelState.IsValid) return View(genre);

        _db.Genres.Add(genre);          // le Guid est généré par EF Core à l'ajout
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Le genre « {genre.Name} » a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    // Démonstration de DeleteBehavior.Restrict : un genre qui contient des films ne peut pas être supprimé.
    [HttpPost("Delete/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var genre = await _db.Genres.FindAsync(id);
        if (genre is null) return NotFound();

        _db.Genres.Remove(genre);
        try
        {
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Le genre « {genre.Name} » a été supprimé.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = $"Impossible de supprimer « {genre.Name} » : des films y sont encore rattachés (DeleteBehavior.Restrict).";
        }
        return RedirectToAction(nameof(Index));
    }
}
