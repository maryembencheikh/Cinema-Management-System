using Microsoft.EntityFrameworkCore;
using tp1.Models;
using tp1.Repositories;
using tp1.ViewModels;

namespace tp1.Services;

public interface ICustomerService
{
    /// <summary>Liste des clients par Include ou par Select (TP3 §2) + SQL généré.</summary>
    Task<(List<CustomerListItemViewModel> Items, string Sql)> GetListAsync(string mode, CancellationToken ct = default);
    Task<List<Customer>> GetAllAsync(CancellationToken ct = default);
    Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<List<MembershipType>> GetMembershipTypesAsync(CancellationToken ct = default);
    Task<bool> MembershipTypeExistsAsync(int id, CancellationToken ct = default);
    Task CreateAsync(Customer customer, CancellationToken ct = default);
}

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly IGenericRepository<MembershipType> _memberships;
    private readonly IUnitOfWork _uow;

    public CustomerService(IGenericRepository<Customer> customers,
        IGenericRepository<MembershipType> memberships, IUnitOfWork uow)
    {
        _customers = customers;
        _memberships = memberships;
        _uow = uow;
    }

    public async Task<(List<CustomerListItemViewModel> Items, string Sql)> GetListAsync(string mode,
        CancellationToken ct = default)
    {
        if (mode == "select")
        {
            // Méthode 2 : projection -> seulement les colonnes utiles
            var query = _customers.Query()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerListItemViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType.DiscountPercent
                });
            return (await query.ToListAsync(ct), query.ToQueryString());
        }

        // Méthode 1 : Include -> entités complètes (toutes les colonnes)
        var includeQuery = _customers.Query()
            .Include(c => c.MembershipType)
            .OrderBy(c => c.Name);

        var customers = await includeQuery.ToListAsync(ct);
        var items = customers.Select(c => new CustomerListItemViewModel
        {
            Id = c.Id,
            Name = c.Name,
            Email = c.Email,
            MembershipName = c.MembershipType?.Name ?? "-",
            DiscountPercent = c.MembershipType?.DiscountPercent ?? 0
        }).ToList();

        return (items, includeQuery.ToQueryString());
    }

    public Task<List<Customer>> GetAllAsync(CancellationToken ct = default)
        => _customers.Query().OrderBy(c => c.Name).ToListAsync(ct);

    public Task<Customer?> GetByIdAsync(int id, CancellationToken ct = default)
        => _customers.Query().FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<List<MembershipType>> GetMembershipTypesAsync(CancellationToken ct = default)
        => _memberships.Query().OrderBy(m => m.Id).ToListAsync(ct);

    public Task<bool> MembershipTypeExistsAsync(int id, CancellationToken ct = default)
        => _memberships.Query().AnyAsync(m => m.Id == id, ct);

    public async Task CreateAsync(Customer customer, CancellationToken ct = default)
    {
        await _customers.AddAsync(customer, ct);
        await _uow.SaveChangesAsync(ct);
    }
}
