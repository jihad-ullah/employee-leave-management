using EmployeeLeave.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeave.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        // 1. Departments
        if (!await db.Departments.AnyAsync())
        {
            db.Departments.AddRange(
                new Department { Name = "IT", Description = "Software, Networking & Cybersecurity" },
                new Department { Name = "Human Resources", Description = "People Operations & Leave Management" },
                new Department { Name = "Finance", Description = "Accounting & Payroll" }
            );
            await db.SaveChangesAsync();
        }

        // 2. Leave Types
        if (!await db.LeaveTypes.AnyAsync())
        {
            db.LeaveTypes.AddRange(
                new LeaveType { Name = "Annual Leave", Description = "Paid yearly vacation leave", DefaultDaysPerYear = 14, IsPaid = true },
                new LeaveType { Name = "Sick Leave", Description = "Medical or health-related leave", DefaultDaysPerYear = 10, IsPaid = true },
                new LeaveType { Name = "Casual Leave", Description = "Short personal or urgent leave", DefaultDaysPerYear = 7, IsPaid = true },
                new LeaveType { Name = "Unpaid Leave", Description = "Leave without pay when quota is exhausted", DefaultDaysPerYear = 30, IsPaid = false }
            );
            await db.SaveChangesAsync();
        }

        // 3. Demo Users (HRAdmin, Manager, Employee)
        if (!await db.Users.AnyAsync())
        {
            var itDept = await db.Departments.FirstAsync(d => d.Name == "IT");
            var hrDept = await db.Departments.FirstAsync(d => d.Name == "Human Resources");

            var hrAdmin = new User
            {
                FullName = "System HR Admin",
                Email = "hr@company.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                Role = "HRAdmin",
                JobTitle = "HR Manager",
                Phone = "01700000001",
                DepartmentId = hrDept.Id
            };

            var manager = new User
            {
                FullName = "Tanvir Ahmed",
                Email = "manager@company.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager@123"),
                Role = "Manager",
                JobTitle = "Engineering Manager",
                Phone = "01700000002",
                DepartmentId = itDept.Id
            };

            db.Users.AddRange(hrAdmin, manager);
            await db.SaveChangesAsync();

            var employee = new User
            {
                FullName = "Md. Jihad Ullah",
                Email = "employee@company.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Employee@123"),
                Role = "Employee",
                JobTitle = "Software Engineer",
                Phone = "01700000003",
                DepartmentId = itDept.Id,
                ManagerId = manager.Id
            };

            db.Users.Add(employee);
            await db.SaveChangesAsync();

            // 4. Leave Balances for current year and next year (2026 & 2027)
            var users = new[] { hrAdmin, manager, employee };
            var leaveTypes = await db.LeaveTypes.ToListAsync();
            var currentYear = DateTime.UtcNow.Year;
            var years = new[] { currentYear, currentYear + 1 };

            foreach (var user in users)
            {
                foreach (var year in years)
                {
                    foreach (var lt in leaveTypes)
                    {
                        db.LeaveBalances.Add(new LeaveBalance
                        {
                            UserId = user.Id,
                            LeaveTypeId = lt.Id,
                            Year = year,
                            AllocatedDays = lt.DefaultDaysPerYear,
                            UsedDays = 0
                        });
                    }
                }
            }

            // 5. Initial Activity Log
            db.ActivityLogs.Add(new ActivityLog
            {
                UserId = hrAdmin.Id,
                Action = "SystemSeeded",
                EntityName = "System",
                Details = "Initial departments, leave types, demo users, and leave balances seeded."
            });

            await db.SaveChangesAsync();
        }

        // 6. Sample Public Holidays
        if (!await db.Holidays.AnyAsync())
        {
            db.Holidays.AddRange(
                new Holiday { Name = "Victory Day", Date = new DateOnly(2026, 12, 16), IsRecurring = true },
                new Holiday { Name = "International Mother Language Day", Date = new DateOnly(2027, 2, 21), IsRecurring = true },
                new Holiday { Name = "Independence Day", Date = new DateOnly(2027, 3, 26), IsRecurring = true },
                new Holiday { Name = "Bengali New Year (Pohela Boishakh)", Date = new DateOnly(2027, 4, 14), IsRecurring = true },
                new Holiday { Name = "May Day", Date = new DateOnly(2027, 5, 1), IsRecurring = true }
            );
            await db.SaveChangesAsync();
        }
    }
}