using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using tp1.Models;
using tp1.Services;
using tp1.ViewModels;

namespace tp1.Controllers;

/// <summary>
/// Page de démonstration des requêtes LINQ du TP4 (I.4 et I.5) : GET /Linq
/// Le contrôleur ne fait qu'appeler les services et remplir le ViewModel.
/// </summary>
[Route("Linq")]
[Authorize(Roles = Roles.Admin)]
public class LinqController : Controller
{
    private readonly IMovieService _movies;
    private readonly IGenreService _genres;
    private readonly ICustomerService _customers;
    private readonly IRentalService _rentals;

    public LinqController(IMovieService movies, IGenreService genres, ICustomerService customers, IRentalService rentals)
    {
        _movies = movies;
        _genres = genres;
        _customers = customers;
        _rentals = rentals;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(Guid? genreId, string? genreName, string? keyword, bool onlyAvailable,
        string? sortOrder, int page = 1, int pageSize = 2, int? customerId = null, int n = 3, int top = 5)
    {
        var genres = await _genres.GetAllAsync();
        var customers = await _customers.GetAllAsync();
        pageSize = Math.Clamp(pageSize, 1, 50);
        n = Math.Clamp(n, 1, 50);
        top = Math.Clamp(top, 1, 50);

        // Genre par défaut : celui qui contient le plus de films (pour que la pagination soit visible)
        var counts = await _movies.GetMovieCountByGenreAsync();
        var selectedGenre = genreId ?? counts.FirstOrDefault()?.GenreId ?? Guid.Empty;
        var selectedName = genreName ?? genres.FirstOrDefault(g => g.Id == selectedGenre)?.Name ?? string.Empty;
        var selectedCustomer = customerId ?? customers.FirstOrDefault()?.Id;

        var vm = new LinqDemoViewModel
        {
            Genres = genres,
            Customers = customers,
            GenreId = selectedGenre,
            GenreName = selectedName,
            Keyword = keyword,
            OnlyAvailable = onlyAvailable,
            SortOrder = sortOrder,
            Page = page,
            PageSize = pageSize,
            CustomerId = selectedCustomer,
            N = n,
            Top = top,

            // I.4
            ByGenreName = await _movies.GetByGenreNameAsync(selectedName),
            AllSorted = await _movies.GetAllSortedByNameThenGenreAsync(),
            ByGenreId = await _movies.GetByGenreIdAsync(selectedGenre),
            AvailablePaged = await _movies.GetAvailableByGenrePagedAsync(selectedGenre, sortOrder, page, pageSize),
            AvailablePagedSql = _movies.GetAvailableByGenrePagedSql(selectedGenre, sortOrder, page, pageSize),

            // I.5
            MovieList = await _movies.GetMovieListAsync(),
            CountByGenre = counts,
            SearchResults = await _movies.SearchAsync(keyword, genreId, onlyAvailable),
            MostRented = await _rentals.GetMostRentedMoviesAsync(top),
            NeverRented = await _rentals.GetNeverRentedMoviesAsync(),
            AverageRentalsPerCustomer = await _rentals.GetAverageRentalsPerCustomerAsync()
        };

        (vm.TooEarlyItems, vm.TooEarlySql) =
            await _movies.GetAvailableByGenrePagedTooEarlyAsync(selectedGenre, sortOrder, page, pageSize);

        foreach (var genre in genres)
            vm.CanDeleteGenres.Add((genre, await _genres.CanDeleteGenreAsync(genre.Id)));

        if (selectedCustomer.HasValue)
            vm.LastRentals = await _rentals.GetLastRentalsAsync(selectedCustomer.Value, n);

        return View(vm);
    }
}
