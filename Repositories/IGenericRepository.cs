using System.Linq.Expressions;

namespace tp1.Repositories;

/// <summary>
/// Accès générique aux données (EF Core) pour n'importe quelle entité.
/// Le repository ne contient AUCUNE règle métier : il fournit seulement l'accès aux données.
/// Il n'appelle pas SaveChangesAsync : c'est le rôle de l'Unit of Work (Q2).
/// </summary>
public interface IGenericRepository<T> where T : class
{
    Task<List<T>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Recherche par clé primaire. L'entité renvoyée est suivie (modifiable puis enregistrable).</summary>
    Task<T?> GetByIdAsync(object id, CancellationToken ct = default);

    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);

    Task AddAsync(T entity, CancellationToken ct = default);

    void Update(T entity);

    void Remove(T entity);

    /// <summary>
    /// Requête composable et non suivie (AsNoTracking). Les services y ajoutent
    /// Where / OrderBy / Select… : tout est traduit en UN SEUL SQL à l'exécution (exécution différée).
    /// </summary>
    IQueryable<T> Query();
}
