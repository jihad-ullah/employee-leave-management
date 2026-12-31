using EmployeeLeave.Api.Data;
using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeave.Api.Repositories;

public class DepartmentRepository : IDepartmentRepository
{
    private readonly AppDbContext _db;

    public DepartmentRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(List<Department> Items, int TotalCount)> GetPagedAsync(DepartmentQueryDto query)
    {
        var q = _db.Departments
            .AsNoTracking()
            .Include(d => d.Users)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(d =>
                d.Name.ToLower().Contains(term) ||
                (d.Description != null && d.Description.ToLower().Contains(term)));
        }

        if (query.IsActive.HasValue)
        {
            q = q.Where(d => d.IsActive == query.IsActive.Value);
        }

        var isDesc = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLowerInvariant() switch
        {
            "createdat" => isDesc ? q.OrderByDescending(d => d.CreatedAt) : q.OrderBy(d => d.CreatedAt),
            "employeecount" => isDesc ? q.OrderByDescending(d => d.Users.Count) : q.OrderBy(d => d.Users.Count),
            _ => isDesc ? q.OrderByDescending(d => d.Name) : q.OrderBy(d => d.Name)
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

    public async Task<Department?> GetByIdAsync(int id)
    {
        return await _db.Departments
            .Include(d => d.Users)
            .FirstOrDefaultAsync(d => d.Id == id);
    }

    public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        var normalized = name.Trim().ToLower();
        return await _db.Departments.AnyAsync(d =>
            d.Name.ToLower() == normalized &&
            (!excludeId.HasValue || d.Id != excludeId.Value));
    }

    public async Task<bool> HasUsersAsync(int departmentId)
    {
        return await _db.Users.AnyAsync(u => u.DepartmentId == departmentId);
    }

    public async Task AddAsync(Department department)
    {
        await _db.Departments.AddAsync(department);
    }

    public void Delete(Department department)
    {
        _db.Departments.Remove(department);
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