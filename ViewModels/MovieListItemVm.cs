namespace tp1.ViewModels;

/// <summary>Projection (Select) d'un film pour les listes : l'entité Movie n'est jamais exposée à la vue.</summary>
public class MovieListItemVm
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string GenreName { get; init; } = string.Empty;
    public bool IsAvailable { get; init; }
}
