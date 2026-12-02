using Microsoft.AspNetCore.Mvc.Rendering;

namespace tp1.ViewModels;

/// <summary>Liste des films : recherche (mot-clé, genre, disponibilité), tri et pagination.</summary>
public class MovieIndexViewModel
{
    public PagedResult<MovieListItemVm> Result { get; set; } = new();

    // Filtres de recherche (requête n°7)
    public string? Keyword { get; set; }
    public Guid? GenreId { get; set; }
    public bool OnlyAvailable { get; set; }
    public List<SelectListItem> Genres { get; set; } = new();

    public string? SortOrder { get; set; }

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

    /// <summary>Paramètres d'URL qui conservent les filtres lors du tri et de la pagination.</summary>
    public Dictionary<string, string> Route(string? sortOrder, int page)
    {
        var values = new Dictionary<string, string>
        {
            ["page"] = page.ToString(),
            ["pageSize"] = Result.PageSize.ToString()
        };
        if (!string.IsNullOrEmpty(sortOrder)) values["sortOrder"] = sortOrder;
        if (!string.IsNullOrWhiteSpace(Keyword)) values["keyword"] = Keyword;
        if (GenreId.HasValue) values["genreId"] = GenreId.Value.ToString();
        if (OnlyAvailable) values["onlyAvailable"] = "true";
        return values;
    }
}
