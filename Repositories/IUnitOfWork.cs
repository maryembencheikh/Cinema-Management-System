namespace tp1.Repositories;

/// <summary>
/// Unit of Work (Q2) : c'est ici, et seulement ici, qu'on appelle SaveChangesAsync.
/// Le service fait plusieurs Add / Update / Remove via les repositories, puis valide le tout en une fois.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Enregistre les modifications en attente de chaque contexte.
    /// Attention : CatalogDbContext et RentalDbContext sont deux bases différentes,
    /// l'ensemble n'est donc PAS atomique (voir la compensation dans RentalService).
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Oublie les modifications en attente (après un échec d'enregistrement).</summary>
    void DiscardChanges();
}
