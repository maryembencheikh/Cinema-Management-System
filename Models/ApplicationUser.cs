using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace tp1.Models;

/// <summary>Utilisateur Identity enrichi (base CinemaIdentityDb).</summary>
public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string? City { get; set; }

    /// <summary>
    /// Identifiant du Customer correspondant dans RentalDb.
    /// Référence LOGIQUE : les utilisateurs et les clients sont dans deux bases différentes,
    /// SQL Server ne peut pas créer de clé étrangère entre deux bases.
    /// </summary>
    public int? CustomerId { get; set; }
}
