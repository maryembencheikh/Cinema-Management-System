using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using tp1.Data;

namespace tp1.Repositories;

/// <summary>
/// Implémentation EF Core du repository générique.
///
/// Q1 : le conteneur DI ne sait pas fournir un "DbContext" (classe de base) : seuls CatalogDbContext
/// et RentalDbContext sont enregistrés. On reçoit donc les DEUX contextes et on choisit celui
/// dont le modèle contient l'entité T (Movie et Genre -> catalogue ; Customer, Rental… -> location).
/// Une seule ligne d'enregistrement suffit :
///     AddScoped(typeof(IGenericRepository&lt;&gt;), typeof(GenericRepository&lt;&gt;))
/// </summary>
public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    protected readonly DbContext Context;
    protected readonly DbSet<T> Set;

    // Constructeur utilisé par l'injection de dépendances.
    public GenericRepository(CatalogDbContext catalog, RentalDbContext rental)
        : this(SelectContext(catalog, rental)) { }

    // Constructeur utilisé par les repositories spécifiques qui connaissent déjà leur contexte.
    protected GenericRepository(DbContext context)
    {
        Context = context;
        Set = context.Set<T>();
    }

    private static DbContext SelectContext(CatalogDbContext catalog, RentalDbContext rental)
    {
        if (catalog.Model.FindEntityType(typeof(T)) is not null) return catalog;
        if (rental.Model.FindEntityType(typeof(T)) is not null) return rental;

        throw new InvalidOperationException(
            $"L'entité {typeof(T).Name} n'appartient ni à CatalogDbContext ni à RentalDbContext.");
    }

    public Task<List<T>> GetAllAsync(CancellationToken ct = default)
        => Set.AsNoTracking().ToListAsync(ct);

    public async Task<T?> GetByIdAsync(object id, CancellationToken ct = default)
        => await Set.FindAsync([id], ct);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => Set.AsNoTracking().Where(predicate).ToListAsync(ct);

    public async Task AddAsync(T entity, CancellationToken ct = default)
        => await Set.AddAsync(entity, ct);

    public void Update(T entity) => Set.Update(entity);

    public void Remove(T entity) => Set.Remove(entity);

    public IQueryable<T> Query() => Set.AsNoTracking();
}
