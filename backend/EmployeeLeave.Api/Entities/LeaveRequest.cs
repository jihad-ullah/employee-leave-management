namespace EmployeeLeave.Api.Entities;

public class LeaveRequest
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public User Employee { get; set; } = null!;

    public int LeaveTypeId { get; set; }
    public LeaveType LeaveType { get; set; } = null!;

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal TotalDays { get; set; }
    public string Reason { get; set; } = string.Empty;

    // Allowed values: "Pending", "Approved", "Rejected", "Cancelled"
    public string Status { get; set; } = "Pending";

    public int? ApproverId { get; set; }
    public User? Approver { get; set; }
    public string? DecisionComment { get; set; }
    public DateTime? DecidedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}