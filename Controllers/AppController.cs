using LeadManagementSystem.Data;
using LeadManagementSystem.Helpers;
using LeadManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace LeadManagementSystem.Controllers;

public abstract class AppController : Controller
{
    protected readonly AppDbContext Db;
    protected AppController(AppDbContext db) => Db = db;

    protected int CurrentUserId => User.GetUserId();
    protected bool IsAdmin => User.IsAdmin();

    /// <summary>Admin sees every lead, a counsellor only the leads assigned to them.</summary>
    protected IQueryable<Lead> ScopedLeads()
    {
        if (IsAdmin) return Db.Leads.AsQueryable();
        var uid = CurrentUserId;
        return Db.Leads.Where(l => l.AssignedToId == uid);
    }

    protected bool CanAccess(Lead lead) => IsAdmin || lead.AssignedToId == CurrentUserId;

    protected async Task<List<SelectListItem>> CounsellorOptions(bool activeOnly = true)
    {
        var q = Db.Users.Where(u => u.Role == Roles.Counsellor);
        if (activeOnly) q = q.Where(u => u.IsActive);
        return await q.OrderBy(u => u.FullName)
            .Select(u => new SelectListItem(u.FullName, u.Id.ToString())).ToListAsync();
    }

    protected IActionResult Back(string? returnUrl, string action, string? controller = null, object? route = null)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
        return RedirectToAction(action, controller, route);
    }
}
