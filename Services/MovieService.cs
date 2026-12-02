using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using tp1.Models;
using tp1.Repositories;
using tp1.ViewModels;

namespace tp1.Services;

/// <summary>
/// Règles métier du catalogue. Toutes les requêtes LINQ sont écrites ici en syntaxe méthode
/// (dot notation) sur repository.Query() : le repository ne fournit que l'accès aux données.
/// </summary>
public class MovieService : IMovieService
{
    private readonly IMovieRepository _movies;
    private readonly IGenericRepository<Genre> _genres;
    private readonly IReviewRepository _reviews;
    private readonly IUnitOfWork _uow;
    private readonly ILogger<MovieService> _logger;

    public MovieService(IMovieRepository movies, IGenericRepository<Genre> genres,
        IReviewRepository reviews, IUnitOfWork uow, ILogger<MovieService> logger)
    {
        _movies = movies;
        _genres = genres;
        _reviews = reviews;
        _uow = uow;
        _logger = logger;
    }

    // =====================================================================
    // Page /Movie : recherche + tri + pagination
    // =====================================================================
    public Task<PagedResult<MovieListItemVm>> GetPagedAsync(string? keyword, Guid? genreId, bool onlyAvailable,
        string? sortOrder, int page, int pageSize, CancellationToken ct = default)
        => ToPagedResultAsync(ToListItems(BuildSearchQuery(keyword, genreId, onlyAvailable)), sortOrder, page, pageSize, ct);

    // =====================================================================
    // I.4 – Services et LINQ
    // =====================================================================

    // 1. Films d'un genre choisi par l'utilisateur (par son nom, insensible à la casse)
    public Task<List<Movie>> GetByGenreNameAsync(string genreName, CancellationToken ct = default)
    {
        var name = genreName.Trim().ToLower();
        return _movies.Query()
            .Include(m => m.Genre)
            .Where(m => m.Genre!.Name.ToLower() == name)
            .OrderBy(m => m.Name)
            .ToListAsync(ct);
    }

    // 2. Tous les films par nom croissant, puis par genre
    public Task<List<Movie>> GetAllSortedByNameThenGenreAsync(CancellationToken ct = default)
        => _movies.Query()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync(ct);

    // 3. Films par GenreId (requête spécifique du MovieRepository, Genre en eager loading)
    public async Task<List<Movie>> GetByGenreIdAsync(Guid genreId, CancellationToken ct = default)
        => (await _movies.GetByGenreAsync(genreId, ct)).OrderBy(m => m.Name).ToList();

    // 4. Films DISPONIBLES d'un genre, triés et paginés
    public Task<PagedResult<MovieListItemVm>> GetAvailableByGenrePagedAsync(Guid genreId, string? sortOrder,
        int page, int pageSize, CancellationToken ct = default)
        => ToPagedResultAsync(AvailableByGenre(genreId), sortOrder, page, pageSize, ct);

    // 4. SQL réellement envoyé à SQL Server (Skip/Take -> OFFSET … FETCH NEXT …)
    public string GetAvailableByGenrePagedSql(Guid genreId, string? sortOrder, int page, int pageSize)
        => ApplySort(AvailableByGenre(genreId), sortOrder)
            .Skip((Math.Max(page, 1) - 1) * pageSize)
            .Take(pageSize)
            .ToQueryString();

    // 4. Version VOLONTAIREMENT mauvaise : ToListAsync() placé trop tôt.
    //    La requête s'exécute immédiatement : SQL Server renvoie TOUT le catalogue,
    //    puis le filtre, le tri et la pagination sont faits en mémoire (LINQ to Objects).
    public async Task<(List<MovieListItemVm> Items, string Sql)> GetAvailableByGenrePagedTooEarlyAsync(
        Guid genreId, string? sortOrder, int page, int pageSize, CancellationToken ct = default)
    {
        var tooEarly = _movies.Query().Include(m => m.Genre);
        var sql = tooEarly.ToQueryString();

        var allMovies = await tooEarly.ToListAsync(ct);           // <- exécution immédiate ici

        var items = allMovies                                     // à partir d'ici : en mémoire
            .Where(m => m.GenreId == genreId && m.IsAvailable)
            .Select(m => new MovieListItemVm { Id = m.Id, Name = m.Name, GenreName = m.Genre!.Name, IsAvailable = m.IsAvailable })
            .AsQueryable();

        items = ApplySort(items, sortOrder);
        return (items.Skip((Math.Max(page, 1) - 1) * pageSize).Take(pageSize).ToList(), sql);
    }

    // =====================================================================
    // I.5 – Requêtes LINQ avancées
    // =====================================================================

    // 5. Projection : seules les colonnes utiles, l'entité Movie n'est pas exposée
    public Task<List<MovieListItemVm>> GetMovieListAsync(CancellationToken ct = default)
        => ToListItems(_movies.Query())
            .OrderBy(m => m.Name)
            .ToListAsync(ct);

    // 6. Nombre de films par genre, effectif décroissant, y compris les genres sans film
    public async Task<List<GenreCountVm>> GetMovieCountByGenreAsync(CancellationToken ct = default)
    {
        // GroupBy + Count : exécuté par SQL Server (GROUP BY GenreId)
        var counts = await _movies.Query()
            .GroupBy(m => m.GenreId)
            .Select(g => new { GenreId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.GenreId, x => x.Count, ct);

        // Un GroupBy sur les films ne voit pas les genres vides : on part donc de TOUS les genres
        var genres = await _genres.Query()
            .Select(g => new { g.Id, g.Name })
            .ToListAsync(ct);

        return genres
            .Select(g => new GenreCountVm(g.Id, g.Name, counts.GetValueOrDefault(g.Id)))
            .OrderByDescending(g => g.MovieCount)
            .ThenBy(g => g.GenreName)
            .ToList();
    }

    // 7. Recherche avec filtres optionnels composés dynamiquement
    public Task<List<MovieListItemVm>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable,
        CancellationToken ct = default)
        => ToListItems(BuildSearchQuery(keyword, genreId, onlyAvailable))
            .OrderBy(m => m.Name)
            .ToListAsync(ct);

    // =====================================================================
    // CRUD et détails
    // =====================================================================
    public Task<Movie?> GetByIdAsync(int id, CancellationToken ct = default)
        => _movies.GetWithGenreAsync(id, ct);

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default)
        => _movies.Query().AnyAsync(m => m.Id == id, ct);

    public async Task<MovieDetailsViewModel?> GetDetailsAsync(int id, CancellationToken ct = default)
    {
        // 1. SQL Server – catalogue
        var movie = await _movies.GetWithGenreAsync(id, ct);
        if (movie is null) return null;

        var vm = new MovieDetailsViewModel { Movie = movie };

        // 2. MongoDB – avis + note moyenne (la page reste utilisable si MongoDB est arrêté)
        try
        {
            vm.Reviews = await _reviews.GetByMovieAsync(id, ct);
            vm.Rating = await _reviews.GetRatingSummaryAsync(id, ct);
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            _logger.LogWarning("MongoDB indisponible : avis non chargés ({Message}).", ex.Message);
            vm.ReviewsAvailable = false;
        }

        return vm;
    }

    public async Task<bool> AddReviewAsync(int movieId, ReviewInputModel input, CancellationToken ct = default)
    {
        try
        {
            await _reviews.AddAsync(new Review
            {
                MovieId = movieId,
                Author = input.Author.Trim(),
                Rating = input.Rating,
                Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
                Tags = ParseTags(input.Tags),
                Spoiler = input.Spoiler,
                Language = string.IsNullOrWhiteSpace(input.Language) ? null : input.Language.Trim()
            }, ct);
            return true;
        }
        catch (Exception ex) when (ex is MongoException or TimeoutException)
        {
            _logger.LogWarning("Impossible d'enregistrer l'avis dans MongoDB ({Message}).", ex.Message);
            return false;
        }
    }

    public async Task CreateAsync(Movie movie, CancellationToken ct = default)
    {
        movie.IsAvailable = true; // règle métier : un nouveau film est toujours disponible
        await _movies.AddAsync(movie, ct);
        await _uow.SaveChangesAsync(ct);
    }

    public async Task<ServiceResult> UpdateAsync(Movie movie, CancellationToken ct = default)
    {
        _movies.Update(movie);
        try
        {
            await _uow.SaveChangesAsync(ct);
            return ServiceResult.Ok($"Le film « {movie.Name} » a été modifié.");
        }
        catch (DbUpdateConcurrencyException)
        {
            _uow.DiscardChanges();
            return await ExistsAsync(movie.Id, ct)
                ? ServiceResult.Fail("Ce film a été modifié entre-temps par quelqu'un d'autre. Rechargez la page et recommencez.")
                : ServiceResult.Fail("Ce film n'existe plus.");
        }
    }

    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var movie = await _movies.GetByIdAsync(id, ct);
        if (movie is null) return ServiceResult.Fail("Ce film n'existe plus.");

        _movies.Remove(movie);
        await _uow.SaveChangesAsync(ct);
        return ServiceResult.Ok($"Le film « {movie.Name} » a été supprimé.");
    }

    // =====================================================================
    // Briques de requêtes réutilisées (IQueryable : rien n'est exécuté ici)
    // =====================================================================
    private IQueryable<Movie> BuildSearchQuery(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        var query = _movies.Query();

        // Chaque filtre n'est ajouté que s'il est renseigné : Where chaînés -> un seul WHERE … AND … en SQL
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(k)); // LOWER(...) LIKE : insensible à la casse
        }
        if (genreId.HasValue)
            query = query.Where(m => m.GenreId == genreId.Value);
        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        return query;
    }

    private IQueryable<MovieListItemVm> AvailableByGenre(Guid genreId)
        => ToListItems(_movies.Query().Where(m => m.GenreId == genreId && m.IsAvailable));

    private static IQueryable<MovieListItemVm> ToListItems(IQueryable<Movie> query)
        => query.Select(m => new MovieListItemVm
        {
            Id = m.Id,
            Name = m.Name,
            GenreName = m.Genre!.Name,
            IsAvailable = m.IsAvailable
        });

    private static IQueryable<MovieListItemVm> ApplySort(IQueryable<MovieListItemVm> query, string? sortOrder)
        => sortOrder switch
        {
            "id_desc" => query.OrderByDescending(m => m.Id),
            "name" => query.OrderBy(m => m.Name),
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre" => query.OrderBy(m => m.GenreName).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.GenreName).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Id)
        };

    private static async Task<PagedResult<MovieListItemVm>> ToPagedResultAsync(IQueryable<MovieListItemVm> query,
        string? sortOrder, int page, int pageSize, CancellationToken ct)
    {
        pageSize = Math.Clamp(pageSize, 1, 50);
        var total = await query.CountAsync(ct);                                  // SELECT COUNT(*)
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await ApplySort(query, sortOrder)
            .Skip((page - 1) * pageSize)                                         // OFFSET @p ROWS
            .Take(pageSize)                                                      // FETCH NEXT @p ROWS ONLY
            .ToListAsync(ct);

        return new PagedResult<MovieListItemVm> { Items = items, Page = page, PageSize = pageSize, TotalCount = total };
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
