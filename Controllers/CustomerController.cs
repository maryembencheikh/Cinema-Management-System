using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using tp1.Models;
using tp1.Services;

namespace tp1.Controllers;

[Route("Customer")]
[Authorize(Roles = Roles.Admin)]
public class CustomerController : Controller
{
    private readonly ICustomerService _customers;

    public CustomerController(ICustomerService customers) => _customers = customers;

    // /Customer?mode=include : Include -> entités complètes
    // /Customer?mode=select  : Select  -> projection vers un ViewModel
    // Le SQL généré (ToQueryString) est affiché dans la page.
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string mode = "include")
    {
        mode = mode == "select" ? "select" : "include";
        var (items, sql) = await _customers.GetListAsync(mode);

        ViewBag.Mode = mode;
        ViewBag.Sql = sql;
        return View(items);
    }

    [HttpGet("Create")]
    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View();
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (c.MembershipTypeId != 0 && !await _customers.MembershipTypeExistsAsync(c.MembershipTypeId))
            ModelState.AddModelError(nameof(Customer.MembershipTypeId), "Type d'abonnement inconnu.");

        if (!ModelState.IsValid)
        {
            // Toutes les erreurs de liaison et de validation collectées par ModelState (TP3 §2)
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            await LoadMembershipsAsync();
            return View(c);
        }

        await _customers.CreateAsync(c);
        TempData["Success"] = $"Le client « {c.Name} » a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync()
        => ViewBag.Memberships = (await _customers.GetMembershipTypesAsync())
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
}
