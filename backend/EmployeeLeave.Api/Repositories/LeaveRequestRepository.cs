using System.Data;
using EmployeeLeave.Api.Data;
using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EmployeeLeave.Api.Repositories;

public class LeaveRequestRepository : ILeaveRequestRepository
{
    private readonly AppDbContext _db;

    public LeaveRequestRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<(List<LeaveRequest> Items, int TotalCount)> GetPagedAsync(
        LeaveRequestQueryDto query,
        int? employeeIdFilter = null,
        int? managerIdFilter = null,
        int? managerDepartmentId = null)
    {
        var q = _db.LeaveRequests
            .AsNoTracking()
            .Include(lr => lr.Employee)
                .ThenInclude(e => e.Department)
            .Include(lr => lr.LeaveType)
            .Include(lr => lr.Approver)
            .AsQueryable();

        if (employeeIdFilter.HasValue)
        {
            q = q.Where(lr => lr.EmployeeId == employeeIdFilter.Value);
        }
        else if (managerIdFilter.HasValue)
        {
            // Managers see requests from their direct subordinates or unassigned employees in their department
            q = q.Where(lr =>
                lr.EmployeeId != managerIdFilter.Value &&
                (lr.Employee.ManagerId == managerIdFilter.Value ||
                 (lr.Employee.ManagerId == null &&
                  managerDepartmentId.HasValue &&
                  lr.Employee.DepartmentId == managerDepartmentId.Value)));
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            q = q.Where(lr =>
                lr.Reason.ToLower().Contains(term) ||
                lr.Employee.FullName.ToLower().Contains(term) ||
                lr.Employee.Email.ToLower().Contains(term) ||
                lr.LeaveType.Name.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            var status = query.Status.Trim();
            q = q.Where(lr => lr.Status == status);
        }

        if (query.LeaveTypeId.HasValue)
            q = q.Where(lr => lr.LeaveTypeId == query.LeaveTypeId.Value);

        if (query.Year.HasValue)
            q = q.Where(lr => lr.StartDate.Year == query.Year.Value);

        var isDesc = string.Equals(query.SortDir, "desc", StringComparison.OrdinalIgnoreCase);
        q = query.SortBy?.ToLowerInvariant() switch
        {
            "startdate" => isDesc ? q.OrderByDescending(lr => lr.StartDate) : q.OrderBy(lr => lr.StartDate),
            "totaldays" => isDesc ? q.OrderByDescending(lr => lr.TotalDays) : q.OrderBy(lr => lr.TotalDays),
            "status" => isDesc ? q.OrderByDescending(lr => lr.Status) : q.OrderBy(lr => lr.Status),
            _ => isDesc ? q.OrderByDescending(lr => lr.CreatedAt) : q.OrderBy(lr => lr.CreatedAt)
        };

        var totalCount = await q.CountAsync();
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 10 : query.PageSize;

        var items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<LeaveRequest?> GetByIdWithDetailsAsync(int id)
    {
        return await _db.LeaveRequests
            .Include(lr => lr.Employee)
                .ThenInclude(e => e.Department)
            .Include(lr => lr.LeaveType)
            .Include(lr => lr.Approver)
            .FirstOrDefaultAsync(lr => lr.Id == id);
    }

    public async Task<User?> GetUserByIdAsync(int userId)
    {
        return await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
    }

    public async Task<LeaveType?> GetActiveLeaveTypeAsync(int leaveTypeId)
    {
        return await _db.LeaveTypes.AsNoTracking()
            .FirstOrDefaultAsync(lt => lt.Id == leaveTypeId && lt.IsActive);
    }

    public async Task<List<Holiday>> GetHolidaysForYearAsync(int year)
    {
        return await _db.Holidays
            .AsNoTracking()
            .Where(h => h.Date.Year == year || h.IsRecurring)
            .ToListAsync();
    }

    public async Task<bool> HasOverlappingLeaveAsync(int employeeId, DateOnly startDate, DateOnly endDate)
    {
        return await _db.LeaveRequests.AnyAsync(lr =>
            lr.EmployeeId == employeeId &&
            (lr.Status == "Pending" || lr.Status == "Approved") &&
            lr.StartDate <= endDate &&
            lr.EndDate >= startDate);
    }

    public async Task<LeaveBalance?> GetLeaveBalanceAsync(int userId, int leaveTypeId, int year)
    {
        return await _db.LeaveBalances
            .Include(lb => lb.LeaveType)
            .FirstOrDefaultAsync(lb =>
                lb.UserId == userId &&
                lb.LeaveTypeId == leaveTypeId &&
                lb.Year == year);
    }

    public async Task<List<LeaveBalance>> GetUserBalancesAsync(int userId, int year)
    {
        return await _db.LeaveBalances
            .AsNoTracking()
            .Include(lb => lb.LeaveType)
            .Where(lb => lb.UserId == userId && lb.Year == year && lb.LeaveType.IsActive)
            .OrderBy(lb => lb.LeaveType.Name)
            .ToListAsync();
    }

    public async Task<Dictionary<int, decimal>> GetPendingDaysByLeaveTypeAsync(int userId, int year)
    {
        return await _db.LeaveRequests
            .AsNoTracking()
            .Where(lr => lr.EmployeeId == userId && lr.Status == "Pending" && lr.StartDate.Year == year)
            .GroupBy(lr => lr.LeaveTypeId)
            .Select(g => new { LeaveTypeId = g.Key, Total = g.Sum(x => x.TotalDays) })
            .ToDictionaryAsync(x => x.LeaveTypeId, x => x.Total);
    }

    public async Task AddAsync(LeaveRequest request)
    {
        await _db.LeaveRequests.AddAsync(request);
    }

    public async Task AddActivityLogAsync(ActivityLog log)
    {
        await _db.ActivityLogs.AddAsync(log);
    }

    public async Task SaveChangesAsync()
    {
        await _db.SaveChangesAsync();
    }

    public async Task<SpDecisionResultDto> ProcessDecisionViaStoredProcAsync(
        int leaveRequestId,
        int approverId,
        string decision,
        string? comment)
    {
        var leaveRequestIdParam = new SqlParameter("@LeaveRequestId", SqlDbType.Int) { Value = leaveRequestId };
        var approverIdParam = new SqlParameter("@ApproverId", SqlDbType.Int) { Value = approverId };
        var decisionParam = new SqlParameter("@Decision", SqlDbType.NVarChar, 20) { Value = decision };
        var commentParam = new SqlParameter("@Comment", SqlDbType.NVarChar, 500)
        {
            Value = string.IsNullOrWhiteSpace(comment) ? DBNull.Value : comment.Trim()
        };

        var results = await _db.Database
            .SqlQueryRaw<SpDecisionResultDto>(
                "EXEC dbo.sp_ProcessLeaveDecision @LeaveRequestId, @ApproverId, @Decision, @Comment",
                leaveRequestIdParam,
                approverIdParam,
                decisionParam,
                commentParam)
            .ToListAsync();

        return results.FirstOrDefault() ?? new SpDecisionResultDto
        {
            Success = false,
            StatusCode = 500,
            Message = "Stored procedure did not return a result."
        };
    }

    public async Task CancelLeaveWithTransactionAsync(LeaveRequest request, int actorUserId)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var wasApproved = request.Status == "Approved";
            request.Status = "Cancelled";

            if (wasApproved)
            {
                var balance = await _db.LeaveBalances.FirstOrDefaultAsync(lb =>
                    lb.UserId == request.EmployeeId &&
                    lb.LeaveTypeId == request.LeaveTypeId &&
                    lb.Year == request.StartDate.Year);

                if (balance is not null)
                {
                    balance.UsedDays = Math.Max(0, balance.UsedDays - request.TotalDays);
                }
            }

            await _db.ActivityLogs.AddAsync(new ActivityLog
            {
                UserId = actorUserId,
                Action = "LeaveCancelled",
                EntityName = "LeaveRequest",
                EntityId = request.Id,
                Details = wasApproved
                    ? $"Cancelled approved leave request #{request.Id} and refunded {request.TotalDays} day(s)."
                    : $"Cancelled pending leave request #{request.Id}."
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }
}