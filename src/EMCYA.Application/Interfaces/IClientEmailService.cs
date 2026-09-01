using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

public interface IClientEmailService
{
    Task<List<ClientEmailListItemDto>> GetByClientAsync(int clientId);
    Task<ClientEmailFormDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error)> CreateAsync(ClientEmailFormDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(ClientEmailFormDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}
