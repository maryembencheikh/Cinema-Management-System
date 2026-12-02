# Cinema Management System – TP Frameworks de développement (.NET)

Application ASP.NET Core MVC (.NET 10) de gestion d'un cinéma : catalogue de films, location, avis clients et comptes utilisateurs.
Les quatre TP ont été réalisés dans cette même application, chaque TP enrichissant le précédent.

## Contenu du dépôt par TP

| TP | Sujet | Code | Réponses aux questions |
|---|---|---|---|
| **TP1** | ASP.NET Core MVC, routage, ViewModels, vues Razor | version [`tp1-tp3`](../../tree/tp1-tp3) | [REPONSES.md – TP1](REPONSES.md#tp1--aspnet-core-mvc-et-routage) |
| **TP2** | Entity Framework Core, migrations, CRUD, tri et pagination | version [`tp1-tp3`](../../tree/tp1-tp3) | [REPONSES.md – TP2](REPONSES.md#tp2--entity-framework-core--crud) |
| **TP3** | Relations, seed data, deux DbContext, MongoDB | version [`tp1-tp3`](../../tree/tp1-tp3) | [REPONSES.md – TP3](REPONSES.md#tp3--relations-seed-data-deux-dbcontext-mongodb) |
| **TP4** | Architecture en couches, Repository générique, LINQ, ASP.NET Core Identity | version [`tp4`](../../tree/tp4) (branche `main`) | **[TP4_REPONSES.md](TP4_REPONSES.md) – Q1 à Q11** |

Le tag `tp1-tp3` correspond à l'état du projet à la fin du TP3. Le tag `tp4` correspond à la solution complète du TP4.
L'historique des commits du TP4 suit les parties du sujet : partie I, partie II, partie II.5, puis les réponses.

## Architecture (TP4)

```
Controller  ->  Service  ->  Repository  ->  DbContext
```

| Dossier | Rôle |
|---|---|
| `Controllers/` | MVC : Movie, Genre, Customer, Rental, UserManagement, Linq, Home |
| `Services/` | Règles métier et requêtes LINQ (IMovieService, IGenreService, ICustomerService, IRentalService) |
| `Repositories/` | Accès aux données : `IGenericRepository<T>`, `IMovieRepository`, `IReviewRepository` (MongoDB), `IUnitOfWork` |
| `Data/` | `CatalogDbContext`, `RentalDbContext`, `AppIdentityDbContext`, seed des rôles et du compte admin |
| `Models/`, `ViewModels/` | Entités et modèles de vues |
| `Areas/Identity/Pages/` | Pages Register (avec la ville), Login, Logout, AccessDenied |

| Stockage | Base | Contenu |
|---|---|---|
| SQL Server | `CinemaDb` | Films, genres |
| SQL Server | `RentalDb` (schéma `rental`) | Clients, abonnements, locations |
| SQL Server | `CinemaIdentityDb` | Utilisateurs et rôles (tables `AspNet*`) |
| MongoDB | `CinemaReviews` | Avis clients |

## Lancer le projet

Prérequis : .NET SDK 10, SQL Server (instance locale `.`), outil `dotnet-ef`. MongoDB est facultatif.

```bash
# 1. Créer les trois bases SQL Server
dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext

# 2. Mot de passe du compte administrateur (stocké hors du dépôt, dans User Secrets)
dotnet user-secrets set "AdminAccount:Password" "<mot-de-passe-admin>"

# 3. (Facultatif) MongoDB pour les avis
docker run -d --name cinema-mongo -p 27017:27017 mongo:7

# 4. Lancer l'application
dotnet run
```

Le mot de passe doit contenir au moins 8 caractères, une majuscule, une minuscule et un chiffre.
Si votre instance SQL Server n'est pas `.`, adaptez les chaînes de connexion dans `appsettings.json`.

Au premier démarrage, les rôles `Admin` et `Customer` sont créés, ainsi que le compte administrateur `admin@cinema.tn`, avec le mot de passe défini à l'étape 2.

## Parcours principal

| Utilisateur | Accès |
|---|---|
| Anonyme | Catalogue des films et des genres, détails d'un film, inscription et connexion |
| Client (rôle `Customer`) | Louer un film, « Mes locations », détail de ses locations, avis |
| Administrateur (rôle `Admin`) | Création, modification et suppression des films et genres, clients, liste des utilisateurs, page « Requêtes LINQ » |
