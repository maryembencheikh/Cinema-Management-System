using tp1.Models;

namespace tp1.ViewModels;

/// <summary>Page « Requêtes LINQ » : paramètres saisis + résultat de chaque requête du TP4 (I.4 et I.5).</summary>
public class LinqDemoViewModel
{
    // ---------- Paramètres ----------
    public List<Genre> Genres { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();

    public Guid GenreId { get; set; }
    public string GenreName { get; set; } = string.Empty;
    public string? Keyword { get; set; }
    public bool OnlyAvailable { get; set; }
    public string? SortOrder { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 2;
    public int? CustomerId { get; set; }
    public int N { get; set; } = 3;
    public int Top { get; set; } = 5;

    // ---------- I.4 ----------
    public List<Movie> ByGenreName { get; set; } = new();                 // 1
    public List<Movie> AllSorted { get; set; } = new();                   // 2
    public List<Movie> ByGenreId { get; set; } = new();                   // 3
    public PagedResult<MovieListItemVm> AvailablePaged { get; set; } = new(); // 4
    public string AvailablePagedSql { get; set; } = string.Empty;
    public List<MovieListItemVm> TooEarlyItems { get; set; } = new();
    public string TooEarlySql { get; set; } = string.Empty;

    // ---------- I.5 ----------
    public List<MovieListItemVm> MovieList { get; set; } = new();        // 5
    public List<GenreCountVm> CountByGenre { get; set; } = new();        // 6
    public List<MovieListItemVm> SearchResults { get; set; } = new();    // 7
    public List<(Genre Genre, bool CanDelete)> CanDeleteGenres { get; set; } = new(); // 8
    public List<RentalHistoryItemVm> LastRentals { get; set; } = new();  // 9
    public List<MostRentedMovieVm> MostRented { get; set; } = new();     // 10
    public List<MovieListItemVm> NeverRented { get; set; } = new();      // 11
    public double AverageRentalsPerCustomer { get; set; }                // 12
}
