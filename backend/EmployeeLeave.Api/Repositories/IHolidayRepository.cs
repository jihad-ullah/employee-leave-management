using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;

namespace EmployeeLeave.Api.Repositories;

public interface IHolidayRepository
{
    Task<(List<Holiday> Items, int TotalCount)> GetPagedAsync(HolidayQueryDto query);
    Task<Holiday?> GetByIdAsync(int id);
    Task<bool> DateExistsAsync(DateOnly date, int? excludeId = null);
    Task AddAsync(Holiday holiday);
    void Delete(Holiday holiday);
    Task AddActivityLogAsync(ActivityLog log);
    Task SaveChangesAsync();
}