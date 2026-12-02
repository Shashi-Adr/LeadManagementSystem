using LeadManagementSystem.Data;
using LeadManagementSystem.Helpers;
using LeadManagementSystem.Models;
using LeadManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeadManagementSystem.Controllers;

[Authorize(Roles = Roles.Admin)]
public class CounsellorsController : AppController
{
    private readonly IPasswordHasher<AppUser> _hasher;
    public CounsellorsController(AppDbContext db, IPasswordHasher<AppUser> hasher) : base(db) => _hasher = hasher;

    public async Task<IActionResult> Index(string? q)
    {
        var query = Db.Users.Where(u => u.Role == Roles.Counsellor);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(u => u.FullName.Contains(q) || u.Email.Contains(q) || u.Mobile.Contains(q));
        var users = await query.OrderBy(u => u.FullName).ToListAsync();

        var stats = await Db.Leads.Where(l => l.AssignedToId != null)
            .GroupBy(l => l.AssignedToId!.Value)
            .Select(g => new { Id = g.Key, Total = g.Count(), Converted = g.Count(x => x.IsConverted) })
            .ToDictionaryAsync(x => x.Id);

        var rows = users.Select(u => new CounsellorRow
        {
            User = u,
            Leads = stats.TryGetValue(u.Id, out var s) ? s.Total : 0,
            Converted = stats.TryGetValue(u.Id, out var s2) ? s2.Converted : 0
        }).ToList();

        ViewBag.Q = q;
        return View(rows);
    }

    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Title = "Register counsellor";
        return View("Form", new CounsellorForm());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CounsellorForm m)
    {
        ViewBag.Title = "Register counsellor";
        if (string.IsNullOrWhiteSpace(m.Password))
            ModelState.AddModelError(nameof(m.Password), "Password is required (min 6 characters).");

        var mobile = PhoneHelper.Normalize(m.Mobile);
        if (mobile == null) ModelState.AddModelError(nameof(m.Mobile), "Enter a valid 10-digit mobile number.");

        var email = m.Email.Trim().ToLowerInvariant();
        if (await Db.Users.AnyAsync(u => u.Email == email))
            ModelState.AddModelError(nameof(m.Email), "This email is already registered.");

        if (!ModelState.IsValid) return View("Form", m);

        var user = new AppUser
        {
            FullName = m.FullName.Trim(), Email = email, Mobile = mobile!,
            Role = Roles.Counsellor, IsActive = m.IsActive
        };
        user.PasswordHash = _hasher.HashPassword(user, m.Password!);
        Db.Users.Add(user);
        await Db.SaveChangesAsync();
        TempData["Success"] = $"Counsellor {user.FullName} registered.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var u = await Db.Users.FirstOrDefaultAsync(x => x.Id == id && x.Role == Roles.Counsellor);
        if (u == null) return NotFound();
        ViewBag.Title = "Edit counsellor";
        return View("Form", new CounsellorForm { Id = u.Id, FullName = u.FullName, Email = u.Email, Mobile = u.Mobile, IsActive = u.IsActive });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CounsellorForm m)
    {
        ViewBag.Title = "Edit counsellor";
        var u = await Db.Users.FirstOrDefaultAsync(x => x.Id == id && x.Role == Roles.Counsellor);
        if (u == null) return NotFound();

        var mobile = PhoneHelper.Normalize(m.Mobile);
        if (mobile == null) ModelState.AddModelError(nameof(m.Mobile), "Enter a valid 10-digit mobile number.");

        var email = m.Email.Trim().ToLowerInvariant();
        if (await Db.Users.AnyAsync(x => x.Email == email && x.Id != id))
            ModelState.AddModelError(nameof(m.Email), "This email is already registered.");

        if (!ModelState.IsValid) return View("Form", m);

        u.FullName = m.FullName.Trim(); u.Email = email; u.Mobile = mobile!; u.IsActive = m.IsActive;
        if (!string.IsNullOrWhiteSpace(m.Password)) u.PasswordHash = _hasher.HashPassword(u, m.Password);
        await Db.SaveChangesAsync();
        TempData["Success"] = "Counsellor updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var u = await Db.Users.FirstOrDefaultAsync(x => x.Id == id && x.Role == Roles.Counsellor);
        if (u == null) return NotFound();
        u.IsActive = !u.IsActive;
        await Db.SaveChangesAsync();
        TempData["Success"] = $"{u.FullName} is now {(u.IsActive ? "active" : "inactive")}.";
        return RedirectToAction(nameof(Index));
    }
}
