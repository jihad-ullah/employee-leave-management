using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using EmployeeLeave.Api.Middleware;
using EmployeeLeave.Api.Repositories;

namespace EmployeeLeave.Api.Services;

public class LeaveRequestService : ILeaveRequestService
{
    private readonly ILeaveRequestRepository _repo;

    public LeaveRequestService(ILeaveRequestRepository repo)
    {
        _repo = repo;
    }

    public async Task<LeavePreviewDto> PreviewAsync(int employeeId, int leaveTypeId, DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
            throw new AppException("End date cannot be earlier than start date.", 400);

        if (startDate.Year != endDate.Year)
            throw new AppException("Leave requests must start and end within the same calendar year.", 400);

        var leaveType = await _repo.GetActiveLeaveTypeAsync(leaveTypeId)
            ?? throw new AppException("Selected leave type does not exist or is inactive.", 404);

        var (calendarDays, weekendDays, holidayNames, workingDays) =
            await CalculateWorkingDaysAsync(startDate, endDate);

        var hasOverlap = await _repo.HasOverlappingLeaveAsync(employeeId, startDate, endDate);
        var balance = await _repo.GetLeaveBalanceAsync(employeeId, leaveType.Id, startDate.Year);
        decimal? remaining = balance is not null ? balance.AllocatedDays - balance.UsedDays : null;

        var hasSufficientBalance = remaining.HasValue && remaining.Value >= workingDays;
        string? warning = null;

        if (workingDays <= 0)
            warning = "Selected date range contains only weekends (Friday/Saturday) or public holidays.";
        else if (hasOverlap)
            warning = "You already have a Pending or Approved leave request overlapping these dates.";
        else if (!remaining.HasValue)
            warning = $"No leave balance allocated for {leaveType.Name} in {startDate.Year}.";
        else if (!hasSufficientBalance)
            warning = $"Insufficient balance. Required: {workingDays} day(s), Available: {remaining.Value} day(s).";

        return new LeavePreviewDto
        {
            StartDate = startDate,
            EndDate = endDate,
            CalendarDays = calendarDays,
            WeekendDaysExcluded = weekendDays,
            HolidayDaysExcluded = holidayNames.Count,
            ExcludedHolidayNames = holidayNames,
            WorkingDays = workingDays,
            RemainingBalance = remaining,
            HasOverlap = hasOverlap,
            HasSufficientBalance = hasSufficientBalance,
            CanSubmit = warning is null,
            WarningMessage = warning
        };
    }

    public async Task<LeaveRequestDto> CreateAsync(int employeeId, CreateLeaveRequestDto dto)
    {
        var preview = await PreviewAsync(employeeId, dto.LeaveTypeId, dto.StartDate, dto.EndDate);

        if (preview.WorkingDays <= 0)
            throw new AppException(preview.WarningMessage ?? "Leave duration must include at least 1 working day.", 400);

        if (preview.HasOverlap)
            throw new AppException(preview.WarningMessage ?? "Overlapping leave request exists.", 409);

        if (!preview.HasSufficientBalance)
            throw new AppException(preview.WarningMessage ?? "Insufficient leave balance.", 409);

        var request = new LeaveRequest
        {
            EmployeeId = employeeId,
            LeaveTypeId = dto.LeaveTypeId,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            TotalDays = preview.WorkingDays,
            Reason = dto.Reason.Trim(),
            Status = "Pending"
        };

        await _repo.AddAsync(request);
        await _repo.SaveChangesAsync();

        await _repo.AddActivityLogAsync(new ActivityLog
        {
            UserId = employeeId,
            Action = "LeaveSubmitted",
            EntityName = "LeaveRequest",
            EntityId = request.Id,
            Details = $"Submitted leave request #{request.Id} ({request.StartDate:yyyy-MM-dd} to {request.EndDate:yyyy-MM-dd}, {request.TotalDays} day(s))."
        });
        await _repo.SaveChangesAsync();

        var created = await _repo.GetByIdWithDetailsAsync(request.Id) ?? request;
        return MapToDto(created);
    }

    public async Task<PagedResultDto<LeaveRequestDto>> GetMyRequestsAsync(int employeeId, LeaveRequestQueryDto query)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 10 : query.PageSize;

        var (items, totalCount) = await _repo.GetPagedAsync(query, employeeIdFilter: employeeId);

        return new PagedResultDto<LeaveRequestDto>
        {
            Items = items.Select(MapToDto).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<PagedResultDto<LeaveRequestDto>> GetTeamOrAllRequestsAsync(
        int currentUserId,
        string currentRole,
        LeaveRequestQueryDto query)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 10 : query.PageSize;

        if (currentRole == "HRAdmin")
        {
            var (allItems, allTotal) = await _repo.GetPagedAsync(query);
            return new PagedResultDto<LeaveRequestDto>
            {
                Items = allItems.Select(MapToDto).ToList(),
                TotalCount = allTotal,
                Page = page,
                PageSize = pageSize
            };
        }

        if (currentRole == "Manager")
        {
            var manager = await _repo.GetUserByIdAsync(currentUserId)
                ?? throw new AppException("Manager profile not found.", 404);

            var (teamItems, teamTotal) = await _repo.GetPagedAsync(
                query,
                managerIdFilter: currentUserId,
                managerDepartmentId: manager.DepartmentId);

            return new PagedResultDto<LeaveRequestDto>
            {
                Items = teamItems.Select(MapToDto).ToList(),
                TotalCount = teamTotal,
                Page = page,
                PageSize = pageSize
            };
        }

        throw new AppException("You do not have permission to view team leave requests.", 403);
    }

    public async Task<LeaveRequestDto> GetByIdAsync(int id, int currentUserId, string currentRole)
    {
        var request = await _repo.GetByIdWithDetailsAsync(id)
            ?? throw new AppException("Leave request not found.", 404);

        // Object-level authorization (BOLA / IDOR protection)
        if (currentRole == "Employee" && request.EmployeeId != currentUserId)
            throw new AppException("You can only view your own leave requests.", 403);

        if (currentRole == "Manager" && request.EmployeeId != currentUserId)
        {
            var manager = await _repo.GetUserByIdAsync(currentUserId);
            var isSubordinate = request.Employee.ManagerId == currentUserId;
            var isUnassignedInSameDept = request.Employee.ManagerId == null &&
                                         manager?.DepartmentId != null &&
                                         request.Employee.DepartmentId == manager.DepartmentId;

            if (!isSubordinate && !isUnassignedInSameDept)
                throw new AppException("You can only view leave requests for your team.", 403);
        }

        return MapToDto(request);
    }

    public async Task<LeaveRequestDto> ProcessDecisionAsync(
        int id,
        int approverId,
        string approverRole,
        LeaveDecisionDto dto)
    {
        var decision = dto.Decision.Trim();
        if (decision != "Approved" && decision != "Rejected")
            throw new AppException("Decision must be either 'Approved' or 'Rejected'.", 400);

        if (decision == "Rejected" && string.IsNullOrWhiteSpace(dto.Comment))
            throw new AppException("A comment is required when rejecting a leave request.", 400);

        var request = await _repo.GetByIdWithDetailsAsync(id)
            ?? throw new AppException("Leave request not found.", 404);

        if (request.EmployeeId == approverId)
            throw new AppException("You cannot approve or reject your own leave request.", 403);

        if (approverRole == "Manager")
        {
            var manager = await _repo.GetUserByIdAsync(approverId);
            var isSubordinate = request.Employee.ManagerId == approverId;
            var isUnassignedInSameDept = request.Employee.ManagerId == null &&
                                         manager?.DepartmentId != null &&
                                         request.Employee.DepartmentId == manager.DepartmentId;

            if (!isSubordinate && !isUnassignedInSameDept)
                throw new AppException("You can only process leave requests for your team.", 403);
        }

        // Executes dbo.sp_ProcessLeaveDecision inside SQL Server transaction
        var spResult = await _repo.ProcessDecisionViaStoredProcAsync(id, approverId, decision, dto.Comment);

        if (!spResult.Success)
            throw new AppException(spResult.Message, spResult.StatusCode);

        var updated = await _repo.GetByIdWithDetailsAsync(id)
            ?? throw new AppException("Leave request not found after update.", 404);

        return MapToDto(updated);
    }

    public async Task<LeaveRequestDto> CancelAsync(int id, int currentUserId, string currentRole)
    {
        var request = await _repo.GetByIdWithDetailsAsync(id)
            ?? throw new AppException("Leave request not found.", 404);

        var isOwner = request.EmployeeId == currentUserId;
        var isHr = currentRole == "HRAdmin";

        if (!isOwner && !isHr)
            throw new AppException("You do not have permission to cancel this leave request.", 403);

        if (request.Status == "Cancelled" || request.Status == "Rejected")
            throw new AppException($"Cannot cancel a leave request that is already {request.Status}.", 409);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (request.Status == "Approved" && !isHr && request.StartDate <= today)
            throw new AppException("Approved leave that has already started cannot be cancelled by an employee. Please contact HR.", 409);

        await _repo.CancelLeaveWithTransactionAsync(request, currentUserId);

        var updated = await _repo.GetByIdWithDetailsAsync(id) ?? request;
        return MapToDto(updated);
    }

    public async Task<List<LeaveBalanceDto>> GetBalancesAsync(
        int targetUserId,
        int year,
        int currentUserId,
        string currentRole)
    {
        if (targetUserId != currentUserId && currentRole == "Employee")
            throw new AppException("You can only view your own leave balances.", 403);

        var balances = await _repo.GetUserBalancesAsync(targetUserId, year);
        var pendingByType = await _repo.GetPendingDaysByLeaveTypeAsync(targetUserId, year);

        return balances.Select(b => new LeaveBalanceDto
        {
            Id = b.Id,
            UserId = b.UserId,
            LeaveTypeId = b.LeaveTypeId,
            LeaveTypeName = b.LeaveType.Name,
            IsPaid = b.LeaveType.IsPaid,
            Year = b.Year,
            AllocatedDays = b.AllocatedDays,
            UsedDays = b.UsedDays,
            PendingDays = pendingByType.TryGetValue(b.LeaveTypeId, out var pending) ? pending : 0
        }).ToList();
    }

    private async Task<(int CalendarDays, int WeekendDays, List<string> HolidayNames, decimal WorkingDays)>
        CalculateWorkingDaysAsync(DateOnly startDate, DateOnly endDate)
    {
        var holidays = await _repo.GetHolidaysForYearAsync(startDate.Year);

        int calendarDays = 0;
        int weekendDays = 0;
        decimal workingDays = 0;
        var excludedHolidays = new List<string>();

        for (var day = startDate; day <= endDate; day = day.AddDays(1))
        {
            calendarDays++;

            // Friday & Saturday weekend rule
            if (day.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday)
            {
                weekendDays++;
                continue;
            }

            var matchingHoliday = holidays.FirstOrDefault(h =>
                h.Date == day ||
                (h.IsRecurring && h.Date.Month == day.Month && h.Date.Day == day.Day));

            if (matchingHoliday is not null)
            {
                excludedHolidays.Add($"{matchingHoliday.Name} ({day:yyyy-MM-dd})");
                continue;
            }

            workingDays += 1;
        }

        return (calendarDays, weekendDays, excludedHolidays, workingDays);
    }

    private static LeaveRequestDto MapToDto(LeaveRequest lr) => new()
    {
        Id = lr.Id,
        EmployeeId = lr.EmployeeId,
        EmployeeName = lr.Employee.FullName,
        EmployeeEmail = lr.Employee.Email,
        DepartmentName = lr.Employee.Department?.Name,
        LeaveTypeId = lr.LeaveTypeId,
        LeaveTypeName = lr.LeaveType.Name,
        IsPaid = lr.LeaveType.IsPaid,
        StartDate = lr.StartDate,
        EndDate = lr.EndDate,
        TotalDays = lr.TotalDays,
        Reason = lr.Reason,
        Status = lr.Status,
        ApproverId = lr.ApproverId,
        ApproverName = lr.Approver?.FullName,
        DecisionComment = lr.DecisionComment,
        DecidedAt = lr.DecidedAt,
        CreatedAt = lr.CreatedAt
    };
}