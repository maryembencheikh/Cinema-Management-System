using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using tp1.Models;
using tp1.ViewModels;

namespace tp1.Controllers;

/// <summary>Liste des utilisateurs (e-mail, ville, rôles) – réservée à l'administrateur.</summary>
[Route("UserManagement")]
[Authorize(Roles = Roles.Admin)]
public class UserManagementController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserManagementController(UserManager<ApplicationUser> userManager) => _userManager = userManager;

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .ToListAsync();

        var model = new List<UserListItemVm>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            model.Add(new UserListItemVm(user.Email ?? user.UserName ?? "", user.City, user.CustomerId, string.Join(", ", roles)));
        }

        return View(model);
    }
}
