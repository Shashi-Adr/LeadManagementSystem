using LeadManagementSystem.Data;
using LeadManagementSystem.Models;
using LeadManagementSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LeadManagementSystem.Services;

/// <summary>
/// Each method fills the table (Columns/Rows), the summary tiles and the chart
/// of a ReportViewModel using vm.From, vm.To (inclusive dates) and vm.CounsellorId.
/// The same model feeds the HTML page, the Chart.js graph and the Excel export.
/// </summary>
public class ReportService
{
    private readonly AppDbContext _db;
    public ReportService(AppDbContext db) => _db = db;

    private static string Money(decimal v) => "₹ " + v.ToString("N2");

    // Time buckets for charts: one per day for short ranges, one per month for long ones.
    private static (List<DateTime> keys, Func<DateTime, DateTime> keyOf, Func<DateTime, string> label) Buckets(DateTime from, DateTime to)
    {
        var daily = (to.Date - from.Date).TotalDays <= 31;
        var keys = new List<DateTime>();
        if (daily)
            for (var d = from.Date; d <= to.Date; d = d.AddDays(1)) keys.Add(d);
        else
            for (var d = new DateTime(from.Year, from.Month, 1); d <= to.Date; d = d.AddMonths(1)) keys.Add(d);

        return daily
            ? (keys, dt => dt.Date, dt => dt.ToString("dd MMM"))
            : (keys, dt => new DateTime(dt.Year, dt.Month, 1), dt => dt.ToString("MMM yyyy"));
    }

    // 1. Lead report - status wise
    public async Task LeadStatus(ReportViewModel vm)
    {
        var from = vm.From.Date; var end = vm.To.Date.AddDays(1);
        var q = _db.Leads.Where(l => l.CreatedAt >= from && l.CreatedAt < end);
        if (vm.CounsellorId.HasValue) q = q.Where(l => l.AssignedToId == vm.CounsellorId);

        var data = await q.Select(l => new
        {
            Name = l.AssignedTo != null ? l.AssignedTo.FullName : "Unassigned",
            l.Status,
            l.IsConverted
        }).ToListAsync();

        vm.Columns = new() { "Counsellor", "Hot", "Warm", "Cold", "Converted", "Total Leads" };
        foreach (var g in data.GroupBy(x => x.Name).OrderBy(g => g.Key))
        {
            vm.Rows.Add(new()
            {
                g.Key,
                g.Count(x => !x.IsConverted && x.Status == LeadTemperature.Hot),
                g.Count(x => !x.IsConverted && x.Status == LeadTemperature.Warm),
                g.Count(x => !x.IsConverted && x.Status == LeadTemperature.Cold),
                g.Count(x => x.IsConverted),
                g.Count()
            });
        }

        int Sum(int col) => vm.Rows.Sum(r => (int)r[col]!);
        vm.Summary = new()
        {
            new("Total leads", Sum(5).ToString()),
            new("Hot (open)", Sum(1).ToString()),
            new("Warm (open)", Sum(2).ToString()),
            new("Cold (open)", Sum(3).ToString()),
            new("Converted", Sum(4).ToString()),
        };

        vm.ChartType = "bar"; vm.Stacked = true;
        vm.ChartTitle = "Leads by status per counsellor";
        vm.Labels = vm.Rows.Select(r => (string)r[0]!).ToList();
        foreach (var (name, col) in new[] { ("Hot", 1), ("Warm", 2), ("Cold", 3), ("Converted", 4) })
            vm.Series.Add(new() { Name = name, Data = vm.Rows.Select(r => (decimal)(int)r[col]!).ToList() });
    }

    // 2. Lead converted to student report
    public async Task Conversion(ReportViewModel vm)
    {
        var from = vm.From.Date; var end = vm.To.Date.AddDays(1);
        var q = _db.Students.Where(s => s.AdmissionDate >= from && s.AdmissionDate < end);
        if (vm.CounsellorId.HasValue) q = q.Where(s => s.CounsellorId == vm.CounsellorId);

        var students = await q.OrderByDescending(s => s.AdmissionDate).Select(s => new
        {
            s.Name, s.Mobile, s.Course, s.LeadId, s.TotalFee, s.AdmissionDate,
            Counsellor = s.Counsellor.FullName,
            LeadCreated = s.Lead.CreatedAt
        }).ToListAsync();

        var leadIds = students.Select(s => s.LeadId).ToList();
        var paid = await _db.Payments.Where(p => leadIds.Contains(p.LeadId))
            .GroupBy(p => p.LeadId).Select(g => new { g.Key, Sum = g.Sum(x => x.Amount) })
            .ToDictionaryAsync(x => x.Key, x => x.Sum);

        vm.Columns = new() { "Student", "Mobile", "Course", "Counsellor", "Lead Created", "Converted On", "Days To Convert", "Total Fee", "Paid" };
        foreach (var s in students)
        {
            vm.Rows.Add(new()
            {
                s.Name, s.Mobile, s.Course ?? "", s.Counsellor, s.LeadCreated.Date, s.AdmissionDate.Date,
                Math.Max(0, (s.AdmissionDate.Date - s.LeadCreated.Date).Days),
                s.TotalFee, paid.TryGetValue(s.LeadId, out var p) ? p : 0m
            });
        }

        var leadsInPeriod = await _db.Leads.CountAsync(l => l.CreatedAt >= from && l.CreatedAt < end
            && (!vm.CounsellorId.HasValue || l.AssignedToId == vm.CounsellorId));
        vm.Summary = new()
        {
            new("Leads converted", students.Count.ToString()),
            new("Leads created in period", leadsInPeriod.ToString()),
            new("Total fee", Money(students.Sum(s => s.TotalFee))),
        };

        var (keys, keyOf, label) = Buckets(vm.From, vm.To);
        var counts = students.GroupBy(s => keyOf(s.AdmissionDate)).ToDictionary(g => g.Key, g => g.Count());
        vm.ChartType = "line";
        vm.ChartTitle = "Conversions over time";
        vm.Labels = keys.Select(label).ToList();
        vm.Series.Add(new() { Name = "Converted to student", Data = keys.Select(k => (decimal)(counts.TryGetValue(k, out var c) ? c : 0)).ToList() });
    }

    // 3. Payment report
    public async Task Payments(ReportViewModel vm)
    {
        var from = vm.From.Date; var end = vm.To.Date.AddDays(1);
        var q = _db.Payments.Where(p => p.PaymentDate >= from && p.PaymentDate < end);
        if (vm.CounsellorId.HasValue) q = q.Where(p => p.Lead.AssignedToId == vm.CounsellorId);

        var list = await q.OrderByDescending(p => p.PaymentDate).Select(p => new
        {
            p.Id, p.PaymentDate, p.Amount, p.Mode, p.ReferenceNo,
            Name = p.Lead.Name, p.Lead.Mobile, p.Lead.IsConverted,
            Counsellor = p.Lead.AssignedTo != null ? p.Lead.AssignedTo.FullName : "Unassigned",
            ReceivedBy = p.ReceivedBy.FullName
        }).ToListAsync();

        vm.Columns = new() { "Receipt No", "Date", "Name", "Mobile", "Type", "Counsellor", "Received By", "Mode", "Reference", "Amount" };
        foreach (var p in list)
        {
            vm.Rows.Add(new()
            {
                $"RCP-{p.Id:D6}", p.PaymentDate, p.Name, p.Mobile, p.IsConverted ? "Student" : "Lead",
                p.Counsellor, p.ReceivedBy, p.Mode, p.ReferenceNo ?? "", p.Amount
            });
        }

        vm.Summary.Add(new("Total received", Money(list.Sum(p => p.Amount))));
        vm.Summary.Add(new("Payments", list.Count.ToString()));
        foreach (var g in list.GroupBy(p => p.Mode).OrderBy(g => g.Key))
            vm.Summary.Add(new(g.Key, Money(g.Sum(p => p.Amount))));

        var (keys, keyOf, label) = Buckets(vm.From, vm.To);
        var sums = list.GroupBy(p => keyOf(p.PaymentDate)).ToDictionary(g => g.Key, g => g.Sum(p => p.Amount));
        vm.ChartType = "bar";
        vm.ChartTitle = "Amount received over time (₹)";
        vm.Labels = keys.Select(label).ToList();
        vm.Series.Add(new() { Name = "Amount received", Data = keys.Select(k => sums.TryGetValue(k, out var s) ? s : 0m).ToList() });
    }

    // 4. Followup report
    public async Task Followups(ReportViewModel vm)
    {
        var from = vm.From.Date; var end = vm.To.Date.AddDays(1);
        var q = _db.Followups.Where(f => f.DueDate >= from && f.DueDate < end);
        if (vm.CounsellorId.HasValue) q = q.Where(f => f.CounsellorId == vm.CounsellorId);

        var list = await q.OrderBy(f => f.DueDate).Select(f => new
        {
            f.DueDate, f.Status, f.Notes, f.Outcome, f.CompletedAt,
            Lead = f.Lead.Name, f.Lead.Mobile, Counsellor = f.Counsellor.FullName
        }).ToListAsync();

        var today = DateTime.Today;
        string StatusOf(FollowupStatus s, DateTime due) =>
            s == FollowupStatus.Done ? "Done" : due.Date < today ? "Overdue" : "Pending";

        vm.Columns = new() { "Due Date", "Lead", "Mobile", "Counsellor", "Status", "Notes", "Outcome", "Completed On" };
        foreach (var f in list)
            vm.Rows.Add(new() { f.DueDate, f.Lead, f.Mobile, f.Counsellor, StatusOf(f.Status, f.DueDate), f.Notes ?? "", f.Outcome ?? "", f.CompletedAt });

        var withStatus = list.Select(f => new { f.Counsellor, St = StatusOf(f.Status, f.DueDate) }).ToList();
        vm.Summary = new()
        {
            new("Total followups", withStatus.Count.ToString()),
            new("Done", withStatus.Count(x => x.St == "Done").ToString()),
            new("Pending", withStatus.Count(x => x.St == "Pending").ToString()),
            new("Overdue", withStatus.Count(x => x.St == "Overdue").ToString()),
        };

        vm.ChartType = "bar"; vm.Stacked = true;
        vm.ChartTitle = "Followups per counsellor";
        var names = withStatus.Select(x => x.Counsellor).Distinct().OrderBy(n => n).ToList();
        vm.Labels = names;
        foreach (var st in new[] { "Done", "Pending", "Overdue" })
            vm.Series.Add(new() { Name = st, Data = names.Select(n => (decimal)withStatus.Count(x => x.Counsellor == n && x.St == st)).ToList() });
    }

    // 5. Sale report
    public async Task Sales(ReportViewModel vm)
    {
        var from = vm.From.Date; var end = vm.To.Date.AddDays(1);

        var sq = _db.Students.Where(s => s.AdmissionDate >= from && s.AdmissionDate < end);
        if (vm.CounsellorId.HasValue) sq = sq.Where(s => s.CounsellorId == vm.CounsellorId);
        var students = await sq.Select(s => new { Name = s.Counsellor.FullName, s.TotalFee }).ToListAsync();

        var pq = _db.Payments.Where(p => p.PaymentDate >= from && p.PaymentDate < end);
        if (vm.CounsellorId.HasValue) pq = pq.Where(p => p.Lead.AssignedToId == vm.CounsellorId);
        var pays = await pq.Select(p => new
        {
            Name = p.Lead.AssignedTo != null ? p.Lead.AssignedTo.FullName : "Unassigned",
            p.Amount
        }).ToListAsync();

        var names = students.Select(s => s.Name).Union(pays.Select(p => p.Name)).Distinct().OrderBy(n => n).ToList();

        vm.Columns = new() { "Counsellor", "Admissions", "Sale Value (Total Fee)", "Amount Collected", "Avg Fee / Admission" };
        foreach (var n in names)
        {
            var cnt = students.Count(s => s.Name == n);
            var fee = students.Where(s => s.Name == n).Sum(s => s.TotalFee);
            var col = pays.Where(p => p.Name == n).Sum(p => p.Amount);
            vm.Rows.Add(new() { n, cnt, fee, col, cnt == 0 ? 0m : Math.Round(fee / cnt, 2) });
        }

        vm.Summary = new()
        {
            new("Admissions", students.Count.ToString()),
            new("Sale value", Money(students.Sum(s => s.TotalFee))),
            new("Collected in period", Money(pays.Sum(p => p.Amount))),
        };

        vm.ChartType = "bar";
        vm.ChartTitle = "Sale value vs amount collected (₹)";
        vm.Labels = names;
        vm.Series.Add(new() { Name = "Sale value", Data = vm.Rows.Select(r => (decimal)r[2]!).ToList() });
        vm.Series.Add(new() { Name = "Collected", Data = vm.Rows.Select(r => (decimal)r[3]!).ToList() });
    }
}
