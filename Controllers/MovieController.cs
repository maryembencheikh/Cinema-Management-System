using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using tp1.Data;
using tp1.Models;
using tp1.Services;
using tp1.ViewModels;

namespace tp1.Controllers;

/// <summary>
/// Contrôleur des films, routé PAR ATTRIBUTS (TP1 Q4) : toutes les URL sont déclarées ici,
/// sous le préfixe /Movie. Nécessite app.MapControllers() dans Program.cs.
/// </summary>
[Route("Movie")]
public class MovieController : Controller
{
    private const int DefaultPageSize = 5;

    private readonly ApplicationDbContext _db;        // catalogue (CinemaDb)
    private readonly RentalDbContext _rentalDb;       // location (RentalDb)
    private readonly RentalService _rentalService;
    private readonly ReviewService _reviewService;    // MongoDB
    private readonly ILogger<MovieController> _logger;

    public MovieController(
        ApplicationDbContext db,
        RentalDbContext rentalDb,
        RentalService rentalService,
        ReviewService reviewService,
        ILogger<MovieController> logger)
    {
        _db = db;
        _rentalDb = rentalDb;
        _rentalService = rentalService;
        _reviewService = reviewService;
        _logger = logger;
    }

    // =====================================================================
    // INDEX : liste triée et paginée (TP2 §3)  –  GET /Movie, /Movie/Index
    // =====================================================================
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = DefaultPageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);

        IQueryable<Movie> query = _db.Movies
            .AsNoTracking()
            .Include(m => m.Genre); // pour afficher le NOM du genre (et non son Guid)

        query = sortOrder switch
        {
            "id_desc" => query.OrderByDescending(m => m.Id),
            "name" => query.OrderBy(m => m.Name),
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Id)
        };

        var total = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var vm = new MovieIndexViewModel
        {
            Movies = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(),
            SortOrder = sortOrder,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
        return View(vm);
    }

    // =====================================================================
    // BY RELEASE (TP1 Q1-Q3) – GET /Movie/released/2020/03 ou /Movie/released/2020
    // year : entier de 4 chiffres ; month : optionnel ("?"), entier entre 1 et 12
    // =====================================================================
    [HttpGet("released/{year:int:length(4)}/{month:int:range(1,12)?}")]
    public IActionResult ByRelease(int year, int? month)
        => month.HasValue
            ? Content($"Films sortis en {month:00}/{year}")
            : Content($"Films sortis en {year}");

    // =====================================================================
    // DETAILS : film (SQL Server) + avis et note moyenne (MongoDB)
    // =====================================================================
    [HttpGet("Details/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var vm = await BuildDetailsViewModelAsync(id, new ReviewInputModel());
        return vm is null ? NotFound() : View(vm);
    }

    // POST /Movie/Details/5/Review  –  formulaire « Donner un avis »
    [HttpPost("Details/{id:int}/Review")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, [Bind(Prefix = "NewReview")] ReviewInputModel input)
    {
        if (!await _db.Movies.AnyAsync(m => m.Id == id))
            return NotFound();

        if (!ModelState.IsValid)
        {
            var vm = await BuildDetailsViewModelAsync(id, input);
            return View(nameof(Details), vm);
        }

        try
        {
            await _reviewService.InsertAsync(new Review
            {
                MovieId = id,
                Author = input.Author.Trim(),
                Rating = input.Rating,
                Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
                Tags = ParseTags(input.Tags),
                Spoiler = input.Spoiler,
                Language = string.IsNullOrWhiteSpace(input.Language) ? null : input.Language.Trim()
            });
            TempData["Success"] = "Merci pour votre avis !";
        }
        catch (Exception ex) when (ex is MongoDB.Driver.MongoException or TimeoutException)
        {
            _logger.LogWarning(ex, "Impossible d'enregistrer l'avis dans MongoDB.");
            TempData["Error"] = "Le service d'avis (MongoDB) est indisponible, votre avis n'a pas été enregistré.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // =====================================================================
    // RENT (TP3 §4.2) – opération sur deux bases via RentalService
    // =====================================================================
    [HttpPost("Rent/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int id, int customerId)
    {
        var result = await _rentalService.RentAsync(id, customerId);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    // =====================================================================
    // CREATE (TP2 §2 / TP3 §4.1)
    // =====================================================================
    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await LoadGenresAsync();
        return View(new Movie());
    }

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

        movie.IsAvailable = true; // jamais saisi par l'utilisateur
        _db.Movies.Add(movie);
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Le film « {movie.Name} » a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // EDIT (GET + POST)
    // =====================================================================
    [HttpGet("Edit/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is null) return NotFound();

        await LoadGenresAsync(movie.GenreId);
        return View(movie);
    }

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

        _db.Movies.Update(movie);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // le film a été supprimé entre l'affichage du formulaire et l'envoi
            if (!await _db.Movies.AnyAsync(m => m.Id == id)) return NotFound();
            throw;
        }

        TempData["Success"] = $"Le film « {movie.Name} » a été modifié.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // DELETE : confirmation (GET) puis suppression (POST)
    // =====================================================================
    [HttpGet("Delete/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _db.Movies.AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);

        return movie is null ? NotFound() : View(movie);
    }

    [HttpPost("Delete/{id:int}")]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var movie = await _db.Movies.FindAsync(id);
        if (movie is not null)
        {
            _db.Movies.Remove(movie);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Le film « {movie.Name} » a été supprimé.";
        }
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    // TP1 Q5 – ViewModel : un film + les clients qui l'ont loué
    // GET /Movie/MovieCustomers/1
    // =====================================================================
    [HttpGet("MovieCustomers/{id:int}")]
    public async Task<IActionResult> MovieCustomers(int id)
    {
        var movie = await _db.Movies.AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return NotFound();

        // Les locations sont dans une AUTRE base : on compose les deux requêtes en mémoire.
        var customers = await _rentalDb.Rentals.AsNoTracking()
            .Where(r => r.MovieId == id)
            .Select(r => r.Customer!)
            .Distinct()
            .OrderBy(c => c.Name)
            .ToListAsync();

        return View(new MovieCustomerViewModel { Movie = movie, Customers = customers });
    }

    // =====================================================================
    // TP1 Q6 – GET /Movie/CustomerDetails/1
    // =====================================================================
    [HttpGet("CustomerDetails/{id:int}")]
    public async Task<IActionResult> CustomerDetails(int id)
    {
        var customer = await _rentalDb.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        return Content(customer is null ? "Client introuvable" : customer.Name);
    }

    // =====================================================================
    // Méthodes utilitaires
    // =====================================================================
    private async Task<MovieDetailsViewModel?> BuildDetailsViewModelAsync(int id, ReviewInputModel newReview)
    {
        // 1. SQL Server – catalogue
        var movie = await _db.Movies.AsNoTracking()
            .Include(m => m.Genre)
            .FirstOrDefaultAsync(m => m.Id == id);
        if (movie is null) return null;

        var vm = new MovieDetailsViewModel { Movie = movie, NewReview = newReview };

        // 2. SQL Server – location (clients pour le bouton « Louer »)
        vm.Customers = await _rentalDb.Customers.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();

        // 3. MongoDB – avis + note moyenne (la page reste utilisable si MongoDB est arrêté)
        try
        {
            vm.Reviews = await _reviewService.GetByMovieAsync(id);
            vm.Rating = await _reviewService.GetRatingSummaryAsync(id);
        }
        catch (Exception ex) when (ex is MongoDB.Driver.MongoException or TimeoutException)
        {
            _logger.LogWarning(ex, "MongoDB indisponible : avis non chargés.");
            vm.ReviewsAvailable = false;
        }

        return vm;
    }

    private async Task LoadGenresAsync(Guid? selected = null)
    {
        var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
        ViewBag.Genres = new SelectList(genres, nameof(Genre.Id), nameof(Genre.Name), selected);
    }

    private async Task ValidateGenreAsync(Guid genreId)
    {
        // Si la liaison a déjà échoué (champ vide), on remplace l'erreur technique par un message clair.
        if (ModelState.TryGetValue(nameof(Movie.GenreId), out var entry) && entry.Errors.Count > 0)
        {
            entry.Errors.Clear();
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");
            return;
        }

        if (genreId == Guid.Empty || !await _db.Genres.AnyAsync(g => g.Id == genreId))
            ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre valide.");
    }

    private static List<string>? ParseTags(string? tags)
    {
        if (string.IsNullOrWhiteSpace(tags)) return null;
        var list = tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                       .Select(t => t.ToLowerInvariant())
                       .Distinct()
                       .ToList();
        return list.Count == 0 ? null : list;
    }
}
