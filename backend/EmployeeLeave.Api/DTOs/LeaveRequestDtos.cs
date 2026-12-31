using System.ComponentModel.DataAnnotations;

namespace EmployeeLeave.Api.DTOs;

public class LeaveRequestQueryDto
{
    public string? Search { get; set; }
    public string? Status { get; set; } // Pending, Approved, Rejected, Cancelled
    public int? LeaveTypeId { get; set; }
    public int? Year { get; set; }
    public string? SortBy { get; set; } = "createdAt"; // createdAt, startDate, totalDays, status
    public string? SortDir { get; set; } = "desc"; // asc, desc
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class LeaveRequestDto
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeEmail { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public int LeaveTypeId { get; set; }
    public string LeaveTypeName { get; set; } = string.Empty;
    public bool IsPaid { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal TotalDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int? ApproverId { get; set; }
    public string? ApproverName { get; set; }
    public string? DecisionComment { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateLeaveRequestDto
{
    [Required]
    public int LeaveTypeId { get; set; }

    [Required]
    public DateOnly StartDate { get; set; }

    [Required]
    public DateOnly EndDate { get; set; }

    [Required, MinLength(5), MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public class LeaveDecisionDto
{
    [Required]
    public string Decision { get; set; } = string.Empty; // "Approved" or "Rejected"

    [MaxLength(500)]
    public string? Comment { get; set; }
}

public class LeavePreviewDto
{
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int CalendarDays { get; set; }
    public int WeekendDaysExcluded { get; set; }
    public int HolidayDaysExcluded { get; set; }
    public List<string> ExcludedHolidayNames { get; set; } = new();
    public decimal WorkingDays { get; set; }
    public decimal? RemainingBalance { get; set; }
    public bool HasOverlap { get; set; }
    public bool HasSufficientBalance { get; set; }
    public bool CanSubmit { get; set; }
    public string? WarningMessage { get; set; }
}

public class LeaveBalanceDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int LeaveTypeId { get; set; }
    public string LeaveTypeName { get; set; } = string.Empty;
    public bool IsPaid { get; set; }
    public int Year { get; set; }
    public decimal AllocatedDays { get; set; }
    public decimal UsedDays { get; set; }
    public decimal PendingDays { get; set; }
    public decimal RemainingDays => AllocatedDays - UsedDays;
}

public class SpDecisionResultDto
{
    public bool Success { get; set; }
    public int StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
}