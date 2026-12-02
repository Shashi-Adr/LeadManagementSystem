using ClosedXML.Excel;
using LeadManagementSystem.Data;
using LeadManagementSystem.Helpers;
using LeadManagementSystem.Models;
using LeadManagementSystem.Services;
using LeadManagementSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeadManagementSystem.Controllers;

public class LeadsController : AppController
{
    private const int PageSize = 25;
    public LeadsController(AppDbContext db) : base(db) { }

    // ---------- list ----------
    public async Task<IActionResult> Index(string? q, LeadTemperature? status, int? counsellorId, string? state, int page = 1)
    {
        var query = ScopedLeads().Include(l => l.AssignedTo).AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(l => l.Name.Contains(q) || l.Mobile.Contains(q));
        if (status.HasValue)
            query = query.Where(l => l.Status == status.Value);
        if (IsAdmin && counsellorId.HasValue)
            query = counsellorId.Value == 0
                ? query.Where(l => l.AssignedToId == null)
                : query.Where(l => l.AssignedToId == counsellorId.Value);
        if (state == "open") query = query.Where(l => !l.IsConverted);
        if (state == "converted") query = query.Where(l => l.IsConverted);

        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, pages);

        var vm = new LeadListViewModel
        {
            Leads = await query.OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
                .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync(),
            Q = q, Status = status, CounsellorId = counsellorId, State = state,
            Page = page, TotalPages = pages, TotalCount = total,
            Counsellors = await CounsellorOptions(activeOnly: false)
        };
        return View(vm);
    }

    // ---------- create / edit ----------
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await FillForm("Add lead");
        return View("Form", new LeadForm { AssignedToId = IsAdmin ? null : CurrentUserId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LeadForm m)
    {
        var mobile = PhoneHelper.Normalize(m.Mobile);
        if (mobile == null) ModelState.AddModelError(nameof(m.Mobile), "Enter a valid 10-digit mobile number.");
        else if (await Db.Leads.AnyAsync(l => l.Mobile == mobile))
            ModelState.AddModelError(nameof(m.Mobile), "A lead with this mobile number already exists.");

        if (!ModelState.IsValid) { await FillForm("Add lead"); return View("Form", m); }

        var lead = new Lead
        {
            Name = m.Name.Trim(), Mobile = mobile!, Email = m.Email?.Trim(), Status = m.Status,
            Source = m.Source?.Trim(), Remarks = m.Remarks?.Trim(),
            AssignedToId = IsAdmin ? m.AssignedToId : CurrentUserId
        };
        Db.Leads.Add(lead);
        await Db.SaveChangesAsync();
        TempData["Success"] = "Lead added.";
        return RedirectToAction(nameof(Details), new { id = lead.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var l = await Db.Leads.FindAsync(id);
        if (l == null || !CanAccess(l)) return NotFound();
        await FillForm("Edit lead");
        return View("Form", new LeadForm
        {
            Id = l.Id, Name = l.Name, Mobile = l.Mobile, Email = l.Email, Status = l.Status,
            Source = l.Source, Remarks = l.Remarks, AssignedToId = l.AssignedToId
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LeadForm m)
    {
        var l = await Db.Leads.FindAsync(id);
        if (l == null || !CanAccess(l)) return NotFound();

        var mobile = PhoneHelper.Normalize(m.Mobile);
        if (mobile == null) ModelState.AddModelError(nameof(m.Mobile), "Enter a valid 10-digit mobile number.");
        else if (await Db.Leads.AnyAsync(x => x.Mobile == mobile && x.Id != id))
            ModelState.AddModelError(nameof(m.Mobile), "Another lead already uses this mobile number.");

        if (!ModelState.IsValid) { await FillForm("Edit lead"); return View("Form", m); }

        l.Name = m.Name.Trim(); l.Mobile = mobile!; l.Email = m.Email?.Trim(); l.Status = m.Status;
        l.Source = m.Source?.Trim(); l.Remarks = m.Remarks?.Trim();
        if (IsAdmin) l.AssignedToId = m.AssignedToId;
        await Db.SaveChangesAsync();
        TempData["Success"] = "Lead updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task FillForm(string title)
    {
        ViewBag.Title = title;
        ViewBag.Counsellors = await CounsellorOptions();
    }

    // ---------- details ----------
    public async Task<IActionResult> Details(int id)
    {
        var lead = await Db.Leads
            .Include(l => l.AssignedTo)
            .Include(l => l.Student)
            .Include(l => l.Followups).ThenInclude(f => f.Counsellor)
            .Include(l => l.Payments).ThenInclude(p => p.ReceivedBy)
            .FirstOrDefaultAsync(l => l.Id == id);
        if (lead == null || !CanAccess(lead)) return NotFound();

        ViewBag.Counsellors = await CounsellorOptions();
        return View(lead);
    }

    // ---------- assign (admin) ----------
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Assign(int[] ids, int counsellorId, string? returnUrl)
    {
        if (ids == null || ids.Length == 0)
        {
            TempData["Error"] = "Select at least one lead.";
            return Back(returnUrl, nameof(Index));
        }
        var counsellor = await Db.Users.FirstOrDefaultAsync(u => u.Id == counsellorId && u.Role == Roles.Counsellor && u.IsActive);
        if (counsellor == null)
        {
            TempData["Error"] = "Choose an active counsellor.";
            return Back(returnUrl, nameof(Index));
        }

        var leads = await Db.Leads.Where(l => ids.Contains(l.Id)).ToListAsync();
        foreach (var l in leads) l.AssignedToId = counsellor.Id;
        await Db.SaveChangesAsync();
        TempData["Success"] = $"{leads.Count} lead(s) assigned to {counsellor.FullName}.";
        return Back(returnUrl, nameof(Index));
    }

    // ---------- payment ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddPayment(int leadId, decimal amount, string mode, string? referenceNo, string? remarks, DateTime? paymentDate)
    {
        var lead = await Db.Leads.FindAsync(leadId);
        if (lead == null || !CanAccess(lead)) return NotFound();

        if (amount <= 0)
        {
            TempData["Error"] = "Amount must be greater than zero.";
            return RedirectToAction(nameof(Details), new { id = leadId });
        }

        Db.Payments.Add(new Payment
        {
            LeadId = leadId, Amount = amount, Mode = string.IsNullOrWhiteSpace(mode) ? "Cash" : mode,
            ReferenceNo = referenceNo?.Trim(), Remarks = remarks?.Trim(),
            PaymentDate = paymentDate ?? DateTime.Now, ReceivedById = CurrentUserId
        });
        await Db.SaveChangesAsync();
        TempData["Success"] = "Payment received.";
        return RedirectToAction(nameof(Details), new { id = leadId });
    }

    // ---------- convert to student ----------
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Convert(int leadId, string? course, decimal totalFee)
    {
        var lead = await Db.Leads.Include(l => l.Payments).FirstOrDefaultAsync(l => l.Id == leadId);
        if (lead == null || !CanAccess(lead)) return NotFound();

        string? error = null;
        if (lead.IsConverted) error = "This lead is already a student.";
        else if (!lead.Payments.Any()) error = "Receive a payment before converting the lead to a student.";
        else if (lead.AssignedToId == null) error = "Assign the lead to a counsellor before converting.";
        else if (totalFee <= 0) error = "Enter the total course fee.";

        if (error != null)
        {
            TempData["Error"] = error;
            return RedirectToAction(nameof(Details), new { id = leadId });
        }

        lead.IsConverted = true;
        lead.ConvertedAt = DateTime.Now;
        Db.Students.Add(new Student
        {
            LeadId = lead.Id, Name = lead.Name, Mobile = lead.Mobile, Email = lead.Email,
            CounsellorId = lead.AssignedToId!.Value, Course = course?.Trim(),
            TotalFee = totalFee, AdmissionDate = DateTime.Now
        });
        // pending followups no longer needed
        var pending = await Db.Followups.Where(f => f.LeadId == lead.Id && f.Status == FollowupStatus.Pending).ToListAsync();
        foreach (var f in pending)
        {
            f.Status = FollowupStatus.Done;
            f.CompletedAt = DateTime.Now;
            f.Outcome = "Closed - lead converted to student";
        }
        await Db.SaveChangesAsync();
        TempData["Success"] = $"{lead.Name} is now a student.";
        return RedirectToAction(nameof(Details), new { id = leadId });
    }

    // ---------- bulk import ----------
    [HttpGet]
    public async Task<IActionResult> Import()
    {
        ViewBag.Counsellors = await CounsellorOptions();
        return View(new ImportResult());
    }

    public IActionResult Template() =>
        File(ExcelHelper.LeadTemplate(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "lead-import-template.xlsx");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(IFormFile? file, int? counsellorId)
    {
        ViewBag.Counsellors = await CounsellorOptions();
        var result = new ImportResult();

        if (file == null || file.Length == 0) { result.Errors.Add("Choose an .xlsx file."); return View(result); }
        if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)) { result.Errors.Add("Only .xlsx files are supported."); return View(result); }
        if (file.Length > 5 * 1024 * 1024) { result.Errors.Add("File is larger than 5 MB."); return View(result); }

        int? assignTo = IsAdmin ? counsellorId : CurrentUserId;
        if (assignTo.HasValue && !await Db.Users.AnyAsync(u => u.Id == assignTo && u.Role == Roles.Counsellor && u.IsActive))
        {
            result.Errors.Add("Selected counsellor is not valid.");
            return View(result);
        }

        try
        {
            using var stream = file.OpenReadStream();
            using var wb = new XLWorkbook(stream);
            var ws = wb.Worksheet(1);
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 0;
            if (lastRow < 2) { result.Errors.Add("The sheet has no data rows."); return View(result); }

            // Find columns by header text; fall back to A, B, C.
            int nameCol = 1, mobileCol = 2, statusCol = 3;
            foreach (var c in ws.Row(1).CellsUsed())
            {
                var h = c.GetString().Replace(" ", "").ToLowerInvariant();
                if (h is "leadname" or "name") nameCol = c.Address.ColumnNumber;
                else if (h is "mobile" or "mobileno" or "mobilenumber" or "phone") mobileCol = c.Address.ColumnNumber;
                else if (h is "leadstatus" or "status") statusCol = c.Address.ColumnNumber;
            }

            var existing = (await Db.Leads.Select(l => l.Mobile).ToListAsync()).ToHashSet();
            var newLeads = new List<Lead>();

            for (var r = 2; r <= lastRow; r++)
            {
                var row = ws.Row(r);
                if (row.IsEmpty()) continue;

                var name = CellText(row.Cell(nameCol));
                var rawMobile = CellText(row.Cell(mobileCol));
                var rawStatus = CellText(row.Cell(statusCol));

                if (string.IsNullOrWhiteSpace(name)) { result.Errors.Add($"Row {r}: lead name is missing."); continue; }
                if (name.Length > 100) { result.Errors.Add($"Row {r}: lead name is longer than 100 characters."); continue; }

                var mobile = PhoneHelper.Normalize(rawMobile);
                if (mobile == null) { result.Errors.Add($"Row {r}: invalid mobile '{rawMobile}'."); continue; }

                var status = LeadTemperature.Cold;
                if (!string.IsNullOrWhiteSpace(rawStatus) &&
                    (char.IsDigit(rawStatus[0]) || !Enum.TryParse(rawStatus, true, out status) || !Enum.IsDefined(status)))
                { result.Errors.Add($"Row {r}: status '{rawStatus}' must be Hot, Warm or Cold."); continue; }

                if (!existing.Add(mobile)) { result.Duplicates++; continue; }

                newLeads.Add(new Lead { Name = name, Mobile = mobile, Status = status, AssignedToId = assignTo, Source = "Excel import" });
            }

            if (newLeads.Count > 0)
            {
                Db.Leads.AddRange(newLeads);
                await Db.SaveChangesAsync();
            }
            result.Imported = newLeads.Count;
            result.Done = true;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException or NotSupportedException)
        {
            result.Errors.Add("Could not read the file. Make sure it is a valid .xlsx workbook.");
        }
        return View(result);
    }

    private static string CellText(IXLCell c) =>
        c.DataType == XLDataType.Number ? c.GetDouble().ToString("0") : c.GetString().Trim();
}
