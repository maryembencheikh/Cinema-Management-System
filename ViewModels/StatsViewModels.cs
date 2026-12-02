namespace tp1.ViewModels;

/// <summary>Nombre de films d'un genre (requête n°6).</summary>
public record GenreCountVm(Guid GenreId, string GenreName, int MovieCount);

/// <summary>Ligne de la liste des genres (avec la règle « supprimable seulement si vide »).</summary>
public record GenreListItemVm(Guid Id, string Name, int MovieCount)
{
    public bool CanDelete => MovieCount == 0;
}

/// <summary>Une location avec le titre du film (données de deux bases différentes).</summary>
public record RentalHistoryItemVm(int RentalId, int MovieId, string MovieTitle, DateTime RentedAt);

/// <summary>Détail d'une location (Q11).</summary>
public record RentalDetailsVm(int RentalId, int MovieId, string MovieTitle, string? GenreName, DateTime RentedAt,
    string CustomerName, string? CustomerEmail);

/// <summary>Film le plus loué (requête n°10).</summary>
public record MostRentedMovieVm(int MovieId, string Title, int RentalCount);
