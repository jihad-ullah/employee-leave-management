using System.Security.Claims;
using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeLeave.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class LeaveTypesController : ControllerBase
{
    private readonly ILeaveTypeService _service;

    public LeaveTypesController(ILeaveTypeService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResultDto<LeaveTypeDto>>> GetAll([FromQuery] LeaveTypeQueryDto query)
    {
        var result = await _service.GetAllAsync(query);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LeaveTypeDto>> GetById(int id)
    {
        var lt = await _service.GetByIdAsync(id);
        return Ok(lt);
    }

    [HttpPost]
    [Authorize(Roles = "HRAdmin")]
    public async Task<ActionResult<LeaveTypeDto>> Create([FromBody] CreateLeaveTypeDto dto)
    {
        var created = await _service.CreateAsync(dto, GetCurrentUserId());
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "HRAdmin")]
    public async Task<ActionResult<LeaveTypeDto>> Update(int id, [FromBody] UpdateLeaveTypeDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto, GetCurrentUserId());
        return Ok(updated);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "HRAdmin")]
    public async Task<IActionResult> Delete(int id)
    {
        await _service.DeleteAsync(id, GetCurrentUserId());
        return Ok(new { message = "Leave type deleted successfully." });
    }

    private int GetCurrentUserId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idValue, out var id)
            ? id
            : throw new UnauthorizedAccessException("Invalid user token.");
    }
}