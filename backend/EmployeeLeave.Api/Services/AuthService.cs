using EmployeeLeave.Api.DTOs;
using EmployeeLeave.Api.Entities;
using EmployeeLeave.Api.Middleware;
using EmployeeLeave.Api.Repositories;

namespace EmployeeLeave.Api.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IJwtTokenService _jwtService;

    public AuthService(IUserRepository userRepo, IJwtTokenService jwtService)
    {
        _userRepo = userRepo;
        _jwtService = jwtService;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _userRepo.EmailExistsAsync(email))
            throw new AppException("An account with this email already exists.", 409);

        int? departmentId = dto.DepartmentId is > 0 ? dto.DepartmentId : null;
        if (departmentId.HasValue && !await _userRepo.DepartmentExistsAsync(departmentId.Value))
            throw new AppException("Selected department does not exist.", 400);

        var user = new User
        {
            FullName = dto.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Role = "Employee", // Always default to Employee for public registration
            Phone = dto.Phone?.Trim(),
            JobTitle = dto.JobTitle?.Trim(),
            DepartmentId = departmentId,
            IsActive = true
        };

        await _userRepo.AddAsync(user);
        await _userRepo.SaveChangesAsync();

        // Automatically allocate leave balances for current and next year
        var leaveTypes = await _userRepo.GetActiveLeaveTypesAsync();
        var currentYear = DateTime.UtcNow.Year;
        var balances = new List<LeaveBalance>();

        foreach (var year in new[] { currentYear, currentYear + 1 })
        {
            foreach (var lt in leaveTypes)
            {
                balances.Add(new LeaveBalance
                {
                    UserId = user.Id,
                    LeaveTypeId = lt.Id,
                    Year = year,
                    AllocatedDays = lt.DefaultDaysPerYear,
                    UsedDays = 0
                });
            }
        }

        await _userRepo.AddLeaveBalancesAsync(balances);
        await _userRepo.AddActivityLogAsync(new ActivityLog
        {
            UserId = user.Id,
            Action = "UserRegistered",
            EntityName = "User",
            EntityId = user.Id,
            Details = $"New employee registered: {user.Email}"
        });
        await _userRepo.SaveChangesAsync();

        var createdUser = await _userRepo.GetByIdWithDetailsAsync(user.Id) ?? user;
        var (token, expiresAt) = _jwtService.GenerateToken(createdUser);

        return new AuthResponseDto
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = MapProfile(createdUser)
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await _userRepo.GetByEmailAsync(email);

        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new AppException("Invalid email or password.", 401);

        if (!user.IsActive)
            throw new AppException("Your account is deactivated. Please contact HR.", 403);

        await _userRepo.AddActivityLogAsync(new ActivityLog
        {
            UserId = user.Id,
            Action = "UserLoggedIn",
            EntityName = "User",
            EntityId = user.Id,
            Details = $"User logged in: {user.Email}"
        });
        await _userRepo.SaveChangesAsync();

        var (token, expiresAt) = _jwtService.GenerateToken(user);

        return new AuthResponseDto
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = MapProfile(user)
        };
    }

    public async Task<UserProfileDto> GetProfileAsync(int userId)
    {
        var user = await _userRepo.GetByIdWithDetailsAsync(userId)
            ?? throw new AppException("User not found.", 404);

        return MapProfile(user);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(int userId, UpdateProfileDto dto)
    {
        var user = await _userRepo.GetByIdWithDetailsAsync(userId)
            ?? throw new AppException("User not found.", 404);

        user.FullName = dto.FullName.Trim();
        user.Phone = dto.Phone?.Trim();
        user.JobTitle = dto.JobTitle?.Trim();

        await _userRepo.AddActivityLogAsync(new ActivityLog
        {
            UserId = user.Id,
            Action = "ProfileUpdated",
            EntityName = "User",
            EntityId = user.Id,
            Details = $"Profile updated by {user.Email}"
        });
        await _userRepo.SaveChangesAsync();

        return MapProfile(user);
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordDto dto)
    {
        var user = await _userRepo.GetByIdWithDetailsAsync(userId)
            ?? throw new AppException("User not found.", 404);

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            throw new AppException("Current password is incorrect.", 400);

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);

        await _userRepo.AddActivityLogAsync(new ActivityLog
        {
            UserId = user.Id,
            Action = "PasswordChanged",
            EntityName = "User",
            EntityId = user.Id,
            Details = $"Password changed by {user.Email}"
        });
        await _userRepo.SaveChangesAsync();
    }

    private static UserProfileDto MapProfile(User user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        Role = user.Role,
        Phone = user.Phone,
        JobTitle = user.JobTitle,
        IsActive = user.IsActive,
        DepartmentId = user.DepartmentId,
        DepartmentName = user.Department?.Name,
        ManagerId = user.ManagerId,
        ManagerName = user.Manager?.FullName
    };
}