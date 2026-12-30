namespace EmployeeLeave.Api.Entities;

public class LeaveBalance
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int LeaveTypeId { get; set; }
    public LeaveType LeaveType { get; set; } = null!;

    public int Year { get; set; }
    public decimal AllocatedDays { get; set; }
    public decimal UsedDays { get; set; } = 0;

    // Prevents double-deduction if two requests approve at the same time
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}