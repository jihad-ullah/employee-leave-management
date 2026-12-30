using EmployeeLeave.Api.Data;
using EmployeeLeave.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeave.Api.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _db.Users
            .Include(u => u.Department)
            .Include(u => u.Manager)
            .FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<User?> GetByIdWithDetailsAsync(int id)
    {
        return await _db.Users
            .Include(u => u.Department)
            .Include(u => u.Manager)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<bool> EmailExistsAsync(string email)
    {
        return await _db.Users.AnyAsync(u => u.Email == email);
    }

    public async Task<bool> DepartmentExistsAsync(int departmentId)
    {
        return await _db.Departments.AnyAsync(d => d.Id == departmentId && d.IsActive);
    }

    public async Task<List<LeaveType>> GetActiveLeaveTypesAsync()
    {
        return await _db.LeaveTypes.Where(lt => lt.IsActive).ToListAsync();
    }

    public async Task AddAsync(User user)
    {
        await _db.Users.AddAsync(user);
    }

    public async Task AddLeaveBalancesAsync(IEnumerable<LeaveBalance> balances)
    {
        await _db.LeaveBalances.AddRangeAsync(balances);
    }

    public async Task AddActivityLogAsync(ActivityLog log)
    {
        await _db.ActivityLogs.AddAsync(log);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }
}