using LeadManagementSystem.Data;
using LeadManagementSystem.Models;
using LeadManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeadManagementSystem.Controllers;

public class HomeController : AppController
{
    public HomeController(AppDbContext db) : base(db) { }

    public async Task<IActionResult> Index()
    {
        var leads = await ScopedLeads().Select(l => new { l.Status, l.IsConverted }).ToListAsync();
        var uid = CurrentUserId;
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var monthStart = new DateTime(today.Year, today.Month, 1);

        var fq = Db.Followups.Where(f => f.Status == FollowupStatus.Pending);
        var pq = Db.Payments.Where(p => p.PaymentDate >= monthStart);
        if (!IsAdmin)
        {
            fq = fq.Where(f => f.CounsellorId == uid);
            pq = pq.Where(p => p.Lead.AssignedToId == uid);
        }

        var vm = new DashboardViewModel
        {
            TotalLeads = leads.Count,
            Hot = leads.Count(l => !l.IsConverted && l.Status == LeadTemperature.Hot),
            Warm = leads.Count(l => !l.IsConverted && l.Status == LeadTemperature.Warm),
            Cold = leads.Count(l => !l.IsConverted && l.Status == LeadTemperature.Cold),
            Converted = leads.Count(l => l.IsConverted),
            FollowupsToday = await fq.CountAsync(f => f.DueDate >= today && f.DueDate < tomorrow),
            FollowupsOverdue = await fq.CountAsync(f => f.DueDate < today),
            CollectedThisMonth = (await pq.SumAsync(p => (decimal?)p.Amount)) ?? 0m,
            TodayList = await fq.Where(f => f.DueDate < tomorrow)
                .Include(f => f.Lead).Include(f => f.Counsellor)
                .OrderBy(f => f.DueDate).Take(10).ToListAsync()
        };
        return View(vm);
    }

    [AllowAnonymous]
    public IActionResult Error() => View();
}
