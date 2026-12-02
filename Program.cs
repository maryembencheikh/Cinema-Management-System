using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using tp1.Data;
using tp1.Models;
using tp1.Repositories;
using tp1.Services;
using tp1.Settings;

var builder = WebApplication.CreateBuilder(args);

// Messages d'erreurs de LIAISON (model binding) en français
builder.Services.AddControllersWithViews(options =>
{
    var m = options.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    m.SetAttemptedValueIsInvalidAccessor((value, field) => $"La valeur « {value} » n'est pas valide pour le champ {field}.");
    m.SetValueIsInvalidAccessor(value => $"La valeur « {value} » n'est pas valide.");
    m.SetValueMustBeANumberAccessor(field => $"Le champ {field} doit être un nombre.");
    m.SetMissingBindRequiredValueAccessor(field => $"Le champ {field} est obligatoire.");
    m.SetMissingKeyOrValueAccessor(() => "Une valeur est obligatoire.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "La valeur doit être un nombre.");
});

// ---------- SQL Server : catalogue (CinemaDb) ----------
builder.Services.AddDbContext<CatalogDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
    if (builder.Environment.IsDevelopment())
        options.LogTo(Console.WriteLine, LogLevel.Information); // affiche le SQL généré (TP4 I.5)
});

// ---------- SQL Server : location (RentalDb, schéma "rental") ----------
builder.Services.AddDbContext<RentalDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection2"));
    if (builder.Environment.IsDevelopment())
        options.LogTo(Console.WriteLine, LogLevel.Information); // affiche le SQL généré (TP3 §2)
});

// ---------- MongoDB : avis clients ----------
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDb"));
builder.Services.AddSingleton<IMongoClient>(sp =>
{
    var cfg = sp.GetRequiredService<IOptions<MongoDbSettings>>().Value;
    var settings = MongoClientSettings.FromConnectionString(cfg.ConnectionString);
    settings.ServerSelectionTimeout = TimeSpan.FromSeconds(3); // ne pas bloquer les pages si Mongo est arrêté
    return new MongoClient(settings);
});

// ---------- TP4 – Repositories (accès aux données) ----------
// Repository générique ouvert : IGenericRepository<Movie>, IGenericRepository<Customer>… (Q1)
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddSingleton<IReviewRepository, ReviewRepository>(); // MongoDB : collection thread-safe
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();                // SaveChangesAsync (Q2)

// ---------- TP4 – Services (règles métier et requêtes LINQ) ----------
// Scoped, comme les DbContext dont ils dépendent (Q5 : jamais Singleton).
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IGenreService, GenreService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IRentalService, RentalService>();

// ---------- TP4 II – Identity (contexte dédié, base CinemaIdentityDb) ----------
builder.Services.AddDbContext<AppIdentityDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("IdentityConnection")));

builder.Services.AddDefaultIdentity<ApplicationUser>(o => o.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>()
    .AddErrorDescriber<FrenchIdentityErrorDescriber>();
builder.Services.AddRazorPages();

// Politique de mot de passe
builder.Services.Configure<IdentityOptions>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = true;
    o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true;
    o.Password.RequireNonAlphanumeric = false;
    o.User.RequireUniqueEmail = true;
});

var app = builder.Build();

// Rôles Admin / Customer + compte administrateur (mot de passe lu dans User Secrets)
try
{
    await IdentitySeeder.SeedAsync(app.Services, app.Configuration, app.Logger);
}
catch (Exception ex)
{
    app.Logger.LogWarning("Seed Identity impossible (base CinemaIdentityDb migrée ?) : {Message}", ex.Message);
}

// Index MongoDB (pas de migrations en NoSQL) – non bloquant si MongoDB n'est pas démarré
try
{
    await app.Services.GetRequiredService<IReviewRepository>().EnsureIndexesAsync();
}
catch (Exception ex)
{
    app.Logger.LogWarning("MongoDB indisponible au démarrage : {Message}", ex.Message);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// L'ORDRE COMPTE (Q7) : d'abord « qui est l'utilisateur ? » (cookie -> HttpContext.User),
// ensuite « a-t-il le droit ? ».
app.UseAuthentication();
app.UseAuthorization();

// MapControllers() : active le routage PAR ATTRIBUTS ([Route], [HttpGet("...")]).
// Indispensable pour MovieController, GenreController et CustomerController qui sont routés par attributs.
app.MapControllers();

// TP1 – version "routage conventionnel" de ByRelease (Q1 à Q3).
// Elle n'est plus utilisée depuis que MovieController est routé par attributs (Q4) :
// un contrôleur décoré par [Route] n'est JAMAIS atteint par une route conventionnelle.
// app.MapControllerRoute(
//     name: "release",
//     pattern: "Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}",
//     defaults: new { controller = "Movie", action = "ByRelease" });

// MapControllerRoute() : routage CONVENTIONNEL, utilisé par HomeController.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Pages Razor d'Identity : /Identity/Account/Login, Register, Logout…
app.MapRazorPages();

app.Run();
