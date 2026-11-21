using tp1.Models;

namespace tp1.ViewModels;

/// <summary>Liste paginée et triée des films.</summary>
public class MovieIndexViewModel
{
    public List<Movie> Movies { get; set; } = new();

    public string? SortOrder { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }

    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    // Valeur de sortOrder à utiliser pour chaque lien d'en-tête (bascule asc/desc)
    public string IdSort => SortOrder == "id" ? "id_desc" : "id";
    public string NameSort => SortOrder == "name" ? "name_desc" : "name";
    public string GenreSort => SortOrder == "genre" ? "genre_desc" : "genre";

    public string Arrow(string column) => SortOrder switch
    {
        var s when s == column => " ▲",
        var s when s == column + "_desc" => " ▼",
        null or "" when column == "id" => " ▲",
        _ => ""
    };
}
