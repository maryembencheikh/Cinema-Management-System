using System.ComponentModel.DataAnnotations;

namespace tp1.Models;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom du film est obligatoire.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom du film doit contenir entre {2} et {1} caractères.")]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Veuillez choisir un genre.")]
    [Display(Name = "Genre")]
    public Guid GenreId { get; set; }
    public Genre? Genre { get; set; }

    [Display(Name = "Disponible")]
    public bool IsAvailable { get; set; } = true;

    /// <summary>
    /// Jeton de concurrence optimiste (Q10) : SQL Server le change à chaque UPDATE.
    /// EF Core ajoute « AND RowVersion = @ancienne_valeur » au WHERE de chaque UPDATE/DELETE :
    /// si quelqu'un a modifié le film entre-temps, 0 ligne est modifiée -> DbUpdateConcurrencyException.
    /// </summary>
    [Timestamp]
    public byte[]? RowVersion { get; set; }
}
