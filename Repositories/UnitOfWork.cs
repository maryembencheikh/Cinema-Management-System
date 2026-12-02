using tp1.Data;

namespace tp1.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly CatalogDbContext _catalog;
    private readonly RentalDbContext _rental;

    // Ce sont les MÊMES instances (scoped) que celles utilisées par les repositories de la requête.
    public UnitOfWork(CatalogDbContext catalog, RentalDbContext rental)
    {
        _catalog = catalog;
        _rental = rental;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var count = 0;
        if (_catalog.ChangeTracker.HasChanges()) count += await _catalog.SaveChangesAsync(ct);
        if (_rental.ChangeTracker.HasChanges()) count += await _rental.SaveChangesAsync(ct);
        return count;
    }

    public void DiscardChanges()
    {
        _catalog.ChangeTracker.Clear();
        _rental.ChangeTracker.Clear();
    }
}
