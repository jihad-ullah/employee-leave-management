using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using EmployeeLeave.Api.Middleware;
using EmployeeLeave.Api.Repositories;

namespace EmployeeLeave.Api.Services;

public class EmployeeService : IEmployeeService
{
    private static readonly HashSet<string> AllowedRoles = new(StringComparer.Ordinal)
    {
        "Employee", "Manager", "HRAdmin"
    };

    private readonly IEmployeeRepository _repo;

    public EmployeeService(IEmployeeRepository repo)
    {
        _repo = repo;
    }

    public async Task<PagedResultDto<EmployeeDto>> GetAllAsync(EmployeeQueryDto query)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 10 : query.PageSize;

        var (items, totalCount) = await _repo.GetPagedAsync(query);

        return new PagedResultDto<EmployeeDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<EmployeeDto> GetByIdAsync(int id)
    {
        var user = await _repo.GetByIdWithDetailsAsync(id)
            ?? throw new AppException("Employee not found.", 404);

        return MapToDto(user);
    }

    public async Task<List<ManagerOptionDto>> GetManagersAsync()
    {
        var managers = await _repo.GetManagersAsync();
        return managers.Select(m => new ManagerOptionDto
        {
            Id = m.Id,
            FullName = m.FullName,
            Email = m.Email,
            Role = m.Role,
            DepartmentName = m.Department?.Name
        }).ToList();
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, int actorUserId)
    {
        var role = dto.Role.Trim();
        if (!AllowedRoles.Contains(role))
            throw new AppException("Role must be Employee, Manager, or HRAdmin.", 400);

        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _repo.EmailExistsAsync(email))
            throw new AppException("An employee with this email already exists.", 409);

        int? departmentId = dto.DepartmentId is > 0 ? dto.DepartmentId : null;
        if (departmentId.HasValue && !await _repo.DepartmentExistsAsync(departmentId.Value))
            throw new AppException("Selected department does not exist or is inactive.", 400);

        int? managerId = dto.ManagerId is > 0 ? dto.ManagerId : null;
        if (managerId.HasValue && !await _repo.ManagerExistsAsync(managerId.Value))
            throw new AppException("Selected manager must be an active Manager or HRAdmin.", 400);

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = role,
            Phone = dto.Phone?.Trim(),
            JobTitle = dto.JobTitle?.Trim(),
            DepartmentId = departmentId,
            ManagerId = managerId,
            IsActive = true
        };

        await _repo.AddAsync(user);
        await _repo.SaveChangesAsync();

        // Automatically allocate leave balances for current & next year
        var leaveTypes = await _repo.GetActiveLeaveTypesAsync();
        var currentYear = DateTime.UtcNow.Year;
        var balances = new List<LeaveBalance>();

        foreach (var year in new[] { currentYear, currentYear + 1 })
        {
            foreach (var lt in leaveTypes)
            {
                balances.Add(new LeaveBalance
                {
                    UserId = user.Id,
                    LeaveTypeId = lt.Id,
                    Year = year,
                    AllocatedDays = lt.DefaultDaysPerYear,
                    UsedDays = 0
                });
            }
        }

        if (balances.Count > 0)
            await _repo.AddLeaveBalancesAsync(balances);

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "EmployeeCreated",
            EntityName = "User",
            EntityId = user.Id,
            Details = $"Created employee {user.FullName} ({user.Email}) with role {user.Role}"
        });
        await _repo.SaveChangesAsync();

        var created = await _repo.GetByIdWithDetailsAsync(user.Id) ?? user;
        return MapToDto(created);
    }

    public async Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeDto dto, int actorUserId)
    {
        var user = await _repo.GetByIdWithDetailsAsync(id)
            ?? throw new AppException("Employee not found.", 404);

        var role = dto.Role.Trim();
        if (!AllowedRoles.Contains(role))
            throw new AppException("Role must be Employee, Manager, or HRAdmin.", 400);

        if (id == actorUserId && !dto.IsActive)
            throw new AppException("You cannot deactivate your own account.", 400);

        int? departmentId = dto.DepartmentId is > 0 ? dto.DepartmentId : null;
        if (departmentId.HasValue && !await _repo.DepartmentExistsAsync(departmentId.Value))
            throw new AppException("Selected department does not exist or is inactive.", 400);

        int? managerId = dto.ManagerId is > 0 ? dto.ManagerId : null;
        if (managerId.HasValue)
        {
            if (managerId.Value == id)
                throw new AppException("An employee cannot be their own manager.", 400);

            if (!await _repo.ManagerExistsAsync(managerId.Value))
                throw new AppException("Selected manager must be an active Manager or HRAdmin.", 400);
        }

        user.FullName = dto.FullName.Trim();
        user.Role = role;
        user.Phone = dto.Phone?.Trim();
        user.JobTitle = dto.JobTitle?.Trim();
        user.DepartmentId = departmentId;
        user.ManagerId = managerId;
        user.IsActive = dto.IsActive;

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "EmployeeUpdated",
            EntityName = "User",
            EntityId = user.Id,
            Details = $"Updated employee {user.FullName} (Role: {user.Role}, Active: {user.IsActive})"
        });
        await _repo.SaveChangesAsync();

        var updated = await _repo.GetByIdWithDetailsAsync(user.Id) ?? user;
        return MapToDto(updated);
    }

    public async Task DeleteAsync(int id, int actorUserId)
    {
        if (id == actorUserId)
            throw new AppException("You cannot delete your own account.", 400);

        var user = await _repo.GetByIdWithDetailsAsync(id)
            ?? throw new AppException("Employee not found.", 404);

        if (await _repo.HasDependenciesAsync(id))
            throw new AppException("Cannot delete this employee because they have existing leave records, activity logs, or assigned team members. Deactivate the account instead.", 409);

        var summary = $"{user.FullName} ({user.Email})";
        await _repo.RemoveUnusedBalancesAsync(id);
        _repo.Delete(user);

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "EmployeeDeleted",
            EntityName = "User",
            EntityId = id,
            Details = $"Deleted employee {summary}"
        });
        await _repo.SaveChangesAsync();
    }

    private static EmployeeDto MapToDto(User u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.Role,
        Phone = u.Phone,
        JobTitle = u.JobTitle,
        IsActive = u.IsActive,
        DepartmentId = u.DepartmentId,
        DepartmentName = u.Department?.Name,
        ManagerId = u.ManagerId,
        ManagerName = u.Manager?.FullName,
        CreatedAt = u.CreatedAt
    };
}