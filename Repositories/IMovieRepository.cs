using tp1.Models;

namespace tp1.Repositories;

/// <summary>Le générique ne suffit pas toujours : requêtes propres aux films.</summary>
public interface IMovieRepository : IGenericRepository<Movie>
{
    /// <summary>Films d'un genre, avec leur Genre (eager loading).</summary>
    Task<List<Movie>> GetByGenreAsync(Guid genreId, CancellationToken ct = default);

    /// <summary>Films disponibles, avec leur Genre (eager loading).</summary>
    Task<List<Movie>> GetAvailableAsync(CancellationToken ct = default);

    /// <summary>Un film et son genre, en lecture seule.</summary>
    Task<Movie?> GetWithGenreAsync(int id, CancellationToken ct = default);

    /// <summary>Réserve le film : UPDATE … SET IsAvailable = 0 WHERE Id = @id AND IsAvailable = 1. Renvoie le nombre de lignes modifiées.</summary>
    Task<int> TryReserveAsync(int movieId, CancellationToken ct = default);

    /// <summary>Remet le film disponible (compensation). Exécuté immédiatement en base.</summary>
    Task<int> SetAvailableAsync(int movieId, CancellationToken ct = default);
}
