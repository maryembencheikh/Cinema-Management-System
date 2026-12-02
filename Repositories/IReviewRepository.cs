using tp1.Models;

namespace tp1.Repositories;

public record RatingSummary(double Average, int Count);

/// <summary>
/// Accès aux avis stockés dans MongoDB.
/// N'hérite PAS de IGenericRepository&lt;T&gt; (Q3) : ce contrat est pensé pour EF Core
/// (IQueryable, Update/Remove sur des entités suivies, SaveChanges par l'Unit of Work),
/// ce qui n'existe pas avec le driver MongoDB.
/// </summary>
public interface IReviewRepository
{
    Task EnsureIndexesAsync(CancellationToken ct = default);
    Task<List<Review>> GetByMovieAsync(int movieId, CancellationToken ct = default);
    Task AddAsync(Review review, CancellationToken ct = default);
    Task<RatingSummary?> GetRatingSummaryAsync(int movieId, CancellationToken ct = default);
}
