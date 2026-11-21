using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using tp1.Data;
using tp1.Models;
using tp1.ViewModels;

namespace tp1.Controllers;

[Route("Customer")]
public class CustomerController : Controller
{
    private readonly RentalDbContext _db;

    public CustomerController(RentalDbContext db) => _db = db;

    // =====================================================================
    // INDEX – deux méthodes de chargement (TP3 §2)
    //   /Customer?mode=include : Include -> charge les entités complètes (toutes les colonnes)
    //   /Customer?mode=select  : Select  -> projection vers un ViewModel (seulement les colonnes utiles)
    // Le SQL généré est affiché dans la page (ToQueryString) et dans la console (LogTo).
    // =====================================================================
    [HttpGet("")]
    [HttpGet("Index")]
    public async Task<IActionResult> Index(string mode = "include")
    {
        List<CustomerListItemViewModel> model;
        string sql;

        if (mode == "select")
        {
            var query = _db.Customers
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerListItemViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType.DiscountPercent
                });

            sql = query.ToQueryString();
            model = await query.ToListAsync();
        }
        else
        {
            mode = "include";
            var query = _db.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);

            sql = query.ToQueryString();
            var customers = await query.ToListAsync();

            model = customers.Select(c => new CustomerListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType?.Name ?? "-",
                DiscountPercent = c.MembershipType?.DiscountPercent ?? 0
            }).ToList();
        }

        ViewBag.Mode = mode;
        ViewBag.Sql = sql;
        return View(model);
    }

    // =====================================================================
    // CREATE
    // =====================================================================
    [HttpGet("Create")]
    public IActionResult Create()
    {
        LoadMemberships();
        return View();
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]
    public IActionResult Create([Bind("Name,Email,MembershipTypeId")] Customer c)
    {
        if (c.MembershipTypeId != 0 && !_db.MembershipTypes.Any(m => m.Id == c.MembershipTypeId))
            ModelState.AddModelError(nameof(Customer.MembershipTypeId), "Type d'abonnement inconnu.");

        if (!ModelState.IsValid)
        {
            // Toutes les erreurs de liaison et de validation collectées par ModelState
            ViewBag.Errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            LoadMemberships();
            return View(c);
        }

        _db.Customers.Add(c);
        _db.SaveChanges();
        TempData["Success"] = $"Le client « {c.Name} » a été ajouté.";
        return RedirectToAction(nameof(Index));
    }

    private void LoadMemberships()
    {
        ViewBag.Memberships = _db.MembershipTypes
            .AsNoTracking()
            .OrderBy(m => m.Id)
            .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
            .ToList();
    }
}
