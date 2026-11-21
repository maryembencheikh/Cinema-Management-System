using System.ComponentModel.DataAnnotations;

namespace tp1.Models;

public class Customer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du client est obligatoire.")]
    [StringLength(100, ErrorMessage = "Le nom ne doit pas dépasser {1} caractères.")]
    [Display(Name = "Nom")]
    public string Name { get; set; } = "";

    [EmailAddress(ErrorMessage = "L'adresse email n'est pas valide.")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Veuillez choisir un type d'abonnement.")]
    [Display(Name = "Type d'abonnement")]
    public int MembershipTypeId { get; set; }
    public MembershipType? MembershipType { get; set; }

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}
