using LeadManagementSystem.Data;
using LeadManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LeadManagementSystem.Services;

public class AgentReply
{
    public string Text { get; set; } = "";
    public List<string> Columns { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
    public string? Link { get; set; }
    public string? LinkText { get; set; }
    public List<string> Suggestions { get; set; } = new()
    {
        "How many leads registered today?", "Show total leads", "Today's payment received", "Show pending followups"
    };
}

/// <summary>
/// Built-in CRM assistant. It understands a question (English or simple Hinglish keywords),
/// picks one of four intents, and answers from live database numbers.
/// Counsellors only get answers about their own leads, payments and followups.
/// </summary>
public class AgentService
{
    private readonly AppDbContext _db;
    public AgentService(AppDbContext db) => _db = db;

    private static string Money(decimal v) => "₹ " + v.ToString("N2");

    public async Task<AgentReply> AskAsync(string message, int userId, bool isAdmin)
    {
        var m = (message ?? "").Trim().ToLowerInvariant();
        bool Has(params string[] words) => words.Any(w => m.Contains(w));

        if (m.Length == 0) return Help("Ask me something about your leads.");

        var words = m.Split(new[] { ' ', ',', '.', '?', '!' }, StringSplitOptions.RemoveEmptyEntries);
        bool Word(params string[] w) => words.Any(x => w.Contains(x));

        if (Word("thanks", "thank", "thx", "shukriya", "dhanyavad"))
            return new AgentReply { Text = "You're welcome! Anything else I can check for you?" };
        if (Word("bye", "goodbye"))
            return new AgentReply { Text = "Goodbye! I'm here whenever you need a quick update." };
        if (words.Length <= 3 && Word("hi", "hello", "hey", "namaste", "hii"))
            return Help("Hello! I'm LeadBot. I can tell you:");
        if (Has("what can you do", "who are you", "your name", "help"))
            return Help("I'm LeadBot, your lead assistant. I can tell you:");

        // Order matters: payment and followup words win over the generic "lead" word.
        if (Has("payment", "paid", "collection", "collected", "received", "receipt", "revenue", "paisa"))
            return await TodayPayments(userId, isAdmin);

        if (Has("followup", "follow-up", "follow up", "follow-up", "pending", "overdue"))
            return await PendingFollowups(userId, isAdmin);

        if (Has("lead", "register", "registered", "enquiry", "inquiry", "new"))
        {
            if (Has("total", "all", "overall", "kul"))
                return await TotalLeads(userId, isAdmin);
            if (Has("today", "aaj", "register", "new"))
                return await TodayLeads(userId, isAdmin);
            return await TotalLeads(userId, isAdmin);
        }

        return Help("Sorry, I did not understand that. Try one of these.");
    }

    private static AgentReply Help(string intro) => new()
    {
        Text = intro + "\n• How many leads registered today?\n• Show total leads\n• Today's payment received\n• Show pending followups"
    };

    private IQueryable<Lead> LeadsFor(int userId, bool isAdmin) =>
        isAdmin ? _db.Leads.AsQueryable() : _db.Leads.Where(l => l.AssignedToId == userId);

    // 1. How many leads registered today
    private async Task<AgentReply> TodayLeads(int userId, bool isAdmin)
    {
        var start = DateTime.Today; var end = start.AddDays(1);
        var list = await LeadsFor(userId, isAdmin)
            .Where(l => l.CreatedAt >= start && l.CreatedAt < end)
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new
            {
                l.Name, l.Mobile, l.Status, l.CreatedAt,
                Counsellor = l.AssignedTo != null ? l.AssignedTo.FullName : "Unassigned"
            }).ToListAsync();

        var reply = new AgentReply { Link = "/Leads", LinkText = "Open lead list" };
        if (list.Count == 0)
        {
            reply.Text = $"No leads have been registered today ({start:dd MMM yyyy}) yet.";
            return reply;
        }

        reply.Text = $"{list.Count} lead(s) registered today ({start:dd MMM yyyy}): " +
                     $"{list.Count(l => l.Status == LeadTemperature.Hot)} Hot, " +
                     $"{list.Count(l => l.Status == LeadTemperature.Warm)} Warm, " +
                     $"{list.Count(l => l.Status == LeadTemperature.Cold)} Cold." +
                     (list.Count > 10 ? " Showing the latest 10." : "");

        reply.Columns = isAdmin
            ? new() { "Lead", "Mobile", "Status", "Counsellor", "Time" }
            : new() { "Lead", "Mobile", "Status", "Time" };
        foreach (var l in list.Take(10))
        {
            var row = new List<string> { l.Name, l.Mobile, l.Status.ToString() };
            if (isAdmin) row.Add(l.Counsellor);
            row.Add(l.CreatedAt.ToString("HH:mm"));
            reply.Rows.Add(row);
        }
        return reply;
    }

    // 2. Show total leads
    private async Task<AgentReply> TotalLeads(int userId, bool isAdmin)
    {
        var q = LeadsFor(userId, isAdmin);
        var total = await q.CountAsync();
        var hot = await q.CountAsync(l => !l.IsConverted && l.Status == LeadTemperature.Hot);
        var warm = await q.CountAsync(l => !l.IsConverted && l.Status == LeadTemperature.Warm);
        var cold = await q.CountAsync(l => !l.IsConverted && l.Status == LeadTemperature.Cold);
        var converted = await q.CountAsync(l => l.IsConverted);

        var text = $"Total leads: {total}.\nOpen: {hot} Hot, {warm} Warm, {cold} Cold. Converted to students: {converted}.";
        if (isAdmin)
        {
            var unassigned = await q.CountAsync(l => l.AssignedToId == null);
            text += $"\nUnassigned: {unassigned}.";
        }
        return new AgentReply { Text = text, Link = "/Leads", LinkText = "Open lead list" };
    }

    // 3. Today payment received
    private async Task<AgentReply> TodayPayments(int userId, bool isAdmin)
    {
        var start = DateTime.Today; var end = start.AddDays(1);
        var pq = _db.Payments.Where(p => p.PaymentDate >= start && p.PaymentDate < end);
        if (!isAdmin) pq = pq.Where(p => p.Lead.AssignedToId == userId);

        var list = await pq.OrderByDescending(p => p.PaymentDate).Select(p => new
        {
            p.Id, p.PaymentDate, p.Amount, p.Mode, Lead = p.Lead.Name
        }).ToListAsync();

        var link = $"/Reports/Payments?from={start:yyyy-MM-dd}&to={start:yyyy-MM-dd}";
        var reply = new AgentReply { Link = link, LinkText = "Open payment report" };
        if (list.Count == 0)
        {
            reply.Text = $"No payment has been received today ({start:dd MMM yyyy}).";
            return reply;
        }

        var byMode = string.Join(", ", list.GroupBy(p => p.Mode).OrderBy(g => g.Key)
            .Select(g => $"{g.Key} {Money(g.Sum(p => p.Amount))}"));
        reply.Text = $"Today's payments: {Money(list.Sum(p => p.Amount))} from {list.Count} payment(s).\nBy mode: {byMode}." +
                     (list.Count > 10 ? "\nShowing the latest 10." : "");
        reply.Columns = new() { "Receipt", "Lead", "Mode", "Amount", "Time" };
        foreach (var p in list.Take(10))
            reply.Rows.Add(new() { $"RCP-{p.Id:D6}", p.Lead, p.Mode, Money(p.Amount), p.PaymentDate.ToString("HH:mm") });
        return reply;
    }

    // 4. Show pending followups
    private async Task<AgentReply> PendingFollowups(int userId, bool isAdmin)
    {
        var today = DateTime.Today; var tomorrow = today.AddDays(1);
        var pq = _db.Followups.Where(f => f.Status == FollowupStatus.Pending);
        if (!isAdmin) pq = pq.Where(f => f.CounsellorId == userId);

        var overdue = await pq.CountAsync(f => f.DueDate < today);
        var dueToday = await pq.CountAsync(f => f.DueDate >= today && f.DueDate < tomorrow);
        var upcoming = await pq.CountAsync(f => f.DueDate >= tomorrow);
        var total = overdue + dueToday + upcoming;

        var reply = new AgentReply { Link = "/Followups", LinkText = "Open followup list" };
        if (total == 0)
        {
            reply.Text = "There are no pending followups. All caught up!";
            return reply;
        }

        reply.Text = $"{total} pending followup(s): {overdue} overdue, {dueToday} due today, {upcoming} upcoming.";
        if (overdue + dueToday > 0) reply.Text += "\nMost urgent first (up to 10):";

        var list = await pq.Where(f => f.DueDate < tomorrow).OrderBy(f => f.DueDate).Take(10)
            .Select(f => new { f.DueDate, Lead = f.Lead.Name, f.Lead.Mobile, Counsellor = f.Counsellor.FullName, f.Notes })
            .ToListAsync();

        reply.Columns = isAdmin
            ? new() { "Due", "Lead", "Mobile", "Counsellor", "Notes" }
            : new() { "Due", "Lead", "Mobile", "Notes" };
        foreach (var f in list)
        {
            var row = new List<string> { f.DueDate.ToString("dd MMM HH:mm"), f.Lead, f.Mobile };
            if (isAdmin) row.Add(f.Counsellor);
            row.Add(f.Notes ?? "");
            reply.Rows.Add(row);
        }
        return reply;
    }
}
