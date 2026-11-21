using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using tp1.Models;

namespace tp1.Data;

/// <summary>Contexte du catalogue (Movie, Genre) – base CinemaDb.</summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // Relation 1–N Genre -> Movies (API Fluent).
        // Restrict : on refuse de supprimer un genre qui contient encore des films
        // (Cascade supprimerait silencieusement tout le catalogue du genre).
        mb.Entity<Movie>()
            .HasOne(m => m.Genre)
            .WithMany(g => g.Movies)
            .HasForeignKey(m => m.GenreId)
            .OnDelete(DeleteBehavior.Restrict);

        // ---------- SEED ----------
        // Genres lus depuis Data/Seed/genres.json (Guid stables, jamais Guid.NewGuid()).
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        var genres = File.Exists(path)
            ? JsonSerializer.Deserialize<List<Genre>>(
                  File.ReadAllText(path),
                  new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<Genre>()
            : new List<Genre>();

        // On ne passe à HasData que les colonnes (jamais les navigations Genre / Movies).
        mb.Entity<Genre>().HasData(genres.Select(g => new { g.Id, g.Name }));

        var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
        var drame = Guid.Parse("79e6f638-d7e7-4f63-8365-f172cb925381");
        var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

        mb.Entity<Movie>().HasData(
            new Movie { Id = 1, Name = "Inception", GenreId = scienceFiction, IsAvailable = true },
            new Movie { Id = 2, Name = "Gladiator", GenreId = action, IsAvailable = true },
            new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true },
            new Movie { Id = 4, Name = "The Matrix", GenreId = scienceFiction, IsAvailable = true },
            new Movie { Id = 5, Name = "Blade Runner 2049", GenreId = scienceFiction, IsAvailable = true },
            new Movie { Id = 6, Name = "Mad Max: Fury Road", GenreId = action, IsAvailable = true },
            new Movie { Id = 7, Name = "Forrest Gump", GenreId = drame, IsAvailable = true },
            new Movie { Id = 8, Name = "The Shawshank Redemption", GenreId = drame, IsAvailable = true });
    }
}
