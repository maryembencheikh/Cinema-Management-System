using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using tp1.Models;
using tp1.Services;
using tp1.ViewModels;

namespace tp1.Controllers;

/// <summary>
/// Contrôleur des films, routé PAR ATTRIBUTS (TP1 Q4).
/// TP4 : il ne dépend que de services (Controller -> Service -> Repository -> DbContext).
/// Autorisation (II.4) : [Authorize] par défaut, liste et détails anonymes, gestion réservée à l'Admin.
/// </summary>
[Route("Movie")]
[Authorize]
public class MovieController : Controller
{
    private const int DefaultPageSize = 5;

    private readonly IMovieService _movies;
    private readonly IGenreService _genres;
    private readonly ICustomerService _customers;
    private readonly IRentalService _rentals;

    public MovieController(IMovieService movies, IGenreService genres, ICustomerService customers, IRentalService rentals)
    {
        _movies = movies;
        _genres = genres;
        _customers = customers;
        _rentals = rentals;
    }

    // =====================================================================
    // INDEX : recherche + tri + pagination  –  GET /Movie
    // =====================================================================
    [AllowAnonymous]
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string? keyword, Guid? genreId, bool onlyAvailable,
        string? sortOrder, int page = 1, int pageSize = DefaultPageSize)
    {
        var vm = new MovieIndexViewModel
        {
            Result = await _movies.GetPagedAsync(keyword, genreId, onlyAvailable, sortOrder, page, pageSize),
            Keyword = keyword,
            GenreId = genreId,
            OnlyAvailable = onlyAvailable,
            SortOrder = sortOrder,
            Genres = (await _genres.GetAllAsync())
                .Select(g => new SelectListItem(g.Name, g.Id.ToString(), g.Id == genreId))
                .ToList()
        };
        return View(vm);
    }

    // =====================================================================
    // BY RELEASE (TP1 Q1-Q3) – GET /Movie/released/2020/03 ou /Movie/released/2020
    // =====================================================================
    [AllowAnonymous]
    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int year, int? month)
        => month.HasValue
            ? Content($"Films sortis en {month:00}/{year}")
            : Content($"Films sortis en {year}");

    // =====================================================================
    // DETAILS : film (SQL Server) + avis et note moyenne (MongoDB)
    // =====================================================================
    [AllowAnonymous]
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var vm = await _movies.GetDetailsAsync(id);
        if (vm is null) return NotFound();

        if (User.Identity?.IsAuthenticated == true)
            vm.NewReview.Author = User.Identity.Name ?? string.Empty;

        await LoadCustomersAsync(vm);
        return View(vm);
    }

    // POST /Movie/Details/5/Review  –  formulaire « Donner un avis » (utilisateur connecté : [Authorize] du contrôleur)
    [HttpPost("Details/{id:int}/Review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, [Bind(Prefix = "NewReview")] ReviewInputModel input)
    {
        if (!ModelState.IsValid)
        {
            var vm = await _movies.GetDetailsAsync(id);
            if (vm is null) return NotFound();
            vm.NewReview = input;
            await LoadCustomersAsync(vm);
            return View(nameof(Details), vm);
        }

        if (!await _movies.ExistsAsync(id)) return NotFound();

        if (await _movies.AddReviewAsync(id, input))
            TempData["Success"] = "Merci pour votre avis !";
        else
            TempData["Error"] = "Le service d'avis (MongoDB) est indisponible, votre avis n'a pas été enregistré.";

        return RedirectToAction(nameof(Details), new { id });
    }

    // =====================================================================
    // RENT (TP3 §4.2)
    // =====================================================================
    [HttpPost("Rent/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentals.RentAsync(id, customerId);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // =====================================================================
    // CREATE
    // =====================================================================
    [Authorize(Roles = Roles.Admin)]
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View(new Movie());
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
    {
        await ValidateGenreAsync(movie.GenreId);

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        await _movies.CreateAsync(movie);
        TempData["Success"] = $"Le film « {movie.Name} » a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // EDIT
    // =====================================================================
    [Authorize(Roles = Roles.Admin)]
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        if (movie is null) return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("Edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId,IsAvailable")] Movie movie)
    {
        if (id != movie.Id) return BadRequest();

        await ValidateGenreAsync(movie.GenreId);

        if (!ModelState.IsValid)
        {
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        var result = await _movies.UpdateAsync(movie);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // DELETE : confirmation (GET) puis suppression (POST)
    // =====================================================================
    [Authorize(Roles = Roles.Admin)]
    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _movies.GetByIdAsync(id);
        return movie is null ? NotFound() : View(movie);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _movies.DeleteAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // TP1 Q5 – GET /Movie/MovieCustomers/1
    // =====================================================================
    [Authorize(Roles = Roles.Admin)]
    [HttpGet("MovieCustomers/{id:int}")]
    public async Task<IActionResult> MovieCustomers(int id)
    {
        var vm = await _rentals.GetMovieWithCustomersAsync(id);
        return vm is null ? NotFound() : View(vm);
    }

    // =====================================================================
    // TP1 Q6 – GET /Movie/CustomerDetails/1
    // =====================================================================
    [Authorize(Roles = Roles.Admin)]
    [HttpGet("CustomerDetails/{id:int}")]
    public async Task<IActionResult> CustomerDetails(int id)
    {
        var customer = await _customers.GetByIdAsync(id);
        return Content(customer is null ? "Client introuvable" : customer.Name);
    }

    // =====================================================================
    // Méthodes utilitaires
    // =====================================================================
    private async Task LoadCustomersAsync(MovieDetailsViewModel vm)
        => vm.Customers = (await _customers.GetAllAsync())
            .Select(c => new SelectListItem(c.Name, c.Id.ToString()))
            .ToList();

    private async Task LoadGenresAsync(Guid? selected = null)
        => ViewBag.Genres = new SelectList(await _genres.GetAllAsync(), nameof(Genre.Id), nameof(Genre.Name), selected);

    private async Task ValidateGenreAsync(Guid genreId)
    {
        // Si la liaison a déjà échoué (champ vide), on remplace l'erreur technique par un message clair.
        if (ModelState.TryGetValue(nameof(Movie.GenreId), out var entry) && entry.Errors.Count > 0)
        {
            entry.Errors.Clear();
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");
            return;
        }

        if (genreId == Guid.Empty || !await _genres.ExistsAsync(genreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre valide.");
    }
}
