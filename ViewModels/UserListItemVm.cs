namespace tp1.ViewModels;

/// <summary>Ligne de la page UserManagement (admin).</summary>
public record UserListItemVm(string Email, string? City, int? CustomerId, string Roles);
