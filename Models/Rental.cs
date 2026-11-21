namespace tp1.Models;

public class Rental
{
    public int Id { get; set; }

    // Référence LOGIQUE vers Movie (autre base de données) : pas de propriété de navigation possible
    public int MovieId { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateTime RentedAt { get; set; }
}
