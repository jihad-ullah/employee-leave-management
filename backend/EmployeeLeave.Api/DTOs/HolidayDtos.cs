using System.ComponentModel.DataAnnotations;

namespace EmployeeLeave.Api.DTOs;

public class HolidayQueryDto
{
    public string? Search { get; set; }
    public int? Year { get; set; }
    public string? SortBy { get; set; } = "date"; // date, name
    public string? SortDir { get; set; } = "asc"; // asc, desc
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class HolidayDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public bool IsRecurring { get; set; }
}

public class CreateHolidayDto
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DateOnly Date { get; set; }

    public bool IsRecurring { get; set; } = false;
}

public class UpdateHolidayDto
{
    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public DateOnly Date { get; set; }

    public bool IsRecurring { get; set; } = false;
}