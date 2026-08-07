using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

public interface IArcaAccessService
{
    Task<List<ArcaAccessListItemDto>> GetByClientAsync(int clientId);
    Task<ArcaAccessFormDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error)> CreateAsync(ArcaAccessFormDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(ArcaAccessFormDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}
