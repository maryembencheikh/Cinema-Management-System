namespace tp1.Models;

/// <summary>Noms des rôles (évite les chaînes en dur dans [Authorize(Roles = …)]).</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Customer = "Customer";
}
