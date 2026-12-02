using Microsoft.AspNetCore.Identity;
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

    /// <summary>
    /// II.2 / Q8 : renvoie le Customer lié à l'utilisateur et le crée s'il n'existe pas encore.
    /// Appelé à l'inscription ET avant chaque location (création paresseuse si l'inscription a échoué à le créer).
    /// Renvoie null si RentalDb est indisponible.
    /// </summary>
    Task<int?> EnsureCustomerForUserAsync(ApplicationUser user, string? name = null, CancellationToken ct = default);
}

public class CustomerService : ICustomerService
{
    private readonly IGenericRepository<Customer> _customers;
    private readonly IGenericRepository<MembershipType> _memberships;
    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(IGenericRepository<Customer> customers, IGenericRepository<MembershipType> memberships,
        IUnitOfWork uow, UserManager<ApplicationUser> userManager, ILogger<CustomerService> logger)
    {
        _customers = customers;
        _memberships = memberships;
        _uow = uow;
        _userManager = userManager;
        _logger = logger;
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

    public async Task<int?> EnsureCustomerForUserAsync(ApplicationUser user, string? name = null,
        CancellationToken ct = default)
    {
        try
        {
            // Déjà lié à un client existant : rien à faire
            if (user.CustomerId is int existingId && await _customers.Query().AnyAsync(c => c.Id == existingId, ct))
                return existingId;

            // 1re écriture – RentalDb : création du client (abonnement par défaut : le premier, « Standard »)
            var customer = new Customer
            {
                Name = string.IsNullOrWhiteSpace(name) ? user.Email ?? user.UserName ?? "Client" : name.Trim(),
                Email = user.Email,
                MembershipTypeId = await _memberships.Query().OrderBy(m => m.Id).Select(m => m.Id).FirstAsync(ct)
            };
            await _customers.AddAsync(customer, ct);
            await _uow.SaveChangesAsync(ct);

            // 2e écriture – CinemaIdentityDb : on mémorise le lien dans l'utilisateur
            user.CustomerId = customer.Id;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                _logger.LogWarning("Client {CustomerId} créé mais non lié à l'utilisateur {UserId}.", customer.Id, user.Id);

            return customer.Id;
        }
        catch (Exception ex)
        {
            // L'utilisateur reste valide : le client sera créé plus tard, à sa première location.
            _logger.LogError(ex, "Création du client impossible pour l'utilisateur {UserId}.", user.Id);
            _uow.DiscardChanges();
            return null;
        }
    }
}
