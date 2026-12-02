using LeadManagementSystem.Data;
using LeadManagementSystem.Services;
using LeadManagementSystem.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LeadManagementSystem.Controllers;

public class ReportsController : AppController
{
    private readonly ReportService _reports;
    public ReportsController(AppDbContext db, ReportService reports) : base(db) => _reports = reports;

    public IActionResult Index() => View();

    public Task<IActionResult> LeadStatus(DateTime? from, DateTime? to, int? counsellorId, bool export = false) =>
        Run("LeadStatus", "Lead report - status wise", "Leads created in the period, grouped by counsellor. Hot/Warm/Cold count open leads only.",
            from, to, counsellorId, export, _reports.LeadStatus);

    public Task<IActionResult> Conversion(DateTime? from, DateTime? to, int? counsellorId, bool export = false) =>
        Run("Conversion", "Lead converted to student report", "Leads converted to students in the period.",
            from, to, counsellorId, export, _reports.Conversion);

    public Task<IActionResult> Payments(DateTime? from, DateTime? to, int? counsellorId, bool export = false) =>
        Run("Payments", "Payment report", "All payments received in the period.",
            from, to, counsellorId, export, _reports.Payments);

    public Task<IActionResult> Followups(DateTime? from, DateTime? to, int? counsellorId, bool export = false) =>
        Run("Followups", "Followup report", "Followups due in the period and their outcome.",
            from, to, counsellorId, export, _reports.Followups);

    public Task<IActionResult> Sales(DateTime? from, DateTime? to, int? counsellorId, bool export = false) =>
        Run("Sales", "Sale report", "Admissions (sale value) and money collected per counsellor.",
            from, to, counsellorId, export, _reports.Sales);

    private async Task<IActionResult> Run(string action, string title, string description,
        DateTime? from, DateTime? to, int? counsellorId, bool export, Func<ReportViewModel, Task> build)
    {
        var today = DateTime.Today;
        var f = (from ?? new DateTime(today.Year, today.Month, 1)).Date;
        var t = (to ?? today).Date;
        if (t < f) (f, t) = (t, f);

        var vm = new ReportViewModel
        {
            Action = action, Title = title, Description = description,
            From = f, To = t, IsAdmin = IsAdmin,
            // A counsellor can only ever see their own numbers.
            CounsellorId = IsAdmin ? counsellorId : CurrentUserId,
            Counsellors = IsAdmin ? await CounsellorOptions(activeOnly: false) : new()
        };
        await build(vm);

        if (export)
        {
            var scope = vm.CounsellorId.HasValue && IsAdmin
                ? " | Counsellor: " + vm.Counsellors.FirstOrDefault(c => c.Value == vm.CounsellorId.ToString())?.Text
                : "";
            var bytes = ExcelHelper.ToXlsx(title, $"Period: {f:dd-MMM-yyyy} to {t:dd-MMM-yyyy}{scope}", vm.Columns, vm.Rows);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"{action}-report-{f:yyyyMMdd}-{t:yyyyMMdd}.xlsx");
        }
        return View("Report", vm);
    }
}
