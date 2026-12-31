using EmployeeLeave.Api.DTOs;

namespace EmployeeLeave.Api.Services;

public interface ILeaveTypeService
{
    Task<PagedResultDto<LeaveTypeDto>> GetAllAsync(LeaveTypeQueryDto query);
    Task<LeaveTypeDto> GetByIdAsync(int id);
    Task<LeaveTypeDto> CreateAsync(CreateLeaveTypeDto dto, int actorUserId);
    Task<LeaveTypeDto> UpdateAsync(int id, UpdateLeaveTypeDto dto, int actorUserId);
    Task DeleteAsync(int id, int actorUserId);
}