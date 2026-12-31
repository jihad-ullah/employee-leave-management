using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using EmployeeLeave.Api.Middleware;
using EmployeeLeave.Api.Repositories;

namespace EmployeeLeave.Api.Services;

public class LeaveTypeService : ILeaveTypeService
{
    private readonly ILeaveTypeRepository _repo;

    public LeaveTypeService(ILeaveTypeRepository repo)
    {
        _repo = repo;
    }

    public async Task<PagedResultDto<LeaveTypeDto>> GetAllAsync(LeaveTypeQueryDto query)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 10 : query.PageSize;

        var (items, totalCount) = await _repo.GetPagedAsync(query);

        return new PagedResultDto<LeaveTypeDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<LeaveTypeDto> GetByIdAsync(int id)
    {
        var lt = await _repo.GetByIdAsync(id)
            ?? throw new AppException("Leave type not found.", 404);

        return MapToDto(lt);
    }

    public async Task<LeaveTypeDto> CreateAsync(CreateLeaveTypeDto dto, int actorUserId)
    {
        var name = dto.Name.Trim();
        if (await _repo.NameExistsAsync(name))
            throw new AppException("A leave type with this name already exists.", 409);

        var leaveType = new LeaveType
        {
            Name = name,
            Description = dto.Description?.Trim(),
            DefaultDaysPerYear = dto.DefaultDaysPerYear,
            IsPaid = dto.IsPaid,
            IsActive = true
        };

        await _repo.AddAsync(leaveType);
        await _repo.SaveChangesAsync();

        // Automatically allocate balances for active users for current & next year
        var userIds = await _repo.GetActiveUserIdsAsync();
        var currentYear = DateTime.UtcNow.Year;
        var balances = new List<LeaveBalance>();

        foreach (var uid in userIds)
        {
            foreach (var year in new[] { currentYear, currentYear + 1 })
            {
                balances.Add(new LeaveBalance
                {
                    UserId = uid,
                    LeaveTypeId = leaveType.Id,
                    Year = year,
                    AllocatedDays = leaveType.DefaultDaysPerYear,
                    UsedDays = 0
                });
            }
        }

        if (balances.Count > 0)
            await _repo.AddLeaveBalancesAsync(balances);

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "LeaveTypeCreated",
            EntityName = "LeaveType",
            EntityId = leaveType.Id,
            Details = $"Created leave type: {leaveType.Name} ({leaveType.DefaultDaysPerYear} days/year)"
        });
        await _repo.SaveChangesAsync();

        return MapToDto(leaveType);
    }

    public async Task<LeaveTypeDto> UpdateAsync(int id, UpdateLeaveTypeDto dto, int actorUserId)
    {
        var lt = await _repo.GetByIdAsync(id)
            ?? throw new AppException("Leave type not found.", 404);

        var name = dto.Name.Trim();
        if (await _repo.NameExistsAsync(name, id))
            throw new AppException("Another leave type with this name already exists.", 409);

        lt.Name = name;
        lt.Description = dto.Description?.Trim();
        lt.DefaultDaysPerYear = dto.DefaultDaysPerYear;
        lt.IsPaid = dto.IsPaid;
        lt.IsActive = dto.IsActive;

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "LeaveTypeUpdated",
            EntityName = "LeaveType",
            EntityId = lt.Id,
            Details = $"Updated leave type: {lt.Name} ({lt.DefaultDaysPerYear} days/year, Active: {lt.IsActive})"
        });
        await _repo.SaveChangesAsync();

        return MapToDto(lt);
    }

    public async Task DeleteAsync(int id, int actorUserId)
    {
        var lt = await _repo.GetByIdAsync(id)
            ?? throw new AppException("Leave type not found.", 404);

        if (await _repo.IsInUseAsync(id))
            throw new AppException("Cannot delete this leave type because it is already used in leave requests. Deactivate it instead.", 409);

        var name = lt.Name;
        await _repo.RemoveUnusedBalancesAsync(id);
        _repo.Delete(lt);

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "LeaveTypeDeleted",
            EntityName = "LeaveType",
            EntityId = id,
            Details = $"Deleted leave type: {name}"
        });
        await _repo.SaveChangesAsync();
    }

    private static LeaveTypeDto MapToDto(LeaveType lt) => new()
    {
        Id = lt.Id,
        Name = lt.Name,
        Description = lt.Description,
        DefaultDaysPerYear = lt.DefaultDaysPerYear,
        IsPaid = lt.IsPaid,
        IsActive = lt.IsActive
    };
}