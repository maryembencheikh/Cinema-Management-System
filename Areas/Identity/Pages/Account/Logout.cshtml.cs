using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using tp1.Models;

namespace tp1.Areas.Identity.Pages.Account;

public class LogoutModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    public LogoutModel(SignInManager<ApplicationUser> signInManager) => _signInManager = signInManager;

    // Déconnexion en POST (avec jeton anti-falsification) : un simple lien ne peut pas la déclencher.
    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        await _signInManager.SignOutAsync();
        TempData["Success"] = "Vous êtes déconnecté.";
        return LocalRedirect(returnUrl ?? Url.Content("~/"));
    }

    public IActionResult OnGet() => LocalRedirect(Url.Content("~/"));
}
