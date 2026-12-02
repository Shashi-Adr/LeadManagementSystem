using LeadManagementSystem.Data;
using LeadManagementSystem.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeadManagementSystem.Controllers;

public class FollowupsController : AppController
{
    public FollowupsController(AppDbContext db) : base(db) { }

    // Followup list page: tabs = today / overdue / upcoming / done
    public async Task<IActionResult> Index(string tab = "today", int? counsellorId = null)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var all = Db.Followups.AsQueryable();
        if (!IsAdmin)
        {
            var uid = CurrentUserId;
            all = all.Where(f => f.CounsellorId == uid);
        }
        else if (counsellorId.HasValue)
        {
            all = all.Where(f => f.CounsellorId == counsellorId.Value);
        }

        var pending = all.Where(f => f.Status == FollowupStatus.Pending);
        ViewBag.CountToday = await pending.CountAsync(f => f.DueDate >= today && f.DueDate < tomorrow);
        ViewBag.CountOverdue = await pending.CountAsync(f => f.DueDate < today);
        ViewBag.CountUpcoming = await pending.CountAsync(f => f.DueDate >= tomorrow);
        ViewBag.CountDone = await all.CountAsync(f => f.Status == FollowupStatus.Done);

        IQueryable<Followup> list = tab switch
        {
            "overdue" => pending.Where(f => f.DueDate < today).OrderBy(f => f.DueDate),
            "upcoming" => pending.Where(f => f.DueDate >= tomorrow).OrderBy(f => f.DueDate),
            "done" => all.Where(f => f.Status == FollowupStatus.Done).OrderByDescending(f => f.CompletedAt),
            _ => pending.Where(f => f.DueDate >= today && f.DueDate < tomorrow).OrderBy(f => f.DueDate),
        };
        if (tab is not ("overdue" or "upcoming" or "done")) tab = "today";

        ViewBag.Tab = tab;
        ViewBag.CounsellorId = counsellorId;
        ViewBag.Counsellors = await CounsellorOptions(activeOnly: false);
        var items = await list.Include(f => f.Lead).Include(f => f.Counsellor).Take(200).ToListAsync();
        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int leadId, DateTime dueDate, string? notes, LeadTemperature? newStatus, string? returnUrl)
    {
        var lead = await Db.Leads.FindAsync(leadId);
        if (lead == null || !CanAccess(lead)) return NotFound();

        if (lead.IsConverted)
        {
            TempData["Error"] = "This lead is already a student.";
            return Back(returnUrl, "Details", "Leads", new { id = leadId });
        }

        // Followup belongs to the lead's counsellor (or the admin who adds it for an unassigned lead).
        Db.Followups.Add(new Followup
        {
            LeadId = leadId, CounsellorId = lead.AssignedToId ?? CurrentUserId,
            DueDate = dueDate, Notes = notes?.Trim()
        });
        if (newStatus.HasValue) lead.Status = newStatus.Value;
        await Db.SaveChangesAsync();
        TempData["Success"] = "Followup added.";
        return Back(returnUrl, "Details", "Leads", new { id = leadId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string? outcome, DateTime? nextDue, LeadTemperature? newStatus, string? returnUrl)
    {
        var f = await Db.Followups.Include(x => x.Lead).FirstOrDefaultAsync(x => x.Id == id);
        if (f == null || !CanAccess(f.Lead)) return NotFound();

        f.Status = FollowupStatus.Done;
        f.CompletedAt = DateTime.Now;
        f.Outcome = outcome?.Trim();
        if (newStatus.HasValue) f.Lead.Status = newStatus.Value;

        if (nextDue.HasValue && !f.Lead.IsConverted)
            Db.Followups.Add(new Followup { LeadId = f.LeadId, CounsellorId = f.CounsellorId, DueDate = nextDue.Value });

        await Db.SaveChangesAsync();
        TempData["Success"] = nextDue.HasValue ? "Followup completed and next followup scheduled." : "Followup completed.";
        return Back(returnUrl, nameof(Index));
    }
}
