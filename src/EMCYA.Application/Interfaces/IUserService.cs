using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

public interface IUserService
{
    Task<List<UserListItemDto>> GetAllAsync();
    Task<UserFormDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error)> CreateAsync(UserFormDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(UserFormDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
    Task<List<RoleOptionDto>> GetRolesAsync();
}
