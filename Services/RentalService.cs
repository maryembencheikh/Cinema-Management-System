using Microsoft.EntityFrameworkCore;
using tp1.Data;
using tp1.Models;

namespace tp1.Services;

public record RentalResult(bool Success, string Message);

/// <summary>
/// Location d'un film : l'opération touche DEUX bases (CinemaDb et RentalDb).
/// Une transaction SQL locale ne couvre qu'une seule connexion : l'ensemble n'est donc PAS atomique.
/// On le sécurise avec :
///  1. une concurrence optimiste : UPDATE ... WHERE IsAvailable = 1 (un seul client peut "gagner" le film) ;
///  2. une compensation : si l'insertion de la location échoue, on remet le film disponible.
/// </summary>
public class RentalService
{
    private readonly ApplicationDbContext _catalog;
    private readonly RentalDbContext _rental;
    private readonly ILogger<RentalService> _logger;

    public RentalService(ApplicationDbContext catalog, RentalDbContext rental, ILogger<RentalService> logger)
    {
        _catalog = catalog;
        _rental = rental;
        _logger = logger;
    }

    public async Task<RentalResult> RentAsync(int movieId, int customerId, CancellationToken ct = default)
    {
        // Vérifications préalables (lecture seule)
        if (!await _rental.Customers.AnyAsync(c => c.Id == customerId, ct))
            return new RentalResult(false, "Client introuvable.");

        // Étape 1 – base catalogue : réservation atomique du film.
        // Le filtre IsAvailable joue le rôle de jeton de concurrence : si deux requêtes arrivent
        // en même temps, une seule obtient "1 ligne modifiée".
        var updated = await _catalog.Movies
            .Where(m => m.Id == movieId && m.IsAvailable)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false), ct);

        if (updated == 0)
        {
            var exists = await _catalog.Movies.AnyAsync(m => m.Id == movieId, ct);
            return new RentalResult(false, exists
                ? "Ce film n'est plus disponible : il vient d'être loué."
                : "Film introuvable.");
        }

        // Étape 2 – base location : enregistrement de la location.
        try
        {
            _rental.Rentals.Add(new Rental
            {
                MovieId = movieId,
                CustomerId = customerId,
                RentedAt = DateTime.UtcNow
            });
            await _rental.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Échec de l'enregistrement de la location (film {MovieId}) : compensation.", movieId);

            // Compensation : on annule l'étape 1 (on n'utilise pas ct : la compensation doit aller au bout).
            await _catalog.Movies
                .Where(m => m.Id == movieId)
                .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, true));

            return new RentalResult(false,
                "La location n'a pas pu être enregistrée. Le film a été remis à disposition, veuillez réessayer.");
        }

        return new RentalResult(true, "Film loué avec succès.");
    }
}
