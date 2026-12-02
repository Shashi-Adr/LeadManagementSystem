using System.ComponentModel.DataAnnotations;

namespace LeadManagementSystem.Models;

public enum LeadTemperature { Hot, Warm, Cold }

public enum FollowupStatus { Pending, Done }

public static class Roles
{
    public const string Admin = "Admin";
    public const string Counsellor = "Counsellor";
}

public class AppUser
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, StringLength(150)] public string Email { get; set; } = "";
    [Required, StringLength(15)] public string Mobile { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    [Required, StringLength(20)] public string Role { get; set; } = Roles.Counsellor;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Lead> Leads { get; set; } = new List<Lead>();
}

public class Lead
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, StringLength(15)] public string Mobile { get; set; } = "";
    [StringLength(150)] public string? Email { get; set; }
    public LeadTemperature Status { get; set; } = LeadTemperature.Cold;
    [StringLength(100)] public string? Source { get; set; }
    [StringLength(500)] public string? Remarks { get; set; }

    public int? AssignedToId { get; set; }
    public AppUser? AssignedTo { get; set; }

    public bool IsConverted { get; set; }
    public DateTime? ConvertedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<Followup> Followups { get; set; } = new List<Followup>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    public Student? Student { get; set; }
}

public class Followup
{
    public int Id { get; set; }
    public int LeadId { get; set; }
    public Lead Lead { get; set; } = null!;
    public int CounsellorId { get; set; }
    public AppUser Counsellor { get; set; } = null!;

    public DateTime DueDate { get; set; }
    [StringLength(500)] public string? Notes { get; set; }
    public FollowupStatus Status { get; set; } = FollowupStatus.Pending;
    [StringLength(500)] public string? Outcome { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class Payment
{
    public int Id { get; set; }
    public int LeadId { get; set; }
    public Lead Lead { get; set; } = null!;
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.Now;
    [StringLength(30)] public string Mode { get; set; } = "Cash";
    [StringLength(100)] public string? ReferenceNo { get; set; }
    [StringLength(300)] public string? Remarks { get; set; }
    public int ReceivedById { get; set; }
    public AppUser ReceivedBy { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class Student
{
    public int Id { get; set; }
    public int LeadId { get; set; }
    public Lead Lead { get; set; } = null!;
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, StringLength(15)] public string Mobile { get; set; } = "";
    [StringLength(150)] public string? Email { get; set; }
    public int CounsellorId { get; set; }
    public AppUser Counsellor { get; set; } = null!;
    [StringLength(100)] public string? Course { get; set; }
    public decimal TotalFee { get; set; }
    public DateTime AdmissionDate { get; set; } = DateTime.Now;
}
