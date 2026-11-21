using Microsoft.AspNetCore.Mvc.Rendering;
using tp1.Models;
using tp1.Services;

namespace tp1.ViewModels;

/// <summary>Détails d'un film : données SQL Server (film, clients) + MongoDB (avis, note moyenne).</summary>
public class MovieDetailsViewModel
{
    public Movie Movie { get; set; } = new();

    // MongoDB
    public List<Review> Reviews { get; set; } = new();
    public RatingSummary? Rating { get; set; }
    public bool ReviewsAvailable { get; set; } = true;
    public ReviewInputModel NewReview { get; set; } = new();

    // RentalDb (liste des clients pour le bouton « Louer »)
    public List<SelectListItem> Customers { get; set; } = new();
}
