using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using tp1.Models;
using tp1.Repositories;
using tp1.ViewModels;

namespace tp1.Services;

public interface IRentalService
{
    // II.5 – scénario « un utilisateur connecté loue un film »
    Task<ServiceResult> RentAsync(int movieId, string userId, CancellationToken ct = default);
    Task<List<RentalHistoryItemVm>> GetMyRentalsAsync(string userId, CancellationToken ct = default);

    /// <summary>Q11 : détail d'une location, renvoyé SEULEMENT si elle appartient à l'utilisateur (ou s'il est admin).</summary>
    Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, string userId, bool isAdmin, CancellationToken ct = default);

    // I.6 – service qui traverse deux contextes (Q4)
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId, CancellationToken ct = default);

    // I.5 – requêtes 9 à 12
    Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n, CancellationToken ct = default); // 9
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top, CancellationToken ct = default);           // 10
    Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync(CancellationToken ct = default);                     // 11
    Task<double> GetAverageRentalsPerCustomerAsync(CancellationToken ct = default);                            // 12

    // TP1 Q5 – un film + les clients qui l'ont loué
    Task<MovieCustomerViewModel?> GetMovieWithCustomersAsync(int movieId, CancellationToken ct = default);
}

/// <summary>
/// Location : les locations sont dans RentalDb, les films dans CinemaDb.
/// Aucune requête ne peut faire de jointure SQL entre les deux bases : on fait deux requêtes
/// et on assemble le résultat en mémoire.
/// </summary>
public class RentalService : IRentalService
{
    private readonly IGenericRepository<Rental> _rentals;
    private readonly IGenericRepository<Customer> _customers;
    private readonly IMovieRepository _movies;
    private readonly IUnitOfWork _uow;
    private readonly ICustomerService _customerService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<RentalService> _logger;

    public RentalService(IGenericRepository<Rental> rentals, IGenericRepository<Customer> customers,
        IMovieRepository movies, IUnitOfWork uow, ICustomerService customerService,
        UserManager<ApplicationUser> userManager, ILogger<RentalService> logger)
    {
        _rentals = rentals;
        _customers = customers;
        _movies = movies;
        _uow = uow;
        _customerService = customerService;
        _userManager = userManager;
        _logger = logger;
    }

    // =====================================================================
    // II.5 – Louer un film
    // =====================================================================
    public async Task<ServiceResult> RentAsync(int movieId, string userId, CancellationToken ct = default)
    {
        // 1. Le client lié à l'utilisateur courant (créé ici s'il n'existe pas encore : Q8)
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return ServiceResult.Fail("Utilisateur introuvable.");

        var customerId = await _customerService.EnsureCustomerForUserAsync(user, ct: ct);
        if (customerId is null)
            return ServiceResult.Fail("Le service de location est momentanément indisponible, veuillez réessayer.");

        // 2. Le film existe-t-il et est-il disponible ? (entité suivie : sa RowVersion est mémorisée)
        var movie = await _movies.GetByIdAsync(movieId, ct);
        if (movie is null) return ServiceResult.Fail("Film introuvable.");

        if (!movie.IsAvailable)
        {
            var alreadyMine = await _rentals.Query().AnyAsync(r => r.CustomerId == customerId && r.MovieId == movieId, ct);
            return ServiceResult.Fail(alreadyMine
                ? $"Vous avez déjà loué « {movie.Name} »."
                : $"« {movie.Name} » n'est pas disponible : il est déjà loué.");
        }

        // 3a. CinemaDb : le film devient indisponible.
        //     SQL : UPDATE Movies SET IsAvailable = 0 WHERE Id = @id AND RowVersion = @rowVersionLue
        movie.IsAvailable = false;
        try
        {
            await _uow.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Q10 : un autre client a modifié le film entre notre lecture et notre UPDATE -> on n'écrase rien.
            _uow.DiscardChanges();
            return ServiceResult.Fail($"Trop tard : « {movie.Name} » vient d'être loué par un autre client.");
        }

        // 3b. RentalDb : création de la location. Si elle échoue, on annule 3a (compensation, deux bases).
        var rental = new Rental { MovieId = movieId, CustomerId = customerId.Value, RentedAt = DateTime.UtcNow };
        try
        {
            await _rentals.AddAsync(rental, ct);
            await _uow.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec de l'enregistrement de la location (film {MovieId}) : compensation.", movieId);
            _uow.DiscardChanges();
            await _movies.SetAvailableAsync(movieId, CancellationToken.None);
            return ServiceResult.Fail("La location n'a pas pu être enregistrée. Le film a été remis à disposition, veuillez réessayer.");
        }

        return ServiceResult.Ok($"Vous avez loué « {movie.Name} ».");
    }

    // Mes locations : uniquement celles du client lié à l'utilisateur courant
    public async Task<List<RentalHistoryItemVm>> GetMyRentalsAsync(string userId, CancellationToken ct = default)
    {
        var customerId = await GetCustomerIdAsync(userId);
        return customerId is null ? new List<RentalHistoryItemVm>() : await GetRentalHistoryAsync(customerId.Value, ct);
    }

    // =====================================================================
    // Q11 – Détail d'une location avec CONTRÔLE DE PROPRIÉTÉ
    // =====================================================================
    public async Task<RentalDetailsVm?> GetRentalDetailsAsync(int rentalId, string userId, bool isAdmin,
        CancellationToken ct = default)
    {
        var query = _rentals.Query().Where(r => r.Id == rentalId);

        // Version vulnérable (IDOR) : on s'arrêtait ici -> n'importe quel id de l'URL était renvoyé.
        // Correction : un client ne voit QUE ses propres locations (filtre dans la requête SQL).
        if (!isAdmin)
        {
            var customerId = await GetCustomerIdAsync(userId);
            if (customerId is null) return null;
            query = query.Where(r => r.CustomerId == customerId.Value);
        }

        var rental = await query
            .Select(r => new { r.Id, r.MovieId, r.RentedAt, CustomerName = r.Customer!.Name, CustomerEmail = r.Customer.Email })
            .FirstOrDefaultAsync(ct);
        if (rental is null) return null;   // inexistante OU appartenant à un autre client : même réponse (404)

        var movie = await _movies.GetWithGenreAsync(rental.MovieId, ct);

        return new RentalDetailsVm(rental.Id, rental.MovieId, movie?.Name ?? "(film supprimé)",
            movie?.Genre?.Name, rental.RentedAt, rental.CustomerName, rental.CustomerEmail);
    }

    private async Task<int?> GetCustomerIdAsync(string userId)
        => (await _userManager.FindByIdAsync(userId))?.CustomerId;

    // =====================================================================
    // Q4 – Historique : 2 requêtes (une par base), jamais une requête par location (N+1)
    // =====================================================================
    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId, CancellationToken ct = default)
    {
        // Requête 1 – RentalDb : les locations du client
        var rentals = await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync(ct);

        // Requête 2 – CinemaDb : TOUS les titres nécessaires en une fois (WHERE Id IN (...))
        return await WithTitlesAsync(rentals, ct);
    }

    // 9. Les n dernières locations d'un client
    public async Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n, CancellationToken ct = default)
    {
        var rentals = await _rentals.Query()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync(ct);

        return await WithTitlesAsync(rentals, ct);
    }

    // 10. Films les plus loués : GROUP BY MovieId côté RentalDb, puis titres côté CinemaDb
    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top, CancellationToken ct = default)
    {
        var stats = await _rentals.Query()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.MovieId)
            .Take(top)
            .ToListAsync(ct);

        var titles = await GetTitlesAsync(stats.Select(s => s.MovieId), ct);

        return stats
            .Select(s => new MostRentedMovieVm(s.MovieId, titles.GetValueOrDefault(s.MovieId, "(film supprimé)"), s.Count))
            .ToList();
    }

    // 11. Films jamais loués : identifiants loués (RentalDb) puis NOT IN côté CinemaDb
    public async Task<List<MovieListItemVm>> GetNeverRentedMoviesAsync(CancellationToken ct = default)
    {
        var rentedIds = await _rentals.Query()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync(ct);

        // Contains sur une liste locale -> WHERE Id NOT IN (…) : le filtre est fait par SQL Server.
        // (Équivalent en mémoire : allIds.Except(rentedIds).)
        return await _movies.Query()
            .Where(m => !rentedIds.Contains(m.Id))
            .OrderBy(m => m.Name)
            .Select(m => new MovieListItemVm { Id = m.Id, Name = m.Name, GenreName = m.Genre!.Name, IsAvailable = m.IsAvailable })
            .ToListAsync(ct);
    }

    // 12. Moyenne du nombre de locations par client (les clients sans location comptent pour 0)
    public async Task<double> GetAverageRentalsPerCustomerAsync(CancellationToken ct = default)
    {
        var average = await _customers.Query()
            .Select(c => (double?)c.Rentals.Count())
            .AverageAsync(ct);           // null s'il n'y a aucun client

        return Math.Round(average ?? 0, 2);
    }

    // =====================================================================
    // TP1 Q5 – film (CinemaDb) + clients qui l'ont loué (RentalDb)
    // =====================================================================
    public async Task<MovieCustomerViewModel?> GetMovieWithCustomersAsync(int movieId, CancellationToken ct = default)
    {
        var movie = await _movies.GetWithGenreAsync(movieId, ct);
        if (movie is null) return null;

        var customers = await _rentals.Query()
            .Where(r => r.MovieId == movieId)
            .Select(r => r.Customer!)
            .Distinct()
            .OrderBy(c => c.Name)
            .ToListAsync(ct);

        return new MovieCustomerViewModel { Movie = movie, Customers = customers };
    }

    // =====================================================================
    // Utilitaires
    // =====================================================================
    private async Task<Dictionary<int, string>> GetTitlesAsync(IEnumerable<int> movieIds, CancellationToken ct)
    {
        var ids = movieIds.Distinct().ToList();
        if (ids.Count == 0) return new Dictionary<int, string>();

        return await _movies.Query()
            .Where(m => ids.Contains(m.Id))                  // WHERE Id IN (@ids1, @ids2, …)
            .Select(m => new { m.Id, m.Name })               // seulement les 2 colonnes utiles
            .ToDictionaryAsync(m => m.Id, m => m.Name, ct);
    }

    private async Task<List<RentalHistoryItemVm>> WithTitlesAsync(List<Rental> rentals, CancellationToken ct)
    {
        var titles = await GetTitlesAsync(rentals.Select(r => r.MovieId), ct);

        return rentals
            .Select(r => new RentalHistoryItemVm(r.Id, r.MovieId,
                titles.GetValueOrDefault(r.MovieId, "(film supprimé)"), r.RentedAt))
            .ToList();
    }
}
