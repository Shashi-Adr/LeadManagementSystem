using System.ComponentModel.DataAnnotations;
using LeadManagementSystem.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LeadManagementSystem.ViewModels;

public class LoginViewModel
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password), Display(Name = "Current password")]
    public string CurrentPassword { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 6), DataType(DataType.Password), Display(Name = "New password")]
    public string NewPassword { get; set; } = "";

    [Compare(nameof(NewPassword), ErrorMessage = "Passwords do not match."), DataType(DataType.Password), Display(Name = "Confirm new password")]
    public string ConfirmPassword { get; set; } = "";
}

public class CounsellorForm
{
    public int Id { get; set; }
    [Required, StringLength(100), Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    [Required, Display(Name = "Mobile (10 digits)")] public string Mobile { get; set; } = "";
    [StringLength(100, MinimumLength = 6), DataType(DataType.Password)] public string? Password { get; set; }
    public bool IsActive { get; set; } = true;
}

public class CounsellorRow
{
    public AppUser User { get; set; } = null!;
    public int Leads { get; set; }
    public int Converted { get; set; }
}

public class LeadForm
{
    public int Id { get; set; }
    [Required, StringLength(100), Display(Name = "Lead name")] public string Name { get; set; } = "";
    [Required, Display(Name = "Mobile (10 digits)")] public string Mobile { get; set; } = "";
    [EmailAddress, StringLength(150)] public string? Email { get; set; }
    [Display(Name = "Lead status")] public LeadTemperature Status { get; set; } = LeadTemperature.Warm;
    [StringLength(100)] public string? Source { get; set; }
    [StringLength(500)] public string? Remarks { get; set; }
    [Display(Name = "Assign to")] public int? AssignedToId { get; set; }
}

public class LeadListViewModel
{
    public List<Lead> Leads { get; set; } = new();
    public string? Q { get; set; }
    public LeadTemperature? Status { get; set; }
    public int? CounsellorId { get; set; }
    public string? State { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalCount { get; set; }
    public List<SelectListItem> Counsellors { get; set; } = new();
}

public class ImportResult
{
    public bool Done { get; set; }
    public int Imported { get; set; }
    public int Duplicates { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class DashboardViewModel
{
    public int TotalLeads { get; set; }
    public int Hot { get; set; }
    public int Warm { get; set; }
    public int Cold { get; set; }
    public int Converted { get; set; }
    public int FollowupsToday { get; set; }
    public int FollowupsOverdue { get; set; }
    public decimal CollectedThisMonth { get; set; }
    public List<Followup> TodayList { get; set; } = new();
}

public class ChartSeries
{
    public string Name { get; set; } = "";
    public List<decimal> Data { get; set; } = new();
}

public class ReportViewModel
{
    public string Title { get; set; } = "";
    public string Action { get; set; } = "";
    public string Description { get; set; } = "";
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int? CounsellorId { get; set; }
    public bool IsAdmin { get; set; }
    public List<SelectListItem> Counsellors { get; set; } = new();

    public List<string> Columns { get; set; } = new();
    public List<List<object?>> Rows { get; set; } = new();
    public List<KeyValuePair<string, string>> Summary { get; set; } = new();

    public string ChartType { get; set; } = "bar";
    public bool Stacked { get; set; }
    public string ChartTitle { get; set; } = "";
    public List<string> Labels { get; set; } = new();
    public List<ChartSeries> Series { get; set; } = new();
}
