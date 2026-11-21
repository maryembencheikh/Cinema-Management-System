using System.ComponentModel.DataAnnotations;

namespace tp1.Models;

public class Genre
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Le nom du genre est obligatoire.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Le nom du genre doit contenir entre {2} et {1} caractères.")]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    public ICollection<Movie> Movies { get; set; } = new List<Movie>();
}
