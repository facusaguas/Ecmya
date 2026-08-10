using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

public interface IClientService
{
    Task<List<ClientListItemDto>> GetAllAsync(ClientFilterDto? filter = null);
    Task<ClientFormDto?> GetByIdAsync(int id);
    Task<(bool Success, string? Error)> CreateAsync(ClientFormDto dto);
    Task<(bool Success, string? Error)> UpdateAsync(ClientFormDto dto);
    Task<(bool Success, string? Error)> DeleteAsync(int id);
    Task<List<ProvinceOptionDto>> GetProvincesAsync();
    Task<List<CityOptionDto>> GetCitiesByProvinceAsync(int provinceId);
}
