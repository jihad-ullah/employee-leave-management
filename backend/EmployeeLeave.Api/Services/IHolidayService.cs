using EmployeeLeave.Api.DTOs;

namespace EmployeeLeave.Api.Services;

public interface IHolidayService
{
    Task<PagedResultDto<HolidayDto>> GetAllAsync(HolidayQueryDto query);
    Task<HolidayDto> GetByIdAsync(int id);
    Task<HolidayDto> CreateAsync(CreateHolidayDto dto, int actorUserId);
    Task<HolidayDto> UpdateAsync(int id, UpdateHolidayDto dto, int actorUserId);
    Task DeleteAsync(int id, int actorUserId);
}