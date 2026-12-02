using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using tp1.Models;

namespace tp1.Data;

/// <summary>
/// Contexte dédié à Identity (base CinemaIdentityDb) : tables AspNetUsers, AspNetRoles, AspNetUserRoles…
/// Le catalogue et la location gardent chacun leur propre responsabilité (Q6).
/// </summary>
public class AppIdentityDbContext : IdentityDbContext<ApplicationUser>
{
    public AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder); // indispensable : configure toutes les tables AspNet*

        // CustomerId pointe vers une autre base : simple index, pas de clé étrangère.
        builder.Entity<ApplicationUser>().HasIndex(u => u.CustomerId);
    }
}
