using tp1.Models;
using tp1.ViewModels;

namespace tp1.Services;

public record ServiceResult(bool Success, string Message)
{
    public static ServiceResult Ok(string message) => new(true, message);
    public static ServiceResult Fail(string message) => new(false, message);
}

public interface IMovieService
{
    // ----- Page /Movie : recherche + tri + pagination -----
    Task<PagedResult<MovieListItemVm>> GetPagedAsync(string? keyword, Guid? genreId, bool onlyAvailable,
        string? sortOrder, int page, int pageSize, CancellationToken ct = default);

    // ----- I.4 Services et LINQ -----
    Task<List<Movie>> GetByGenreNameAsync(string genreName, CancellationToken ct = default);        // 1
    Task<List<Movie>> GetAllSortedByNameThenGenreAsync(CancellationToken ct = default);             // 2
    Task<List<Movie>> GetByGenreIdAsync(Guid genreId, CancellationToken ct = default);              // 3
    Task<PagedResult<MovieListItemVm>> GetAvailableByGenrePagedAsync(Guid genreId, string? sortOrder,
        int page, int pageSize, CancellationToken ct = default);                                     // 4
    string GetAvailableByGenrePagedSql(Guid genreId, string? sortOrder, int page, int pageSize);   // 4 : SQL généré
    Task<(List<MovieListItemVm> Items, string Sql)> GetAvailableByGenrePagedTooEarlyAsync(Guid genreId,
        string? sortOrder, int page, int pageSize, CancellationToken ct = default);                 // 4 : ToList() trop tôt

    // ----- I.5 Requêtes LINQ avancées -----
    Task<List<MovieListItemVm>> GetMovieListAsync(CancellationToken ct = default);                  // 5
    Task<List<GenreCountVm>> GetMovieCountByGenreAsync(CancellationToken ct = default);             // 6
    Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable,
        CancellationToken ct = default);                                                             // 7

    // ----- CRUD et détails -----
    Task<Movie?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<MovieDetailsViewModel?> GetDetailsAsync(int id, CancellationToken ct = default);
    Task<bool> AddReviewAsync(int movieId, ReviewInputModel input, CancellationToken ct = default);
    Task CreateAsync(Movie movie, CancellationToken ct = default);
    Task<ServiceResult> UpdateAsync(Movie movie, CancellationToken ct = default);
    Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default);
}
