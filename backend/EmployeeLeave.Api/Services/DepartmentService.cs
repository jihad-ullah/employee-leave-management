using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using EmployeeLeave.Api.Middleware;
using EmployeeLeave.Api.Repositories;

namespace EmployeeLeave.Api.Services;

public class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _repo;

    public DepartmentService(IDepartmentRepository repo)
    {
        _repo = repo;
    }

    public async Task<PagedResultDto<DepartmentDto>> GetAllAsync(DepartmentQueryDto query)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 10 : query.PageSize;

        var (items, totalCount) = await _repo.GetPagedAsync(query);

        return new PagedResultDto<DepartmentDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<DepartmentDto> GetByIdAsync(int id)
    {
        var dept = await _repo.GetByIdAsync(id)
            ?? throw new AppException("Department not found.", 404);

        return MapToDto(dept);
    }

    public async Task<DepartmentDto> CreateAsync(CreateDepartmentDto dto, int actorUserId)
    {
        var name = dto.Name.Trim();
        if (await _repo.NameExistsAsync(name))
            throw new AppException("A department with this name already exists.", 409);

        var dept = new Department
        {
            Name = name,
            Description = dto.Description?.Trim(),
            IsActive = true
        };

        await _repo.AddAsync(dept);
        await _repo.SaveChangesAsync();

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "DepartmentCreated",
            EntityName = "Department",
            EntityId = dept.Id,
            Details = $"Created department: {dept.Name}"
        });
        await _repo.SaveChangesAsync();

        return MapToDto(dept);
    }

    public async Task<DepartmentDto> UpdateAsync(int id, UpdateDepartmentDto dto, int actorUserId)
    {
        var dept = await _repo.GetByIdAsync(id)
            ?? throw new AppException("Department not found.", 404);

        var name = dto.Name.Trim();
        if (await _repo.NameExistsAsync(name, id))
            throw new AppException("Another department with this name already exists.", 409);

        dept.Name = name;
        dept.Description = dto.Description?.Trim();
        dept.IsActive = dto.IsActive;

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "DepartmentUpdated",
            EntityName = "Department",
            EntityId = dept.Id,
            Details = $"Updated department: {dept.Name} (Active: {dept.IsActive})"
        });
        await _repo.SaveChangesAsync();

        return MapToDto(dept);
    }

    public async Task DeleteAsync(int id, int actorUserId)
    {
        var dept = await _repo.GetByIdAsync(id)
            ?? throw new AppException("Department not found.", 404);

        if (await _repo.HasUsersAsync(id))
            throw new AppException("Cannot delete this department because employees are assigned to it. Deactivate it instead.", 409);

        var name = dept.Name;
        _repo.Delete(dept);

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "DepartmentDeleted",
            EntityName = "Department",
            EntityId = id,
            Details = $"Deleted department: {name}"
        });
        await _repo.SaveChangesAsync();
    }

    private static DepartmentDto MapToDto(Department d) => new()
    {
        Id = d.Id,
        Name = d.Name,
        Description = d.Description,
        IsActive = d.IsActive,
        CreatedAt = d.CreatedAt,
        EmployeeCount = d.Users.Count
    };
}