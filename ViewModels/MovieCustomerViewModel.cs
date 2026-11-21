using tp1.Models;

namespace tp1.ViewModels;

/// <summary>
/// Une vue Razor n'accepte qu'un seul @model : ce ViewModel regroupe le film
/// ET la liste des clients qui l'ont loué pour les afficher sur la même page.
/// </summary>
public class MovieCustomerViewModel
{
    public Movie Movie { get; set; } = new();
    public List<Customer> Customers { get; set; } = new();
}
