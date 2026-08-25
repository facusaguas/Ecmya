using EMCYA.Application.DTOs;
using Microsoft.AspNetCore.Http;

namespace EMCYA.Application.Interfaces;

public interface IReportService
{
    Task<List<ReportListDto>> GetReportsByClientAsync(int clientId, int? month, int? year, string? reportType);
    Task<ReportDetailDto?> GetReportByIdAsync(int id);
    Task<ReportFileDto?> GetReportFileByIdAsync(int fileId);
    Task<bool> CheckDuplicateAsync(int clientId, string reportType, int month, int year, int? excludeReportId = null);
    Task<(bool success, string? error, int? reportId)> CreateAsync(ReportFormDto dto, List<IFormFile>? files = null);
    Task<(bool success, string? error)> UpdateAsync(ReportFormDto dto, List<IFormFile>? files = null);
    Task<(bool success, string? error)> DeleteAsync(int id);
    Task<List<ReportTypeDto>> GetReportTypesAsync();
}
