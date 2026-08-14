using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

public interface IReportService
{
    Task<List<ReportListDto>> GetReportsByClientAsync(int clientId, int? month, int? year, string? reportType);
    Task<ReportDetailDto?> GetReportByIdAsync(int id);
    Task<(bool success, string? error)> CreateAsync(ReportFormDto dto);
    Task<(bool success, string? error)> UpdateAsync(ReportFormDto dto);
    Task<(bool success, string? error)> DeleteAsync(int id);
    Task<List<ReportTypeDto>> GetReportTypesAsync();
}
