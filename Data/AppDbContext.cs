using LeadManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LeadManagementSystem.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Followup> Followups => Set<Followup>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Student> Students => Set<Student>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>(e =>
        {
            e.ToTable("Users");
            e.HasIndex(x => x.Email).IsUnique();
        });

        b.Entity<Lead>(e =>
        {
            e.HasIndex(x => x.Mobile).IsUnique();
            e.HasIndex(x => x.AssignedToId);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.HasOne(x => x.AssignedTo).WithMany(u => u.Leads)
                .HasForeignKey(x => x.AssignedToId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Followup>(e =>
        {
            e.HasIndex(x => new { x.CounsellorId, x.Status, x.DueDate });
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(10);
            e.HasOne(x => x.Lead).WithMany(l => l.Followups)
                .HasForeignKey(x => x.LeadId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Counsellor).WithMany()
                .HasForeignKey(x => x.CounsellorId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.HasIndex(x => x.PaymentDate);
            e.HasOne(x => x.Lead).WithMany(l => l.Payments)
                .HasForeignKey(x => x.LeadId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ReceivedBy).WithMany()
                .HasForeignKey(x => x.ReceivedById).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Student>(e =>
        {
            e.Property(x => x.TotalFee).HasColumnType("decimal(18,2)");
            e.HasIndex(x => x.LeadId).IsUnique();
            e.HasOne(x => x.Lead).WithOne(l => l.Student)
                .HasForeignKey<Student>(x => x.LeadId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Counsellor).WithMany()
                .HasForeignKey(x => x.CounsellorId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
