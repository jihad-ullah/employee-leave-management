using System.Security.Claims;
using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeLeave.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeaveRequestsController : ControllerBase
{
    private readonly ILeaveRequestService _service;

    public LeaveRequestsController(ILeaveRequestService service)
    {
        _service = service;
    }

    [HttpGet("preview")]
    public async Task<ActionResult<LeavePreviewDto>> Preview(
        [FromQuery] int leaveTypeId,
        [FromQuery] DateOnly startDate,
        [FromQuery] DateOnly endDate)
    {
        var result = await _service.PreviewAsync(GetCurrentUserId(), leaveTypeId, startDate, endDate);
        return Ok(result);
    }

    [HttpGet("my-balances")]
    public async Task<ActionResult<List<LeaveBalanceDto>>> GetMyBalances([FromQuery] int? year)
    {
        var targetYear = year ?? DateTime.UtcNow.Year;
        var userId = GetCurrentUserId();
        var balances = await _service.GetBalancesAsync(userId, targetYear, userId, GetCurrentUserRole());
        return Ok(balances);
    }

    [HttpGet("balances/{userId:int}")]
    [Authorize(Roles = "HRAdmin,Manager")]
    public async Task<ActionResult<List<LeaveBalanceDto>>> GetEmployeeBalances(int userId, [FromQuery] int? year)
    {
        var targetYear = year ?? DateTime.UtcNow.Year;
        var balances = await _service.GetBalancesAsync(userId, targetYear, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(balances);
    }

    [HttpGet("my")]
    public async Task<ActionResult<PagedResultDto<LeaveRequestDto>>> GetMyRequests([FromQuery] LeaveRequestQueryDto query)
    {
        var result = await _service.GetMyRequestsAsync(GetCurrentUserId(), query);
        return Ok(result);
    }

    [HttpGet]
    [Authorize(Roles = "HRAdmin,Manager")]
    public async Task<ActionResult<PagedResultDto<LeaveRequestDto>>> GetTeamOrAll([FromQuery] LeaveRequestQueryDto query)
    {
        var result = await _service.GetTeamOrAllRequestsAsync(GetCurrentUserId(), GetCurrentUserRole(), query);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LeaveRequestDto>> GetById(int id)
    {
        var result = await _service.GetByIdAsync(id, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<LeaveRequestDto>> Create([FromBody] CreateLeaveRequestDto dto)
    {
        var created = await _service.CreateAsync(GetCurrentUserId(), dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPatch("{id:int}/decision")]
    [Authorize(Roles = "Manager,HRAdmin")]
    public async Task<ActionResult<LeaveRequestDto>> ProcessDecision(int id, [FromBody] LeaveDecisionDto dto)
    {
        var updated = await _service.ProcessDecisionAsync(id, GetCurrentUserId(), GetCurrentUserRole(), dto);
        return Ok(updated);
    }

    [HttpPatch("{id:int}/cancel")]
    public async Task<ActionResult<LeaveRequestDto>> Cancel(int id)
    {
        var updated = await _service.CancelAsync(id, GetCurrentUserId(), GetCurrentUserRole());
        return Ok(updated);
    }

    private int GetCurrentUserId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idValue, out var id)
            ? id
            : throw new UnauthorizedAccessException("Invalid user token.");
    }

    private string GetCurrentUserRole()
    {
        return User.FindFirstValue(ClaimTypes.Role) ?? "Employee";
    }
}