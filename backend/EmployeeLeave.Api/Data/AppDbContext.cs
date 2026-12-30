using EmployeeLeave.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeave.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<User> Users => Set<User>();
    public DbSet<LeaveType> LeaveTypes => Set<LeaveType>();
    public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Department
        modelBuilder.Entity<Department>(entity =>
        {
            entity.Property(d => d.Name).IsRequired().HasMaxLength(100);
            entity.Property(d => d.Description).HasMaxLength(300);
            entity.HasIndex(d => d.Name).IsUnique();
        });

        // User
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable(t =>
                t.HasCheckConstraint("CK_Users_Role", "[Role] IN ('Employee', 'Manager', 'HRAdmin')"));

            entity.Property(u => u.FullName).IsRequired().HasMaxLength(120);
            entity.Property(u => u.Email).IsRequired().HasMaxLength(150);
            entity.Property(u => u.PasswordHash).IsRequired().HasMaxLength(255);
            entity.Property(u => u.Role).IsRequired().HasMaxLength(20);
            entity.Property(u => u.Phone).HasMaxLength(30);
            entity.Property(u => u.JobTitle).HasMaxLength(100);

            entity.HasIndex(u => u.Email).IsUnique();

            entity.HasOne(u => u.Department)
                .WithMany(d => d.Users)
                .HasForeignKey(u => u.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(u => u.Manager)
                .WithMany(m => m.Subordinates)
                .HasForeignKey(u => u.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // LeaveType
        modelBuilder.Entity<LeaveType>(entity =>
        {
            entity.ToTable(t =>
                t.HasCheckConstraint("CK_LeaveTypes_DefaultDays", "[DefaultDaysPerYear] >= 0"));

            entity.Property(lt => lt.Name).IsRequired().HasMaxLength(80);
            entity.Property(lt => lt.Description).HasMaxLength(300);
            entity.HasIndex(lt => lt.Name).IsUnique();
        });

        // LeaveBalance
        modelBuilder.Entity<LeaveBalance>(entity =>
        {
            entity.ToTable(t =>
                t.HasCheckConstraint(
                    "CK_LeaveBalances_Days",
                    "[AllocatedDays] >= 0 AND [UsedDays] >= 0 AND [UsedDays] <= [AllocatedDays]"));

            entity.Property(lb => lb.AllocatedDays).HasPrecision(5, 2);
            entity.Property(lb => lb.UsedDays).HasPrecision(5, 2);
            entity.Property(lb => lb.RowVersion).IsRowVersion();

            entity.HasIndex(lb => new { lb.UserId, lb.LeaveTypeId, lb.Year }).IsUnique();

            entity.HasOne(lb => lb.User)
                .WithMany(u => u.LeaveBalances)
                .HasForeignKey(lb => lb.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(lb => lb.LeaveType)
                .WithMany(lt => lt.LeaveBalances)
                .HasForeignKey(lb => lb.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // LeaveRequest
        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_LeaveRequests_Dates", "[EndDate] >= [StartDate]");
                t.HasCheckConstraint("CK_LeaveRequests_TotalDays", "[TotalDays] > 0");
                t.HasCheckConstraint(
                    "CK_LeaveRequests_Status",
                    "[Status] IN ('Pending', 'Approved', 'Rejected', 'Cancelled')");
            });

            entity.Property(lr => lr.TotalDays).HasPrecision(5, 2);
            entity.Property(lr => lr.Reason).IsRequired().HasMaxLength(500);
            entity.Property(lr => lr.Status).IsRequired().HasMaxLength(20);
            entity.Property(lr => lr.DecisionComment).HasMaxLength(500);

            entity.HasIndex(lr => new { lr.EmployeeId, lr.Status });
            entity.HasIndex(lr => new { lr.StartDate, lr.EndDate });

            entity.HasOne(lr => lr.Employee)
                .WithMany(u => u.LeaveRequests)
                .HasForeignKey(lr => lr.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(lr => lr.Approver)
                .WithMany(u => u.ApprovedRequests)
                .HasForeignKey(lr => lr.ApproverId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(lr => lr.LeaveType)
                .WithMany(lt => lt.LeaveRequests)
                .HasForeignKey(lr => lr.LeaveTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Holiday
        modelBuilder.Entity<Holiday>(entity =>
        {
            entity.Property(h => h.Name).IsRequired().HasMaxLength(120);
            entity.HasIndex(h => h.Date).IsUnique();
        });

        // ActivityLog
        modelBuilder.Entity<ActivityLog>(entity =>
        {
            entity.Property(a => a.Action).IsRequired().HasMaxLength(80);
            entity.Property(a => a.EntityName).IsRequired().HasMaxLength(80);
            entity.Property(a => a.Details).HasMaxLength(1000);
            entity.HasIndex(a => a.CreatedAt);

            entity.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}