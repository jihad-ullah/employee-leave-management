using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using EmployeeLeave.Api.Middleware;
using EmployeeLeave.Api.Repositories;

namespace EmployeeLeave.Api.Services;

public class HolidayService : IHolidayService
{
    private readonly IHolidayRepository _repo;

    public HolidayService(IHolidayRepository repo)
    {
        _repo = repo;
    }

    public async Task<PagedResultDto<HolidayDto>> GetAllAsync(HolidayQueryDto query)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        var (items, totalCount) = await _repo.GetPagedAsync(query);

        return new PagedResultDto<HolidayDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<HolidayDto> GetByIdAsync(int id)
    {
        var holiday = await _repo.GetByIdAsync(id)
            ?? throw new AppException("Holiday not found.", 404);

        return MapToDto(holiday);
    }

    public async Task<HolidayDto> CreateAsync(CreateHolidayDto dto, int actorUserId)
    {
        if (await _repo.DateExistsAsync(dto.Date))
            throw new AppException($"A holiday already exists on {dto.Date:yyyy-MM-dd}.", 409);

        var holiday = new Holiday
        {
            Name = dto.Name.Trim(),
            Date = dto.Date,
            IsRecurring = dto.IsRecurring
        };

        await _repo.AddAsync(holiday);
        await _repo.SaveChangesAsync();

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "HolidayCreated",
            EntityName = "Holiday",
            EntityId = holiday.Id,
            Details = $"Added holiday: {holiday.Name} ({holiday.Date:yyyy-MM-dd})"
        });
        await _repo.SaveChangesAsync();

        return MapToDto(holiday);
    }

    public async Task<HolidayDto> UpdateAsync(int id, UpdateHolidayDto dto, int actorUserId)
    {
        var holiday = await _repo.GetByIdAsync(id)
            ?? throw new AppException("Holiday not found.", 404);

        if (await _repo.DateExistsAsync(dto.Date, id))
            throw new AppException($"Another holiday already exists on {dto.Date:yyyy-MM-dd}.", 409);

        holiday.Name = dto.Name.Trim();
        holiday.Date = dto.Date;
        holiday.IsRecurring = dto.IsRecurring;

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "HolidayUpdated",
            EntityName = "Holiday",
            EntityId = holiday.Id,
            Details = $"Updated holiday: {holiday.Name} ({holiday.Date:yyyy-MM-dd})"
        });
        await _repo.SaveChangesAsync();

        return MapToDto(holiday);
    }

    public async Task DeleteAsync(int id, int actorUserId)
    {
        var holiday = await _repo.GetByIdAsync(id)
            ?? throw new AppException("Holiday not found.", 404);

        var summary = $"{holiday.Name} ({holiday.Date:yyyy-MM-dd})";
        _repo.Delete(holiday);

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = actorUserId,
            Action = "HolidayDeleted",
            EntityName = "Holiday",
            EntityId = id,
            Details = $"Deleted holiday: {summary}"
        });
        await _repo.SaveChangesAsync();
    }

    private static HolidayDto MapToDto(Holiday h) => new()
    {
        Id = h.Id,
        Name = h.Name,
        Date = h.Date,
        IsRecurring = h.IsRecurring
    };
}