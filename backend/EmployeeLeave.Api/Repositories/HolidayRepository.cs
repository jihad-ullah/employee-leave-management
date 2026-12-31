using EmployeeLeave.Api.Data;
using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeave.Api.Repositories;

public class HolidayRepository : IHolidayRepository
{
    private readonly AppDbContext _db;

    public HolidayRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(List<Holiday> Items, int TotalCount)> GetPagedAsync(HolidayQueryDto query)
    {
        var q = _db.Holidays.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(h => h.Name.ToLower().Contains(term));
        }

        if (query.Year.HasValue)
            q = q.Where(h => h.Date.Year == query.Year.Value);

        var isDesc = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLowerInvariant() switch
        {
            "name" => isDesc ? q.OrderByDescending(h => h.Name) : q.OrderBy(h => h.Name),
            _ => isDesc ? q.OrderByDescending(h => h.Date) : q.OrderBy(h => h.Date)
        };

        var totalCount = await q.CountAsync();
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<Holiday?> GetByIdAsync(int id)
    {
        return await _db.Holidays.FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<bool> DateExistsAsync(DateOnly date, int? excludeId = null)
    {
        return await _db.Holidays.AnyAsync(h =>
            h.Date == date &&
            (!excludeId.HasValue || h.Id != excludeId.Value));
    }

    public async Task AddAsync(Holiday holiday)
    {
        await _db.Holidays.AddAsync(holiday);
    }

    public void Delete(Holiday holiday)
    {
        _db.Holidays.Remove(holiday);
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