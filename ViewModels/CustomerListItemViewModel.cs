namespace tp1.ViewModels;

/// <summary>Projection (Select) : uniquement les colonnes utiles à la liste des clients.</summary>
public class CustomerListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string MembershipName { get; set; } = string.Empty;
    public int DiscountPercent { get; set; }
}
