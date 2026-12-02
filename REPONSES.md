# TP Frameworks .NET – Réponses aux questions

Application unique `tp1` (ASP.NET Core MVC, .NET 10) qui regroupe les TP1, TP2, TP3 et TP4.

| Stockage | Base | Contenu | Accès |
|---|---|---|---|
| SQL Server | `CinemaDb` | Catalogue : `Movie`, `Genre` | `CatalogDbContext` (appelé `ApplicationDbContext` jusqu'au TP3) |
| SQL Server | `RentalDb` (schéma `rental`) | Location : `Customer`, `MembershipType`, `Rental` | `RentalDbContext` |
| SQL Server | `CinemaIdentityDb` | Utilisateurs et rôles : tables `AspNet*` | `AppIdentityDbContext` (TP4) |
| MongoDB | `CinemaReviews.reviews` | Avis clients | `ReviewRepository` (MongoDB.Driver) |

## Lancer le projet

```bash
# 1. Bases SQL Server (instance locale "." – adapter appsettings.json si besoin)
dotnet ef database update --context CatalogDbContext
dotnet ef database update --context RentalDbContext
dotnet ef database update --context AppIdentityDbContext

# 2. Mot de passe du compte administrateur (jamais dans le code : User Secrets)
dotnet user-secrets set "AdminAccount:Password" "<mot-de-passe-admin>"

# 3. MongoDB (optionnel : sans lui, les pages fonctionnent mais les avis sont indisponibles)
docker run -d --name cinema-mongo -p 27017:27017 mongo:7

# 4. Application
dotnet run
```

Au démarrage, les rôles `Admin` et `Customer` sont créés, ainsi que le compte `admin@cinema.tn` (e-mail défini dans `appsettings.json`, mot de passe lu dans User Secrets).

Historique des migrations :

- `Migrations/Catalog` : InitialCreate → SeedGenres → AddGenreToMovie → AddIsAvailableToMovie → CatalogV2 → SeedCatalog → AddRowVersionToMovie (TP4)
- `Migrations/Rental` : InitialRental → AddMembershipType → SeedRental
- `Migrations/Identity` : InitialIdentity (TP4)

---

## TP1 – ASP.NET Core MVC et routage

### Q1 – Route `Movie/released/2020/03` (action `ByRelease`)

**Routage conventionnel** (dans `Program.cs`, conservé en commentaire) :

```csharp
app.MapControllerRoute(
    name: "release",
    pattern: "Movie/released/{year}/{month}",
    defaults: new { controller = "Movie", action = "ByRelease" });
```

Cette route doit être déclarée **avant** la route `default`, car les routes conventionnelles sont essayées dans l'ordre.

**Routage par attribut** (version finale, dans `MovieController`) :

```csharp
[HttpGet("released/{year}/{month}")]
public IActionResult ByRelease(int year, int month) => Content($"Films sortis en {month}/{year}");
```

### Q2 – `/Movie/released/2020` sans le mois

Avec `{month}` obligatoire, l'URL ne correspond à aucune route et l'on obtient une **404**.
La route `default` ne la rattrape pas non plus : elle interprète l'URL comme `controller=Movie`, `action=released` et `id=2020`. Or il n'existe aucune action `released`.

Pour rendre le mois optionnel :

- on ajoute `?` au paramètre : `{month?}` ;
- on le déclare nullable dans l'action : `int? month`. Sinon il vaudrait `0`, et l'on ne pourrait pas distinguer « pas de mois » de « mois 0 ».

### Q3 – Contraintes

```
released/{year:int:length(4)}/{month:int:range(1,12)?}
```

- `/Movie/released/2020/03` donne **200**.
- `/Movie/released/20/03` donne **404**, à cause de `length(4)`.
- `/Movie/released/2020/13` donne **404**, à cause de `range(1,12)`.
- `/Movie/released/abcd` donne **404**, à cause de `int`.

Une contrainte non respectée ne produit pas d'erreur de validation : la route **ne correspond simplement pas**.

### Q4 – Routage par attributs, `MapControllers()` et `MapControllerRoute()`

`MovieController`, `GenreController` et `CustomerController` sont décorés par `[Route("Movie")]` (etc.). Leurs actions portent `[HttpGet("...")]` ou `[HttpPost("...")]`.

- **`app.MapControllers()` est indispensable** : c'est lui qui enregistre les routes déclarées par attributs. Sans lui, `/Movie` renvoie une 404.
- **`app.MapControllerRoute()`** enregistre une route **conventionnelle** (un modèle global d'URL). Elle reste utile pour `HomeController`, qui n'a pas d'attribut.
- Un contrôleur routé par attribut **n'est jamais atteint** par une route conventionnelle. C'est pourquoi la route conventionnelle `release` a été mise en commentaire.

| Critère | Routage par attributs | Routage conventionnel |
|---|---|---|
| Lisibilité | L'URL est écrite juste au-dessus de l'action | Il faut aller lire `Program.cs` |
| Granularité | URL sur mesure par action (`released/{year}/{month?}`), contraintes et verbes HTTP précis | Un même modèle pour tous les contrôleurs, les exceptions demandent des routes spécifiques ordonnées |
| Maintenance | Renommer une action ne change pas l'URL ; risque de duplication du préfixe (d'où `[Route]` au niveau du contrôleur) | Règle centralisée, peu de code, mais l'URL dépend du nom de la classe et de la méthode |
| API vs vues | Standard pour les API REST (`[ApiController]` l'exige) | Bien adapté aux sites MVC classiques `{controller}/{action}/{id?}` |
| Ordre | Pas d'ordre à gérer (priorité calculée selon la spécificité) | L'ordre de déclaration compte : une route générique placée trop tôt masque les autres |

### Q5 – ViewModel `MovieCustomerViewModel`

Une vue Razor ne peut déclarer **qu'une seule directive `@model`** : elle est compilée en une classe `RazorPage<TModel>` avec un seul type `TModel`. Le contrôleur ne transmet d'ailleurs qu'un seul objet avec `View(model)`.

On ne peut donc pas écrire `@model Movie` et `@model List<Customer>` dans la même vue.

Le ViewModel résout ce problème : il regroupe dans **un seul objet fortement typé** toutes les données dont la vue a besoin (`Movie` et `List<Customer>`).
On garde ainsi l'IntelliSense et la vérification à la compilation, sans passer par `ViewBag` (non typé). On découple aussi la vue des entités de la base.

Page : `/Movie/MovieCustomers/{id}`. Elle affiche le film, puis les clients qui l'ont loué, lus dans la base `RentalDb`.

### Q6 – `CustomerDetails(int id)`

`/Movie/CustomerDetails/1` renvoie « Amal Ben Salah ».
`/Movie/CustomerDetails/99` renvoie « Client introuvable ».

### Q7 – Interfaces Razor liste et détails

- **Liste** (`Views/Movie/Index.cshtml`) : tableau centré, bien espacé, avec lignes alternées et colonnes ID, Nom (lien vers les détails), Genre, Image et Statut.
- **Détails** (`Views/Movie/Details.cshtml`) : affiche à gauche, fiche alignée à droite (grille CSS `dt`/`dd`).

---

## TP2 – Entity Framework Core & CRUD

- **Configuration** : `ApplicationDbContext` (avec `DbContextOptions<T>` générique), chaîne `DefaultConnection`, enregistrement par `AddDbContext`.
- **Migrations** : `InitialCreate`, `SeedGenres` et `AddGenreToMovie`.
- **`GenreController`** : contexte injecté, `Index` en `AsNoTracking`, `Create` avec `[Bind("Name")]` et `[ValidateAntiForgeryToken]`.
- **CRUD Movie** :
  - `Index` utilise `Include(m => m.Genre)` ;
  - `Create` et `Edit` proposent une liste déroulante des genres (`SelectList`) ;
  - `Delete` affiche une page de confirmation (GET), puis supprime (POST, `ActionName("Delete")`).
- **Tri et pagination** : `/Movie?sortOrder=name_desc&page=2&pageSize=5`. Les en-têtes ID, Nom et Genre sont cliquables (bascule asc/desc), avec navigation Précédent/Suivant.

**Ce qu'EF Core envoie réellement** : avec `LogTo`, une page de la liste génère un `SELECT COUNT(*)`, puis un `SELECT … INNER JOIN Genres … ORDER BY … OFFSET @p ROWS FETCH NEXT @p ROWS ONLY`. La pagination est donc faite **par SQL Server**, et non en mémoire.

**Sécurité** :

- `[ValidateAntiForgeryToken]` protège contre le CSRF : un POST sans jeton reçoit une **400**.
- L'encodage HTML par défaut de Razor protège contre le XSS.
- `[Bind]` empêche le sur-postage : par exemple, `IsAvailable` ne peut pas être forcé à la création.

### Partie avancée 1 – Deux DbContext

`RentalDbContext` pointe sur la base `RentalDb` (chaîne `DefaultConnection2`), avec le schéma par défaut `rental`.
Comportements observés :

- Chaque contexte a **son propre historique** (`__EFMigrationsHistory` dans chaque base) et son propre snapshot.
- Dès qu'il y a deux contextes, l'option `--context` devient obligatoire. Sans elle : « More than one DbContext was found ».
- **Aucune clé étrangère ni navigation entre les deux bases** : `Rental.MovieId` est une référence *logique*. EF ne peut ni faire de jointure `Include` entre les deux, ni garantir l'intégrité.
  La page `MovieCustomers` compose donc deux requêtes, une par base.
- `SaveChanges` sur un contexte n'engage pas l'autre : **il n'y a pas de transaction commune** (voir TP3 §4.2).

### Partie avancée 2 – MongoDB

Voir TP3 §5 ci-dessous.

---

## TP3 – Relations, Seed Data, deux DbContext, MongoDB

### 1. Finalisation des bases

- `Customer` n'a jamais été dans le catalogue. Il vit uniquement dans `RentalDbContext`, avec `MembershipType` et `Rental`.
- La migration **CatalogV2** fait passer la clé de `Genre` de `int` à `Guid`, pour les besoins du seed JSON.
- EF génère des `AlterColumn int → uniqueidentifier`, que SQL Server **refuse** : on ne peut pas convertir une colonne `IDENTITY` qui est aussi une clé primaire référencée.
  La migration a donc été réécrite à la main en `DropTable` / `CreateTable`. Les données sont réinjectées par `SeedCatalog`.

**Relations configurées en API Fluent et choix du `DeleteBehavior`** :

| Relation | DeleteBehavior | Pourquoi |
|---|---|---|
| Genre 1–N Movie | `Restrict` | Supprimer un genre ne doit pas effacer silencieusement ses films. La suppression est refusée : « Impossible de supprimer… ». |
| MembershipType 1–N Customer | `Restrict` | Un type d'abonnement encore utilisé ne doit pas disparaître. |
| Customer 1–N Rental | `Cascade` | L'historique de locations n'a pas de sens sans le client. |

### 2. Clients : affichage et ajout

`/Customer?mode=include` et `/Customer?mode=select` affichent le SQL produit par `ToQueryString()` dans la page. Le même SQL apparaît aussi dans la console (`LogTo(Console.WriteLine)`, activé en Development).

**Méthode 1 : `Include`**

```sql
SELECT [c].[Id], [c].[Email], [c].[MembershipTypeId], [c].[Name],
       [m].[Id], [m].[DiscountPercent], [m].[Name]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

**Méthode 2 : `Select` vers `CustomerListItemViewModel`**

```sql
SELECT [c].[Id], [c].[Name], [c].[Email], [m].[Name] AS [MembershipName], [m].[DiscountPercent]
FROM [rental].[Customers] AS [c]
INNER JOIN [rental].[MembershipTypes] AS [m] ON [c].[MembershipTypeId] = [m].[Id]
ORDER BY [c].[Name]
```

**Ce qu'on remarque** :

- Les deux requêtes font **une seule jointure**. Il n'y a pas de problème N+1.
- `Include` ramène **toutes les colonnes** des deux tables (clés incluses) et matérialise des entités complètes.
- `Select` ne ramène **que les 5 colonnes utiles**, avec des alias. Cela fait moins de données transférées, et les objets produits ne sont pas des entités : ils ne sont donc jamais suivis par le contexte.
- Comme la FK est obligatoire (`int`, non nullable), EF utilise un `INNER JOIN`. Avec une FK nullable, il produirait un `LEFT JOIN`.

**Effet de `AsNoTracking()`** :

- Les entités chargées ne sont **pas enregistrées dans le Change Tracker**. On évite le snapshot des valeurs d'origine et la résolution d'identité, ce qui rend la requête plus rapide et moins gourmande en mémoire.
- En contrepartie, modifier ces objets puis appeler `SaveChanges()` **n'a aucun effet**.
- À utiliser pour toutes les lectures seules (listes, détails).
- Le SQL envoyé est **identique** avec ou sans `AsNoTracking`. La différence est uniquement côté .NET.

**`ViewBag.Errors` (ModelState)** :

`ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)` aplatit toutes les erreurs de toutes les propriétés en une liste de chaînes. La vue l'affiche en liste à puces en haut du formulaire.

Exemple obtenu en envoyant un nom vide, l'email `pasunemail` et aucun abonnement :

- Le nom du client est obligatoire. (`[Required]`)
- L'adresse email n'est pas valide. (`[EmailAddress]`)
- Veuillez choisir un type d'abonnement. (`[Range]`)

ModelState contient deux types d'erreurs :

- les erreurs de **liaison** : par exemple, du texte saisi dans un champ `int` donne « La valeur « abc » n'est pas valide… ». Ces messages sont traduits dans `Program.cs` via `ModelBindingMessageProvider` ;
- les erreurs de **validation** (attributs).

Contrairement à `asp-validation-for`, qui affiche chaque erreur sous son champ, cette liste donne un **résumé global**. C'est l'équivalent de `asp-validation-summary="All"`.

La validation JavaScript côté client n'est volontairement pas chargée sur ce formulaire : c'est ce qui permet d'observer les erreurs renvoyées par le serveur.

### 3. Seed Data

- Les genres sont lus depuis `Data/Seed/genres.json`, copié dans `bin/` grâce au `.csproj` (`CopyToOutputDirectory`). Leurs `Guid` sont fixes.
- Seuls les scalaires sont passés à `HasData` (jamais `Genre` ou `Movies`).
- Huit films sont semés, assez pour tester la pagination par 5. Côté location, on sème trois `MembershipType` et deux `Customer`.
- Chaque contexte sème ses propres tables. Les migrations `SeedCatalog` et `SeedRental` contiennent des `InsertData` **figés**.
  Modifier le seed génère ensuite un `UpdateData` ou un `DeleteData`.

### 4.1 Ajout d'un film

`MovieController.Create` (GET + POST) :

- liste déroulante des genres lue depuis `ApplicationDbContext` ;
- `[Required]` et `[StringLength(100, MinimumLength = 2)]` avec messages en français ;
- `IsAvailable = true` forcé par le contrôleur, absent du `[Bind]` ;
- `[ValidateAntiForgeryToken]`, puis redirection vers `Index` ;
- la liste affiche le **nom** du genre, grâce à `Include`.

### 4.2 Location d'un film : opération sur deux bases

`Services/RentalService.cs`. Une transaction SQL locale ne couvre **qu'une connexion, donc qu'une base**. Mettre `IsAvailable = false` dans `CinemaDb` et insérer un `Rental` dans `RentalDb` **n'est pas atomique** : si la seconde écriture échoue, la base reste incohérente (film « loué » sans location).

La location est sécurisée en trois temps :

1. **Concurrence optimiste**
   ```csharp
   _catalog.Movies.Where(m => m.Id == id && m.IsAvailable)
                  .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsAvailable, false));
   ```
   Cela produit `UPDATE … WHERE Id = @id AND IsAvailable = 1`. Si deux clients louent en même temps, **un seul** obtient « 1 ligne modifiée ». L'autre reçoit « Ce film n'est plus disponible ».
2. **Insertion du `Rental`** dans `RentalDb`.
3. **Compensation** : si l'étape 2 lève une exception, on **annule l'étape 1** (`IsAvailable = true`) et on renvoie un message d'erreur, affiché dans la vue Details.

Le bouton « Louer » (POST + jeton anti-falsification) n'est affiché que si `IsAvailable` est vrai.

Pour aller plus loin, on pourrait utiliser une transaction distribuée (MSDTC, peu portable) ou le pattern **Outbox / Saga**, avec une file de messages et des réessais.

### 5. MongoDB : avis des clients

`Models/Review.cs` et `Services/ReviewService.cs` :

- tous les avis d'un film : `Find(r => r.MovieId == id).SortByDescending(r => r.CreatedAt)` ;
- insertion : `InsertOneAsync` ;
- moyenne : pipeline d'agrégation `$match` + `$group` avec `$avg` et `$count`, **calculée par le serveur** MongoDB ;
- `MovieController.Details` charge le film (SQL Server), puis ses avis et sa note (MongoDB). Il les transmet via `MovieDetailsViewModel`, avec un formulaire « Donner un avis ».

**Changements observés par rapport à SQL Server / EF Core** :

| Aspect | SQL Server + EF Core | MongoDB |
|---|---|---|
| Schéma | Fixe, défini par le modèle et appliqué par migration | **Sans schéma imposé** : chaque document a sa propre forme. `tags`, `spoiler` et `language` n'existent que s'ils sont renseignés (`[BsonIgnoreIfNull]`). `[BsonIgnoreExtraElements]` tolère des champs inconnus. |
| Migrations | `dotnet ef migrations add` / `database update`, historique versionné | **Aucun outil de migration**. La base et la collection sont créées au premier insert. Seuls les **index** se créent par code (`EnsureIndexesAsync` au démarrage). L'évolution du format est gérée par l'application (champs optionnels, valeurs par défaut). |
| Relations | Clés étrangères, `Include`, jointures, `DeleteBehavior` | **Pas de jointure ni de FK** : `movieId` est une référence logique, non vérifiée. On privilégie l'imbrication (tags dans le document) ou des requêtes séparées. Supprimer un film ne supprime pas ses avis. |
| Transactions | ACID multi-tables via `SaveChanges` | Atomicité garantie **par document**. Les transactions multi-documents existent, mais exigent un *replica set* et ont un coût. **Aucune transaction possible entre MongoDB et SQL Server.** |
| Requêtes | LINQ traduit en SQL | API Builders / LINQ du driver, pipeline d'agrégation (`$match`, `$group`, `$avg`) |
| Identifiants | `int IDENTITY` ou `Guid` | `ObjectId` généré par le driver (`[BsonId]`) |
| Outils | SSMS, `dotnet ef`, Server Explorer | `mongosh`, MongoDB Compass. Pas de DbContext ni de Change Tracker : chaque appel est une opération explicite. |
| Disponibilité | La page dépend de la base | L'application reste utilisable si MongoDB est arrêté : timeout de 3 s, message « service d'avis indisponible ». |

**Choix de MongoDB pour les avis** : les données sont semi-structurées, surtout lues, rarement modifiées et sans relation forte. Le modèle document s'y prête bien. Le catalogue et la location, eux, ont besoin d'intégrité référentielle et de transactions : ils restent dans SQL Server.

---

## TP4 – Architecture en couches, Repository générique et Identity

Fil conducteur : « Un utilisateur connecté loue un film disponible ; l'administrateur gère le catalogue. »

### I.1 Arborescence

```
Controllers/   MovieController, GenreController, CustomerController, RentalController,
               UserManagementController, LinqController, HomeController
Models/        Movie, Genre, Customer, Rental, Review, ApplicationUser, Roles…
ViewModels/    MovieListItemVm, PagedResult<T>, RentalHistoryItemVm, RentalDetailsVm…
Data/          CatalogDbContext, RentalDbContext, AppIdentityDbContext, IdentitySeeder
Repositories/  IGenericRepository<T>, GenericRepository<T>, IMovieRepository, MovieRepository,
               IReviewRepository, ReviewRepository, IUnitOfWork, UnitOfWork
Services/      IMovieService, IGenreService, ICustomerService, IRentalService (+ implémentations)
Views/         … + Areas/Identity/Pages/Account (Register, Login, Logout, AccessDenied)
```

Règle respectée : **Controller → Service → Repository → DbContext**. Aucun contrôleur ne reçoit de `DbContext`.

### I.2 Repository générique

`IGenericRepository<T>` propose `GetAllAsync`, `GetByIdAsync`, `FindAsync(Expression<Func<T,bool>>)`, `AddAsync`, `Update` et `Remove`.
Il propose aussi `Query()`, qui renvoie un `IQueryable<T>` en `AsNoTracking`. Les services y ajoutent leurs `Where`, `OrderBy` et `Select`.

```csharp
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
```

### Q1 – L'`InvalidOperationException` à la résolution du repository

> **En bref :** le conteneur d'injection ne connaît que `CatalogDbContext` et `RentalDbContext`, pas la classe de base `DbContext`. Il ne peut donc pas construire un repository qui demande un `DbContext`, et il ne saurait de toute façon pas lequel des deux choisir. Solution : le repository reçoit les deux contextes et prend celui qui contient l'entité.

**Première version** : `GenericRepository<T>(DbContext context)`. Au lancement, on obtient :

```
System.InvalidOperationException: Unable to resolve service for type
'Microsoft.EntityFrameworkCore.DbContext' while attempting to activate
'tp1.Repositories.GenericRepository`1[tp1.Models.Genre]'.
```

**Pourquoi ?**

- `AddDbContext<CatalogDbContext>()` et `AddDbContext<RentalDbContext>()` enregistrent **les types concrets**, jamais la classe de base `DbContext`. Le conteneur ne sait donc pas quoi injecter quand on lui demande un `DbContext`.
- Même si l'on enregistrait `DbContext`, on ne pourrait le relier qu'**à un seul** des deux contextes. Si on le reliait au catalogue, `GenericRepository<Customer>` échouerait à son tour, car `Customer` ne fait pas partie du modèle de `CatalogDbContext` : il n'existe que dans `RentalDbContext`.
- Le conteneur ne peut pas deviner dans quelle base se trouve chaque entité.
- En Development, l'erreur apparaît **dès le démarrage**, car la validation des services est activée. Sinon, elle apparaît à la première requête qui utilise le repository.

**Solution retenue** : le repository générique reçoit **les deux contextes** et garde celui dont le modèle contient `T`.

```csharp
public GenericRepository(CatalogDbContext catalog, RentalDbContext rental)
    : this(SelectContext(catalog, rental)) { }

private static DbContext SelectContext(CatalogDbContext catalog, RentalDbContext rental)
{
    if (catalog.Model.FindEntityType(typeof(T)) is not null) return catalog;  // Movie, Genre
    if (rental.Model.FindEntityType(typeof(T)) is not null) return rental;    // Customer, Rental…
    throw new InvalidOperationException($"L'entité {typeof(T).Name} n'appartient à aucun DbContext.");
}
```

**Justification par rapport aux alternatives** :

| Solution | Avantage | Inconvénient |
|---|---|---|
| **Choix du contexte selon l'entité** (retenue) | Une seule ligne d'enregistrement, comme demandé. Les services écrivent simplement `IGenericRepository<Movie>`, sans savoir dans quelle base se trouve l'entité. | Les deux contextes sont instanciés (c'est peu coûteux : la connexion ne s'ouvre qu'à la première requête). Une entité inconnue n'est détectée qu'à l'exécution. |
| Paramètre `TContext` : `GenericRepository<T, TContext>` | Explicite et vérifié à la compilation. | Chaque service doit écrire `IGenericRepository<Movie, CatalogDbContext>`. Le détail technique « quelle base ? » remonte alors dans la couche métier. |
| Un repository par contexte (`CatalogRepository<T>`, `RentalRepository<T>`) | Simple à comprendre. | Code dupliqué, deux enregistrements, et le service doit toujours choisir le bon repository. |

`MovieRepository`, qui connaît déjà son contexte, utilise un constructeur protégé : `base(catalogDbContext)`.

### Q2 – Où appeler `SaveChangesAsync()` ?

> **En bref :** ni dans le repository, ni directement dans le service, mais dans une **Unit of Work**, que le service appelle une fois l'opération métier terminée.

Dans une classe dédiée, l'**Unit of Work** (`IUnitOfWork.SaveChangesAsync()`). Le **service** l'appelle une seule fois, à la fin de l'opération métier.

- **Pas dans le repository** : chaque `Add` ou `Update` serait enregistré tout de suite. Une opération qui modifie plusieurs entités ne pourrait plus être validée en une fois. Par ailleurs, le repository ne sait pas quand l'opération métier est terminée.
- **Pas directement dans le service** : il faudrait injecter le `DbContext` dans le service, ce qui casse la règle Service → Repository → DbContext.
- **Unit of Work** : les repositories se contentent d'enregistrer les changements dans le Change Tracker. Le service décide du moment de la validation, et un seul `SaveChanges` envoie tous les changements de la requête, dans une transaction.
  Cela fonctionne parce que l'Unit of Work et les repositories partagent la **même instance scoped** du `DbContext`.

Notre `UnitOfWork` enregistre les deux contextes. Ce sont deux bases : l'ensemble **n'est pas atomique**. C'est pourquoi la location gère explicitement une compensation (voir II.5).

### I.3 Repositories spécifiques et Q3

`IMovieRepository : IGenericRepository<Movie>` ajoute :

- `GetByGenreAsync(Guid genreId)` et `GetAvailableAsync()`, avec `Include(m => m.Genre)` (eager loading) ;
- `GetWithGenreAsync(id)` ;
- `SetAvailableAsync(id)`, utilisé pour la compensation.

**Q3 – Pourquoi `IReviewRepository` (MongoDB) n'hérite pas de `IGenericRepository<T>` ?**

> **En bref :** le repository générique est fait pour EF Core (requêtes `IQueryable` traduites en SQL, suivi des modifications, `SaveChanges`). MongoDB ne fonctionne pas ainsi : hériter obligerait à implémenter des méthodes qui n'ont pas de sens.

`IGenericRepository<T>` est un contrat pensé pour **EF Core** :

- `Query()` renvoie un `IQueryable` traduit en SQL ;
- `Update` et `Remove` ne font que marquer l'entité dans le Change Tracker, en attendant le `SaveChanges` de l'Unit of Work ;
- l'identifiant est une clé EF (`int`, `Guid`).

Avec le driver MongoDB, il n'y a **ni DbContext, ni Change Tracker, ni SaveChanges**. Chaque appel (`InsertOneAsync`, `Find`) s'exécute immédiatement, l'identifiant est un `ObjectId`, et les calculs passent par un pipeline d'agrégation (`$match`, `$group`).

Hériter du générique obligerait à implémenter des méthodes qui n'ont pas de sens : un `Update` qui n'attend aucun `SaveChanges`, l'Unit of Work qui ignore MongoDB… On romprait la promesse du contrat (principe de substitution de Liskov).
`IReviewRepository` est donc une interface dédiée, qui ne contient que les opérations utiles : `GetByMovieAsync`, `AddAsync`, `GetRatingSummaryAsync` et `EnsureIndexesAsync`.

### I.4 et I.5 – Services et requêtes LINQ

Toutes les requêtes sont dans les **services**, en syntaxe méthode, et sont construites sur `repository.Query()`. La page **`/Linq`** (Admin) affiche le résultat de chacune.

| N° | Méthode | Opérateurs |
|---|---|---|
| 1 | `MovieService.GetByGenreNameAsync(genreName)` | `Where` (insensible à la casse) + `OrderBy` |
| 2 | `MovieService.GetAllSortedByNameThenGenreAsync()` | `OrderBy(Name).ThenBy(Genre.Name)` |
| 3 | `MovieService.GetByGenreIdAsync(genreId)` | via `IMovieRepository.GetByGenreAsync` |
| 4 | `MovieService.GetAvailableByGenrePagedAsync(genreId, sort, page, size)` | `Where` + `OrderBy` + `Skip` + `Take` |
| 5 | `MovieService.GetMovieListAsync()` | `Select` vers `MovieListItemVm` (Name, GenreName, IsAvailable) |
| 6 | `MovieService.GetMovieCountByGenreAsync()` | `GroupBy` + `Count` + `OrderByDescending` |
| 7 | `MovieService.SearchAsync(keyword, genreId, onlyAvailable)` | `Where` chaînés sur `IQueryable` |
| 8 | `GenreService.CanDeleteGenreAsync(genreId)` | `Any` + `All` |
| 9 | `RentalService.GetLastRentalsAsync(customerId, n)` | `OrderByDescending` + `Take` |
| 10 | `RentalService.GetMostRentedMoviesAsync(top)` | `GroupBy` + `Count` + `Take` |
| 11 | `RentalService.GetNeverRentedMoviesAsync()` | `Distinct` + `Contains` (deux contextes) |
| 12 | `RentalService.GetAverageRentalsPerCustomerAsync()` | `Count` + `Average` |

Remarques :

- **(6)** Un `GroupBy` sur les films ne voit pas les genres vides. On compte donc par `GroupBy(GenreId)`, puis on part de **tous** les genres : un genre sans film obtient 0.
- **(7)** Chaque filtre n'est ajouté que s'il est renseigné. Le `Where` final est unique et utilise `LOWER(...) LIKE` (insensible à la casse). La recherche est aussi utilisée sur la page `/Movie`.
- **(8)** `Any` vérifie que le genre existe, et `All(m => m.GenreId != id)` vérifie qu'aucun film ne lui appartient. La suppression d'un genre est refusée avec un message si la méthode renvoie `false`.
- **(11)** Les identifiants loués sont lus dans `RentalDb`, puis on interroge `CinemaDb` avec `WHERE Id NOT IN (...)`. En mémoire, on écrirait l'équivalent `allIds.Except(rentedIds)`.
- **(12)** `Select(c => (double?)c.Rentals.Count()).AverageAsync()` : les clients sans location comptent pour 0, et une base sans client renvoie 0 (pas d'exception).

**SQL réellement généré pour la requête n°4** (`ToQueryString()`, page 1, 2 films par page, genre Science-fiction) :

```sql
DECLARE @genreId uniqueIdentifier = '3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c';
DECLARE @p int = 0;
DECLARE @p0 int = 2;

SELECT [m0].[Id], [m0].[Name], [g].[Name] AS [GenreName], [m0].[IsAvailable]
FROM (
    SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name]
    FROM [Movies] AS [m]
    WHERE [m].[GenreId] = @genreId AND [m].[IsAvailable] = CAST(1 AS bit)
    ORDER BY [m].[Id]
    OFFSET @p ROWS FETCH NEXT @p0 ROWS ONLY        -- Skip((page-1)*size) et Take(size)
) AS [m0]
INNER JOIN [Genres] AS [g] ON [m0].[GenreId] = [g].[Id]
ORDER BY [m0].[Id]
```

`Skip` devient `OFFSET @p ROWS`, et `Take` devient `FETCH NEXT @p0 ROWS ONLY`. Le filtre, le tri et la pagination sont faits **par SQL Server** : seules 2 lignes reviennent.

**Version volontairement fausse, avec `ToList()` placé trop tôt** :

```csharp
var allMovies = await _movies.Query().Include(m => m.Genre).ToListAsync();   // exécution immédiate
var page = allMovies.Where(m => m.GenreId == genreId && m.IsAvailable)        // en mémoire
                    .OrderBy(m => m.Id).Skip(0).Take(2).ToList();
```

```sql
SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [g].[Id], [g].[Name]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
```

**Ce qui change** :

- Un `IQueryable` n'est qu'une **description** de la requête (exécution différée). Rien n'est envoyé tant qu'on n'appelle pas `ToList`, `Count`, `First`…
  Dans la bonne version, tout ce qui précède `ToListAsync()` est traduit en **un seul SQL**.
- Dans la mauvaise version, `ToListAsync()` déclenche l'exécution **immédiatement**. Le SQL ne contient ni `WHERE`, ni `ORDER BY`, ni `OFFSET` : **tout le catalogue** est chargé, puis filtré, trié et paginé en mémoire par LINQ to Objects.
  Le résultat affiché est le même, mais avec 100 000 films on transférerait 100 000 lignes pour en afficher 2.

### I.6 et Q4 – Un service qui traverse deux contextes

> **En bref :** un `DbContext` = une connexion = une base. EF Core ne sait pas écrire un seul SQL qui lit deux bases à travers deux contextes. On fait donc 2 requêtes (les locations, puis tous les films concernés en une fois avec `IN`), et on les assemble en mémoire. Il ne faut surtout pas faire une requête par location (N+1).

`RentalService.GetRentalHistoryAsync(customerId)` renvoie, pour chaque location, le titre du film et la date. C'est la page **Mes locations**.

**Pourquoi un `join` LINQ ne peut pas devenir un seul SQL ?**

- Un `DbContext` correspond à **une** connexion vers **une** base. EF Core traduit une requête LINQ en SQL pour un seul contexte.
- `Rentals` (`RentalDbContext`, base `RentalDb`) et `Movies` (`CatalogDbContext`, base `CinemaDb`) sont deux bases différentes. EF ne peut pas les réunir dans une même instruction SQL.
- Il n'y a d'ailleurs aucune clé étrangère entre les deux bases : `Rental.MovieId` est une référence logique.

**Testé** : nous avons écrit ce `join` dans une action temporaire.

```csharp
var q = rental.Rentals.Join(catalog.Movies, r => r.MovieId, m => m.Id,
                            (r, m) => new { m.Name, r.RentedAt });
await q.ToListAsync();
```

Résultat obtenu à l'exécution :

```
System.InvalidOperationException: Cannot use multiple context instances within a single query execution.
Ensure the query uses a single context instance.
```

**Stratégie en deux requêtes** :

```csharp
// Requête 1 – RentalDb : les locations du client
var rentals = await _rentals.Query()
    .Where(r => r.CustomerId == customerId)
    .OrderByDescending(r => r.RentedAt)
    .ToListAsync();

// Requête 2 – CinemaDb : TOUS les titres nécessaires en une seule fois
var ids = rentals.Select(r => r.MovieId).Distinct().ToList();
var titles = await _movies.Query()
    .Where(m => ids.Contains(m.Id))
    .Select(m => new { m.Id, m.Name })
    .ToDictionaryAsync(m => m.Id, m => m.Name);

// Assemblage en mémoire
return rentals.Select(r => new RentalHistoryItemVm(r.Id, r.MovieId,
           titles.GetValueOrDefault(r.MovieId, "(film supprimé)"), r.RentedAt)).ToList();
```

SQL envoyé (2 requêtes, quel que soit le nombre de locations) :

```sql
-- RentalDb
SELECT [r].[Id], [r].[CustomerId], [r].[MovieId], [r].[RentedAt]
FROM [rental].[Rentals] AS [r]
WHERE [r].[CustomerId] = @customerId
ORDER BY [r].[RentedAt] DESC

-- CinemaDb
SELECT [m].[Id], [m].[Name]
FROM [Movies] AS [m]
WHERE [m].[Id] IN (@ids1, @ids2)
```

**Risque à éviter, le N+1** : boucler sur les locations en chargeant le film de chacune (`foreach (var r in rentals) await _movies.GetByIdAsync(r.MovieId)`).
On ferait alors 1 requête pour les locations, puis **N** requêtes pour les films : 50 locations donnent 51 allers-retours vers la base.
Avec `Contains` (`IN (...)`) et un dictionnaire, on fait **toujours 2 requêtes**. Le même principe est appliqué aux requêtes 9, 10 et 11.

### I.7 et Q5 – MovieService enregistré en singleton

> **En bref :** un singleton vit pendant toute la vie de l'application, alors que le `DbContext` est prévu pour une seule requête (scoped). Le singleton garderait le même `DbContext` pour toutes les requêtes. En Development, l'application refuse de démarrer ; en Production, les requêtes simultanées plantent. C'est une **captive dependency**.

**Test** : on remplace `AddScoped<IMovieService, MovieService>()` par `AddSingleton<IMovieService, MovieService>()`.

- **En Development**, l'application **refuse de démarrer** :

  ```
  System.AggregateException: Some services are not able to be constructed
  (... 'ServiceType: tp1.Services.IMovieService Lifetime: Singleton ImplementationType: tp1.Services.MovieService':
  Cannot consume scoped service 'tp1.Repositories.IMovieRepository' from singleton 'tp1.Services.IMovieService'.)
  ```

  En Development, ASP.NET Core active la validation des portées (`ValidateScopes`) et détecte le problème.

- **En Production**, sans cette validation, l'application démarre. Le singleton est créé **une seule fois** et garde pour toujours le `MovieRepository`, donc le **même `CatalogDbContext`**, pour toutes les requêtes de tous les utilisateurs.
  Avec 30 requêtes simultanées sur `/Movie`, nous avons obtenu **29 erreurs 500** :

  ```
  InvalidOperationException: A second operation was started on this context instance before a previous
  operation completed. This is usually caused by different threads concurrently using the same instance of DbContext.
  ```

  Un `DbContext` n'est **pas thread-safe**. De plus, ce contexte n'est jamais libéré : son Change Tracker grossit et peut renvoyer des données périmées.

**Captive dependency** (dépendance captive) : un service à durée de vie **longue** (singleton) garde « prisonnière » une dépendance à durée de vie **courte** (scoped, prévue pour une seule requête). La dépendance vit alors bien plus longtemps que prévu.
Règle : un service ne doit dépendre que de services de durée de vie **égale ou plus longue**. Les services qui utilisent un `DbContext` sont donc enregistrés en **Scoped**.
`ReviewRepository` peut, lui, rester singleton, car `IMongoCollection` est thread-safe.

### II.1 et Q6 – Où placer Identity ?

> **En bref :** dans un **troisième contexte dédié**, `AppIdentityDbContext`, avec sa propre base. Le catalogue gère les films, la location gère les clients et les locations, et Identity gère les comptes et les droits : chacun garde une seule responsabilité.

**Choix : un troisième contexte dédié, `AppIdentityDbContext : IdentityDbContext<ApplicationUser>`**, dans sa propre base `CinemaIdentityDb` (chaîne `IdentityConnection`).

Chaque contexte garde **une seule responsabilité** :

- `CatalogDbContext` : ce qu'on loue (films, genres) ;
- `RentalDbContext` : qui loue et quand (clients, abonnements, locations) ;
- `AppIdentityDbContext` : **qui se connecte et avec quels droits** (comptes, mots de passe hachés, rôles).

Mettre Identity dans le catalogue ou dans la location mélangerait la sécurité avec des données métier :

- les migrations d'Identity, qui changent avec les versions du package, pollueraient l'historique métier ;
- les droits d'accès à la base ne pourraient pas être séparés ;
- un contexte serait couplé à l'authentification sans raison.

Le contexte dédié peut aussi être réutilisé ou déplacé seul. Il a un coût, que l'on assume : le lien utilisateur ↔ client traverse deux bases (voir Q8).

**`ApplicationUser : IdentityUser`** ajoute deux propriétés :

- `City` (`nvarchar(100)`) ;
- `CustomerId` (`int?`), avec un index **mais sans clé étrangère**. `AspNetUsers` est dans `CinemaIdentityDb` et `Customers` dans `RentalDb` : **SQL Server ne peut pas créer de clé étrangère vers une autre base**. L'intégrité est donc assurée par l'application (`EnsureCustomerForUserAsync`).

Enregistrement (`Program.cs`) :

```csharp
builder.Services.AddDbContext<AppIdentityDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("IdentityConnection")));

builder.Services.AddDefaultIdentity<ApplicationUser>(o => o.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>()
    .AddErrorDescriber<FrenchIdentityErrorDescriber>();   // messages d'erreur en français
builder.Services.AddRazorPages();

builder.Services.Configure<IdentityOptions>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = true;
    o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true;
    o.Password.RequireNonAlphanumeric = false;
    o.User.RequireUniqueEmail = true;
});
```

Le mot de passe `abcdefgh` est refusé avec « Le mot de passe doit contenir au moins un chiffre » et « … au moins une majuscule ».

Migration `InitialIdentity`. Tables créées dans `CinemaIdentityDb` :
`AspNetUsers` (avec `City nvarchar(100) NULL` et `CustomerId int NULL`), `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`.

Les pages **Register, Login, Logout et AccessDenied** sont dans `Areas/Identity/Pages/Account` et remplacent celles du package Identity UI. Le formulaire d'inscription contient le champ **Ville** (`InputModel.City`, vue, `OnPostAsync`).
Toutes les références utilisent `ApplicationUser` : `UserManager<ApplicationUser>`, `SignInManager<ApplicationUser>`, `_LoginPartial`.

### Q7 – Inverser `UseAuthentication()` et `UseAuthorization()`

> **En bref :** l'autorisation s'exécuterait avant que l'utilisateur soit identifié. Tout le monde serait donc vu comme anonyme, et même l'admin connecté serait renvoyé vers la page de connexion.

**Testé** avec `app.UseAuthorization();` placé avant `app.UseAuthentication();`, après connexion en tant qu'admin :

- Sur les pages publiques, le menu affiche bien « Bonjour admin@cinema.tn – Admin ».
- Mais `/Genre/Create` et `/UserManagement` renvoient **302 vers `/Identity/Account/Login`**. Après une nouvelle connexion, on est renvoyé encore vers Login : on ne peut **jamais** atteindre une page protégée, même avec le bon rôle.

**Explication** : le middleware d'autorisation s'exécute alors que le cookie n'a pas encore été lu. `HttpContext.User` est donc vide, l'utilisateur est considéré comme anonyme, et il est redirigé vers la connexion.
Le middleware d'authentification s'exécute ensuite : trop tard pour l'autorisation, mais assez tôt pour que la vue affiche l'utilisateur connecté. D'où ce comportement contradictoire.

Il faut d'abord savoir **qui** est l'utilisateur (authentification), puis vérifier **s'il a le droit** (autorisation).

### II.2 et Q8 – Inscription liée au client

> **En bref :** si la création du client échoue, l'utilisateur existe sans client et ne peut pas louer, car il n'y a pas de transaction commune entre les deux bases. Deux stratégies sont possibles : supprimer l'utilisateur (compensation) ou créer le client plus tard, au besoin (création paresseuse). Nous avons implémenté la création paresseuse, qui est la plus robuste.

À l'inscription (`Register.cshtml.cs`) :

1. `UserManager.CreateAsync(user)` écrit l'utilisateur dans `CinemaIdentityDb` ;
2. on lui ajoute le rôle `Customer` ;
3. `ICustomerService.EnsureCustomerForUserAsync(user, nom)` crée le `Customer` dans `RentalDb`. Son nom est le nom saisi, ou l'e-mail à défaut. L'abonnement est « Standard ». Son `Id` est ensuite stocké dans `ApplicationUser.CustomerId`.

**Si la seconde écriture échoue** (par exemple si `RentalDb` est indisponible), il n'y a **pas de transaction commune** entre les deux bases. L'utilisateur existe sans client : il peut se connecter, mais n'a pas de `CustomerId`, donc pas de location possible. Les données sont incohérentes.

**Deux stratégies** :

| Stratégie | Principe | Limite |
|---|---|---|
| **Compensation** | Si la création du `Customer` échoue, on supprime l'utilisateur (`DeleteAsync`) et on affiche « réessayez ». | La suppression peut elle-même échouer. L'utilisateur perd son inscription à cause d'une panne qui ne le concerne pas. |
| **Création paresseuse** (retenue) | On garde l'utilisateur. Le `Customer` manquant sera créé au moment où on en a besoin, c'est-à-dire à la première location. | Il faut vérifier le lien avant chaque location (une requête rapide). |

**Implémentation retenue : la création paresseuse**, qui est la plus robuste :

- `EnsureCustomerForUserAsync` est **idempotente**. Si le client lié existe, elle renvoie son id. Sinon, elle le crée et met à jour l'utilisateur.
- Elle est appelée **à l'inscription** (cas normal) **et au début de chaque location** (`RentalService.RentAsync`), ce qui répare automatiquement un échec précédent.
- Si elle échoue à l'inscription, l'inscription réussit quand même : un message prévient que la fiche client sera finalisée à la première location. L'erreur est journalisée.
- L'inscription ne dépend donc jamais de la disponibilité de `RentalDb`, et l'incohérence se corrige d'elle-même.

### II.3 Rôles, compte admin et User Secrets

Au démarrage, `IdentitySeeder.SeedAsync` crée les rôles `Admin` et `Customer`, puis le compte administrateur s'ils n'existent pas.

Le mot de passe **n'est ni dans le code, ni dans `appsettings.json`** :

```bash
dotnet user-secrets init                                     # ajoute <UserSecretsId> au .csproj
dotnet user-secrets set "AdminAccount:Password" "<mot-de-passe-admin>"
```

Le secret est stocké **hors du dépôt**, dans `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`. `appsettings.json` ne contient que l'e-mail et la ville de l'admin.
Lecture, via la configuration (qui fusionne `appsettings.json`, User Secrets en Development et variables d'environnement) :

```csharp
var email = config["AdminAccount:Email"];        // appsettings.json
var password = config["AdminAccount:Password"];  // User Secrets (ou variable d'environnement AdminAccount__Password)
if (string.IsNullOrWhiteSpace(password)) { logger.LogWarning("Compte administrateur non créé…"); return; }
```

En production, on définit la variable d'environnement `AdminAccount__Password`. Le code ne change pas.

### II.4 Autorisation

| Ressource | Règle | Mise en œuvre |
|---|---|---|
| Liste et détails des films, liste des genres | Anonyme | `[AllowAnonymous]` sur `Movie.Index`, `Movie.Details`, `Genre.Index` |
| Création, édition, suppression de `Genre` et `Movie` | Rôle `Admin` | `[Authorize(Roles = Roles.Admin)]` |
| Louer un film, Mes locations, détail d'une location | Utilisateur authentifié | `[Authorize]` sur `RentalController` |
| Liste des utilisateurs (e-mail, ville), clients, requêtes LINQ | Rôle `Admin` | `UserManagementController`, `CustomerController`, `LinqController` |

Les boutons « Nouveau film », « Modifier », « Supprimer » et les menus d'administration ne sont affichés qu'à l'Admin (`User.IsInRole`). Le lien « Mes locations » n'est affiché qu'à un utilisateur connecté.
`UserManagement` liste les utilisateurs via `UserManager.Users`, avec leur e-mail, leur ville, leurs rôles et le client lié.

### Q9 – Non connecté vs connecté sans le bon rôle

> **En bref :** un utilisateur non connecté est redirigé vers la **page de connexion** (« qui êtes-vous ? », équivalent 401). Un utilisateur connecté sans le rôle est redirigé vers la page **Accès refusé** (« vous n'avez pas le droit », équivalent 403).

Comportement observé sur `/Genre/Create` (`[Authorize(Roles = "Admin")]`) :

| Utilisateur | Réponse HTTP observée | Signification |
|---|---|---|
| Non connecté | **302** → `/Identity/Account/Login?ReturnUrl=%2FGenre%2FCreate` | *Challenge* (équivalent d'un **401 Unauthorized**) : « je ne sais pas qui vous êtes, connectez-vous ». Après connexion, on revient sur la page grâce au `ReturnUrl`. |
| Connecté, rôle `Customer` | **302** → `/Identity/Account/AccessDenied?ReturnUrl=%2FGenre%2FCreate` | *Forbid* (équivalent d'un **403 Forbidden**) : « je sais qui vous êtes, mais vous n'avez pas le droit ». Se reconnecter ne sert à rien. |

Avec l'authentification par cookie, le 401 et le 403 sont transformés en **redirections** vers Login ou AccessDenied. Une API (JWT, sans cookie) renverrait directement **401** et **403**.

### II.5 Scénario complet : louer un film

`POST /Rental/Louer/{movieId}` (`RentalController`, `[Authorize]`, `[ValidateAntiForgeryToken]`) :

1. l'utilisateur courant est obtenu par `_userManager.GetUserId(User)` ;
2. `RentalService.RentAsync` récupère le `Customer` lié (`EnsureCustomerForUserAsync`, voir Q8) ;
3. il vérifie que le film existe et que `IsAvailable` est vrai. Sinon : « Vous avez déjà loué « X » » ou « « X » n'est pas disponible » ;
4. il passe `IsAvailable` à `false` (`CatalogDbContext`, protégé par `RowVersion`, voir Q10) ;
5. il crée le `Rental` (`RentalDbContext`). En cas d'échec, une **compensation** remet le film disponible ;
6. l'utilisateur est redirigé vers **Mes locations**.

`GET /Rental/MesLocations` ne renvoie que les locations du client lié à l'utilisateur courant.

### Q10 – Concurrence : deux clients cliquent sur « Louer » en même temps

> **En bref :** les deux clients lisent « disponible » avant que l'un d'eux n'enregistre. Ils louent donc tous les deux le même film. Un jeton `RowVersion` sur `Movie` fait échouer le second `UPDATE` (`DbUpdateConcurrencyException`) : le second client reçoit le message « Trop tard » et aucune location n'est créée pour lui.

**Scénario sans protection** (film Gladiator, disponible) :

| Instant | Client A | Client B |
|---|---|---|
| t1 | lit le film : `IsAvailable = true` | |
| t2 | | lit le film : `IsAvailable = true` |
| t3 | `IsAvailable = false`, puis `UPDATE Movies SET IsAvailable = 0 WHERE Id = 2` → 1 ligne | |
| t4 | insère son `Rental` ✔ | |
| t5 | | son test a réussi à t2 : `UPDATE … WHERE Id = 2` → 1 ligne, **rien ne vérifie que le film a changé** |
| t6 | | insère son `Rental` ✔ |

Résultat : **deux locations pour un seul film**. C'est une « mise à jour perdue » : la vérification et l'écriture ne sont pas atomiques.

**Reproduit sur l'application** : nous avons retiré temporairement `[Timestamp]`, puis deux clients (Sarra et Amine) ont cliqué sur « Louer » **au même instant**, avec des requêtes synchronisées.

```
Film 3 :  amine -> /Rental/MesLocations   Vous avez loué « Interstellar ».
          sarra -> /Rental/MesLocations   Vous avez loué « Interstellar ».
Film 6 :  amine -> /Rental/MesLocations   Vous avez loué « Mad Max: Fury Road ».
          sarra -> /Rental/MesLocations   Vous avez loué « Mad Max: Fury Road ».
```

En base, on compte **2 locations** pour Interstellar et **2** pour Mad Max. Le SQL envoyé ne vérifie que l'identifiant :

```sql
UPDATE [Movies] SET [IsAvailable] = @p0
OUTPUT 1
WHERE [Id] = @p1;
```

**Protection** : un jeton de concurrence `RowVersion` sur `Movie` (migration `AddRowVersionToMovie`).

```csharp
[Timestamp]
public byte[]? RowVersion { get; set; }
```

SQL Server change automatiquement cette valeur à chaque `UPDATE`. EF Core l'ajoute au `WHERE` (SQL relevé dans les logs) :

```sql
UPDATE [Movies] SET [IsAvailable] = @p0
OUTPUT INSERTED.[RowVersion]
WHERE [Id] = @p1 AND [RowVersion] = @p2;
```

À t5, la `RowVersion` lue par B à t2 n'existe plus, car l'`UPDATE` de A l'a changée. **0 ligne** est modifiée, et EF Core lève une `DbUpdateConcurrencyException`.

**Comportement attendu quand l'exception est levée** (`RentalService.RentAsync`) :

```csharp
catch (DbUpdateConcurrencyException)
{
    _uow.DiscardChanges();   // on oublie la modification refusée
    return ServiceResult.Fail($"Trop tard : « {movie.Name} » vient d'être loué par un autre client.");
}
```

On n'écrase rien, aucun `Rental` n'est créé pour B, et B est renvoyé sur la fiche du film avec ce message. Il n'y a pas de nouvel essai automatique : le film n'est de toute façon plus disponible.

**Test réel avec la protection** : le même test, sur 3 autres films :

```
Film 2 :  sarra -> /Rental/MesLocations   Vous avez loué « Gladiator ».
          amine -> /Movie/Details/2       Trop tard : « Gladiator » vient d'être loué par un autre client.
Film 4 :  sarra -> /Rental/MesLocations   Vous avez loué « The Matrix ».
          amine -> /Movie/Details/4       Trop tard : « The Matrix » vient d'être loué par un autre client.
Film 5 :  sarra -> /Rental/MesLocations   Vous avez loué « Blade Runner 2049 ».
          amine -> /Movie/Details/5       Trop tard : « Blade Runner 2049 » vient d'être loué par un autre client.
```

En base, il y a exactement **1 location par film**.

`[ConcurrencyCheck]` sur `IsAvailable` aurait aussi fonctionné (`WHERE IsAvailable = @ancienne_valeur`), mais ne protège que cette colonne. `RowVersion` protège toute la ligne : la page **Edit** de l'admin en profite aussi, puisque la `RowVersion` est renvoyée dans un champ caché. Un second envoi du même formulaire affiche « Ce film a été modifié entre-temps par quelqu'un d'autre ».

### Q11 – Sécurité : lire la location d'un autre client

> **En bref :** `[Authorize]` vérifie seulement que l'utilisateur est connecté, pas que la location lui appartient. En changeant le numéro dans l'URL, un client lisait la location d'un autre. Le service filtre maintenant sur le client connecté, et la réponse est 404 sinon. Cette faille s'appelle une **IDOR** (*Insecure Direct Object Reference*).

`GET /Rental/Details/{id}` affiche le détail d'une location : film, date, nom et e-mail du client.

**Version vulnérable** (contrôle de propriété absent) :

```csharp
var rental = await _rentals.Query().Where(r => r.Id == rentalId).FirstOrDefaultAsync();
```

Test : Sarra loue « Forrest Gump » (location n°2). Amine, connecté avec **son** compte, tape `/Rental/Details/2` dans l'URL :
**200**, il voit « Location n°2 – Forrest Gump – Client : Sarra Mejri – sarra@test.tn ».
`[Authorize]` vérifie seulement qu'il est connecté, pas que la location lui appartient.

**Correction, dans le service** (pour que tout appelant soit protégé) : le filtre de propriété est ajouté à la requête SQL. L'admin garde un accès complet.

```csharp
var query = _rentals.Query().Where(r => r.Id == rentalId);
if (!isAdmin)
{
    var customerId = await GetCustomerIdAsync(userId);      // client lié à l'utilisateur courant
    if (customerId is null) return null;
    query = query.Where(r => r.CustomerId == customerId.Value);
}
// ... null -> le contrôleur renvoie NotFound()
```

Après correction : Amine → `/Rental/Details/2` donne **404**, Sarra → **200**.
On renvoie 404 (et non 403) pour ne pas révéler qu'une location n°2 existe : c'est la même réponse que pour `/Rental/Details/99999`.

**Classe de vulnérabilité** : **IDOR** (*Insecure Direct Object Reference*, référence directe non sécurisée à un objet). Elle fait partie du **Broken Access Control** (OWASP Top 10, A01) et s'appelle *BOLA* dans le contexte des API.

### III. Scénario déroulé

Trace obtenue sur l'application (requêtes HTTP réelles) :

| N° | Scénario | Résultat obtenu |
|---|---|---|
| 1 | Anonyme ouvre le catalogue | **200**. Menu : « Accueil · Films · Genres · Inscription · Connexion », **pas de lien « Mes locations »** |
| 2 | Anonyme tente `/Rental/MesLocations` | **302** → `/Identity/Account/Login?ReturnUrl=%2FRental%2FMesLocations` |
| 3 | Inscription avec ville (Monastir) | **302** → `/`. L'utilisateur apparaît dans `AspNetUsers` (ville Monastir, rôle Customer), et le client est créé dans `RentalDb`. `CustomerId` est renseigné. |
| 4 | Client loue Inception, disponible | **302** → `/Rental/MesLocations` avec « Vous avez loué « Inception » ». La location est listée, et le statut du film devient **Loué**. |
| 5 | Même client loue le même film | **302** → fiche du film, avec « Vous avez déjà loué « Inception » ». Aucune nouvelle location n'est créée. |
| 6 | Client tente `Genre/Create` | **302** → `/Identity/Account/AccessDenied` (en GET comme en POST) |
| 7 | Admin crée un genre (« Documentaire ») | **302** → `/Genre/Index` avec le message « Le genre … a été ajouté », et le genre apparaît dans la liste |
| 8 | Admin ouvre la liste des utilisateurs | E-mails, villes, rôles et client lié affichés (admin@cinema.tn – Tunis – Admin ; nour…@test.tn – Monastir – Customer…) |

### Ce qui n'a pas marché et comment je l'ai résolu

- **`InvalidOperationException` à la résolution de `GenericRepository<T>`** (Q1). Un constructeur qui attend `DbContext` ne peut pas être satisfait, car seuls les contextes concrets sont enregistrés.
  → Le repository reçoit les deux contextes et choisit celui dont le modèle contient `T`.
- **Renommage `ApplicationDbContext` → `CatalogDbContext`**. Les anciennes migrations portent l'attribut `[DbContext(typeof(ApplicationDbContext))]` et ne compilaient plus.
  → J'ai mis à jour l'attribut dans chaque migration et dans le snapshot, puis vérifié avec `dotnet ef migrations has-pending-model-changes` : aucun changement de modèle, la base n'est pas touchée.
- **Service en singleton** (Q5). Échec au démarrage en Development, et erreurs 500 « A second operation was started on this context » en Production sous charge.
  → Tous les services qui dépendent d'un `DbContext` sont en `Scoped`.
- **Ordre des middlewares** (Q7). Avec l'ordre inversé, il était impossible d'accéder aux pages protégées malgré la connexion.
  → `UseAuthentication()` est placé avant `UseAuthorization()`.
- **Comptage par genre** (requête n°6). Un simple `GroupBy` sur les films oubliait les genres sans film.
  → On fusionne le résultat du `GroupBy` avec la liste complète des genres (effectif 0 par défaut).
- **Messages Identity en anglais** (« Passwords must have at least one uppercase… »).
  → Ajout d'un `FrenchIdentityErrorDescriber`.
- **Piège évité avec `RowVersion` sur la page Edit**. `Update(movie)` reconstruit le film à partir du formulaire. Sans la `RowVersion` d'origine, EF compare avec `NULL` et chaque modification échouerait.
  → Ajout d'un champ caché `RowVersion` dans la vue et dans le `[Bind]`. Vérifié : un premier envoi réussit, et un second envoi avec l'ancienne valeur est refusé.
- **Faille IDOR** (Q11) découverte en changeant l'identifiant dans l'URL.
  → Contrôle de propriété dans `RentalService.GetRentalDetailsAsync` et réponse 404.
