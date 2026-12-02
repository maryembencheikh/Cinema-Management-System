using Microsoft.AspNetCore.Identity;
using tp1.Models;

namespace tp1.Data;

/// <summary>
/// Au démarrage : crée les rôles Admin et Customer, puis le compte administrateur s'ils n'existent pas.
/// Le mot de passe de l'admin n'est JAMAIS dans le code ni dans appsettings.json :
/// il est lu dans la configuration, alimentée par User Secrets (développement)
/// ou par la variable d'environnement AdminAccount__Password.
/// </summary>
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { Roles.Admin, Roles.Customer })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var email = config["AdminAccount:Email"];
        var password = config["AdminAccount:Password"];   // User Secrets ou variable d'environnement

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("Compte administrateur non créé : définissez AdminAccount:Password avec " +
                              "« dotnet user-secrets set \"AdminAccount:Password\" \"...\" ».");
            return;
        }

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                City = config["AdminAccount:City"]
            };

            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("Création du compte administrateur impossible : {Errors}",
                    string.Join(" ", result.Errors.Select(e => e.Description)));
                return;
            }
            logger.LogInformation("Compte administrateur {Email} créé.", email);
        }

        if (!await userManager.IsInRoleAsync(admin, Roles.Admin))
            await userManager.AddToRoleAsync(admin, Roles.Admin);
    }
}
