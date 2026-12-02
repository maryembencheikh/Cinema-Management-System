using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using tp1.Data;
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

var app = builder.Build();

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

app.Run();
