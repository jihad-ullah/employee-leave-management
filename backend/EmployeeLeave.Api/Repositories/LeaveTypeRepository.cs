using EmployeeLeave.Api.Data;
using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeave.Api.Repositories;

public class LeaveTypeRepository : ILeaveTypeRepository
{
    private readonly AppDbContext _db;

    public LeaveTypeRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(List<LeaveType> Items, int TotalCount)> GetPagedAsync(LeaveTypeQueryDto query)
    {
        var q = _db.LeaveTypes.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(lt =>
                lt.Name.ToLower().Contains(term) ||
                (lt.Description != null && lt.Description.ToLower().Contains(term)));
        }

        if (query.IsPaid.HasValue)
            q = q.Where(lt => lt.IsPaid == query.IsPaid.Value);

        if (query.IsActive.HasValue)
            q = q.Where(lt => lt.IsActive == query.IsActive.Value);

        var isDesc = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLowerInvariant() switch
        {
            "defaultdays" => isDesc ? q.OrderByDescending(lt => lt.DefaultDaysPerYear) : q.OrderBy(lt => lt.DefaultDaysPerYear),
            "ispaid" => isDesc ? q.OrderByDescending(lt => lt.IsPaid) : q.OrderBy(lt => lt.IsPaid),
            _ => isDesc ? q.OrderByDescending(lt => lt.Name) : q.OrderBy(lt => lt.Name)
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

    public async Task<LeaveType?> GetByIdAsync(int id)
    {
        return await _db.LeaveTypes.FirstOrDefaultAsync(lt => lt.Id == id);
    }

    public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        var normalized = name.Trim().ToLower();
        return await _db.LeaveTypes.AnyAsync(lt =>
            lt.Name.ToLower() == normalized &&
            (!excludeId.HasValue || lt.Id != excludeId.Value));
    }

    public async Task<List<int>> GetActiveUserIdsAsync()
    {
        return await _db.Users
            .Where(u => u.IsActive)
            .Select(u => u.Id)
            .ToListAsync();
    }

    public async Task AddLeaveBalancesAsync(IEnumerable<LeaveBalance> balances)
    {
        await _db.LeaveBalances.AddRangeAsync(balances);
    }

    public async Task<bool> IsInUseAsync(int leaveTypeId)
    {
        var hasRequests = await _db.LeaveRequests.AnyAsync(lr => lr.LeaveTypeId == leaveTypeId);
        if (hasRequests) return true;

        return await _db.LeaveBalances.AnyAsync(lb => lb.LeaveTypeId == leaveTypeId && lb.UsedDays > 0);
    }

    public async Task RemoveUnusedBalancesAsync(int leaveTypeId)
    {
        var unused = await _db.LeaveBalances
            .Where(lb => lb.LeaveTypeId == leaveTypeId && lb.UsedDays == 0)
            .ToListAsync();

        _db.LeaveBalances.RemoveRange(unused);
    }

    public async Task AddAsync(LeaveType leaveType)
    {
        await _db.LeaveTypes.AddAsync(leaveType);
    }

    public void Delete(LeaveType leaveType)
    {
        _db.LeaveTypes.Remove(leaveType);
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