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

> Les réponses du **TP4** (questions Q1 à Q11) sont dans [TP4_REPONSES.md](TP4_REPONSES.md).
