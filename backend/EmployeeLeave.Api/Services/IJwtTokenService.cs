using EmployeeLeave.Api.Entities;

namespace EmployeeLeave.Api.Services;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAt) GenerateToken(User user);
}