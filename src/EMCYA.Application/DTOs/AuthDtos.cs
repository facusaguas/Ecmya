namespace EMCYA.Application.DTOs;

public record LoginDto(string Email, string Password, bool RememberMe);

public record LoginResultDto(bool Success, string? ErrorMessage, int? UserId, string? UserName, string? Role);
