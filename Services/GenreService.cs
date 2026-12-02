using Microsoft.EntityFrameworkCore;
using tp1.Models;
using tp1.Repositories;
using tp1.ViewModels;

namespace tp1.Services;

public interface IGenreService
{
    Task<List<Genre>> GetAllAsync(CancellationToken ct = default);
    Task<List<GenreListItemVm>> GetListAsync(CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
    Task<bool> NameExistsAsync(string name, CancellationToken ct = default);
    Task CreateAsync(Genre genre, CancellationToken ct = default);
    Task<bool> CanDeleteGenreAsync(Guid genreId, CancellationToken ct = default);   // 8
    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken ct = default);
}

public class GenreService : IGenreService
{
    private readonly IGenericRepository<Genre> _genres;
    private readonly IMovieRepository _movies;
    private readonly IUnitOfWork _uow;

    public GenreService(IGenericRepository<Genre> genres, IMovieRepository movies, IUnitOfWork uow)
    {
        _genres = genres;
        _movies = movies;
        _uow = uow;
    }

    public Task<List<Genre>> GetAllAsync(CancellationToken ct = default)
        => _genres.Query().OrderBy(g => g.Name).ToListAsync(ct);

    public Task<List<GenreListItemVm>> GetListAsync(CancellationToken ct = default)
        => _genres.Query()
            .OrderBy(g => g.Name)
            .Select(g => new GenreListItemVm(g.Id, g.Name, g.Movies.Count()))
            .ToListAsync(ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
        => _genres.Query().AnyAsync(g => g.Id == id, ct);

    public Task<bool> NameExistsAsync(string name, CancellationToken ct = default)
    {
        var n = name.Trim().ToLower();
        return _genres.Query().AnyAsync(g => g.Name.ToLower() == n, ct);
    }

    public async Task CreateAsync(Genre genre, CancellationToken ct = default)
    {
        genre.Name = genre.Name.Trim();
        await _genres.AddAsync(genre, ct);   // le Guid est généré par EF Core à l'ajout
        await _uow.SaveChangesAsync(ct);
    }

    // 8. Vrai uniquement si le genre existe (Any) et qu'aucun film ne lui appartient (All)
    public async Task<bool> CanDeleteGenreAsync(Guid genreId, CancellationToken ct = default)
    {
        if (!await _genres.Query().AnyAsync(g => g.Id == genreId, ct))
            return false;

        return await _movies.Query().AllAsync(m => m.GenreId != genreId, ct);
    }

    public async Task<ServiceResult> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var genre = await _genres.GetByIdAsync(id, ct);
        if (genre is null) return ServiceResult.Fail("Ce genre n'existe plus.");

        // Règle métier vérifiée AVANT d'écrire (DeleteBehavior.Restrict reste un filet de sécurité en base)
        if (!await CanDeleteGenreAsync(id, ct))
            return ServiceResult.Fail($"Impossible de supprimer « {genre.Name} » : des films y sont encore rattachés.");

        _genres.Remove(genre);
        await _uow.SaveChangesAsync(ct);
        return ServiceResult.Ok($"Le genre « {genre.Name} » a été supprimé.");
    }
}
