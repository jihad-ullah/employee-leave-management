using EmployeeLeave.Api.Data;
using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeave.Api.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly AppDbContext _db;

    public EmployeeRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(List<User> Items, int TotalCount)> GetPagedAsync(EmployeeQueryDto query)
    {
        var q = _db.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .Include(u => u.Manager)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(u =>
                u.FullName.ToLower().Contains(term) ||
                u.Email.ToLower().Contains(term) ||
                (u.JobTitle != null && u.JobTitle.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var role = query.Role.Trim();
            q = q.Where(u => u.Role == role);
        }

        if (query.DepartmentId.HasValue)
            q = q.Where(u => u.DepartmentId == query.DepartmentId.Value);

        if (query.IsActive.HasValue)
            q = q.Where(u => u.IsActive == query.IsActive.Value);

        var isDesc = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLowerInvariant() switch
        {
            "email" => isDesc ? q.OrderByDescending(u => u.Email) : q.OrderBy(u => u.Email),
            "role" => isDesc ? q.OrderByDescending(u => u.Role) : q.OrderBy(u => u.Role),
            "department" => isDesc
                ? q.OrderByDescending(u => u.Department != null ? u.Department.Name : "")
                : q.OrderBy(u => u.Department != null ? u.Department.Name : ""),
            "createdat" => isDesc ? q.OrderByDescending(u => u.CreatedAt) : q.OrderBy(u => u.CreatedAt),
            _ => isDesc ? q.OrderByDescending(u => u.FullName) : q.OrderBy(u => u.FullName)
        };

        var totalCount = await q.CountAsync();
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 10 : query.PageSize;

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<User?> GetByIdWithDetailsAsync(int id)
    {
        return await _db.Users
            .Include(u => u.Department)
            .Include(u => u.Manager)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<List<User>> GetManagersAsync()
    {
        return await _db.Users
            .AsNoTracking()
            .Include(u => u.Department)
            .Where(u => u.IsActive && (u.Role == "Manager" || u.Role == "HRAdmin"))
            .OrderBy(u => u.FullName)
            .ToListAsync();
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
    {
        var normalized = email.Trim().ToLower();
        return await _db.Users.AnyAsync(u =>
            u.Email.ToLower() == normalized &&
            (!excludeId.HasValue || u.Id != excludeId.Value));
    }

    public async Task<bool> DepartmentExistsAsync(int departmentId)
    {
        return await _db.Departments.AnyAsync(d => d.Id == departmentId && d.IsActive);
    }

    public async Task<bool> ManagerExistsAsync(int managerId)
    {
        return await _db.Users.AnyAsync(u =>
            u.Id == managerId &&
            u.IsActive &&
            (u.Role == "Manager" || u.Role == "HRAdmin"));
    }

    public async Task<List<LeaveType>> GetActiveLeaveTypesAsync()
    {
        return await _db.LeaveTypes.Where(lt => lt.IsActive).ToListAsync();
    }

    public async Task<bool> HasDependenciesAsync(int userId)
    {
        if (await _db.LeaveRequests.AnyAsync(lr => lr.EmployeeId == userId || lr.ApproverId == userId))
            return true;

        if (await _db.Users.AnyAsync(u => u.ManagerId == userId))
            return true;

        if (await _db.ActivityLogs.AnyAsync(a => a.UserId == userId))
            return true;

        if (await _db.LeaveBalances.AnyAsync(lb => lb.UserId == userId && lb.UsedDays > 0))
            return true;

        return false;
    }

    public async Task RemoveUnusedBalancesAsync(int userId)
    {
        var balances = await _db.LeaveBalances
            .Where(lb => lb.UserId == userId && lb.UsedDays == 0)
            .ToListAsync();

        _db.LeaveBalances.RemoveRange(balances);
    }

    public async Task AddAsync(User user)
    {
        await _db.Users.AddAsync(user);
    }

    public async Task AddLeaveBalancesAsync(IEnumerable<LeaveBalance> balances)
    {
        await _db.LeaveBalances.AddRangeAsync(balances);
    }

    public void Delete(User user)
    {
        _db.Users.Remove(user);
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