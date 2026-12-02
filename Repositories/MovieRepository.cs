using Microsoft.EntityFrameworkCore;
using tp1.Data;
using tp1.Models;

namespace tp1.Repositories;

public class MovieRepository : GenericRepository<Movie>, IMovieRepository
{
    public MovieRepository(CatalogDbContext db) : base(db) { }

    public Task<List<Movie>> GetByGenreAsync(Guid genreId, CancellationToken ct = default)
        => Set.AsNoTracking()
              .Include(m => m.Genre)
              .Where(m => m.GenreId == genreId)
              .ToListAsync(ct);

    public Task<List<Movie>> GetAvailableAsync(CancellationToken ct = default)
        => Set.AsNoTracking()
              .Include(m => m.Genre)
              .Where(m => m.IsAvailable)
              .ToListAsync(ct);

    public Task<Movie?> GetWithGenreAsync(int id, CancellationToken ct = default)
        => Set.AsNoTracking()
              .Include(m => m.Genre)
              .FirstOrDefaultAsync(m => m.Id == id, ct);

    public Task<int> TryReserveAsync(int movieId, CancellationToken ct = default)
        => Set.Where(m => m.Id == movieId && m.IsAvailable)
              .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false), ct);

    public Task<int> SetAvailableAsync(int movieId, CancellationToken ct = default)
        => Set.Where(m => m.Id == movieId)
              .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true), ct);
}
