using System.ComponentModel.DataAnnotations;

namespace EmployeeLeave.Api.DTOs;

public class LeaveTypeQueryDto
{
    public string? Search { get; set; }
    public bool? IsPaid { get; set; }
    public bool? IsActive { get; set; }
    public string? SortBy { get; set; } = "name"; // name, defaultDays, isPaid
    public string? SortDir { get; set; } = "asc"; // asc, desc
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public class LeaveTypeDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DefaultDaysPerYear { get; set; }
    public bool IsPaid { get; set; }
    public bool IsActive { get; set; }
}

public class CreateLeaveTypeDto
{
    [Required, MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    [Range(0, 365)]
    public int DefaultDaysPerYear { get; set; }

    public bool IsPaid { get; set; } = true;
}

public class UpdateLeaveTypeDto
{
    [Required, MaxLength(80)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Description { get; set; }

    [Range(0, 365)]
    public int DefaultDaysPerYear { get; set; }

    public bool IsPaid { get; set; } = true;
    public bool IsActive { get; set; } = true;
}