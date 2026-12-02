using Microsoft.Extensions.Options;
using MongoDB.Driver;
using tp1.Models;
using tp1.Settings;

namespace tp1.Repositories;

/// <summary>
/// Avis clients dans MongoDB. Enregistré en singleton : IMongoCollection est thread-safe
/// (contrairement à un DbContext). Chaque méthode est une opération explicite et immédiate :
/// pas de suivi des modifications, pas de SaveChanges.
/// </summary>
public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewRepository(IMongoClient client, IOptions<MongoDbSettings> options)
    {
        var settings = options.Value;
        _reviews = client.GetDatabase(settings.DatabaseName)
                         .GetCollection<Review>(settings.ReviewsCollection);
    }

    /// <summary>Pas de migration en MongoDB : on crée seulement un index sur movieId (idempotent).</summary>
    public Task EnsureIndexesAsync(CancellationToken ct = default)
        => _reviews.Indexes.CreateOneAsync(
            new CreateIndexModel<Review>(Builders<Review>.IndexKeys.Ascending(r => r.MovieId)),
            cancellationToken: ct);

    public Task<List<Review>> GetByMovieAsync(int movieId, CancellationToken ct = default)
        => _reviews.Find(r => r.MovieId == movieId)
                   .SortByDescending(r => r.CreatedAt)
                   .ToListAsync(ct);

    public Task AddAsync(Review review, CancellationToken ct = default)
    {
        review.CreatedAt = DateTime.UtcNow;
        return _reviews.InsertOneAsync(review, cancellationToken: ct);
    }

    /// <summary>Note moyenne calculée par le serveur MongoDB ($match + $group).</summary>
    public async Task<RatingSummary?> GetRatingSummaryAsync(int movieId, CancellationToken ct = default)
    {
        var result = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Average = g.Average(r => r.Rating), Count = g.Count() })
            .FirstOrDefaultAsync(ct);

        return result is null ? null : new RatingSummary(Math.Round(result.Average, 1), result.Count);
    }
}
