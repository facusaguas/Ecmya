using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Application.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;
    private readonly IReportFileService _fileService;

    public ReportService(AppDbContext db, IReportFileService fileService)
    {
        _db = db;
        _fileService = fileService;
    }

    public async Task<List<ReportListDto>> GetReportsByClientAsync(int clientId, int? month, int? year, string? reportType)
    {
        var query = _db.Set<Report>()
            .Include(r => r.Client)
            .Where(r => r.ClientId == clientId);

        if (month.HasValue)
            query = query.Where(r => r.Month == month.Value);

        if (year.HasValue)
            query = query.Where(r => r.Year == year.Value);

        if (!string.IsNullOrEmpty(reportType))
            query = query.Where(r => r.ReportType == reportType);

        var reports = await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReportListDto
            {
                Id = r.Id,
                ClientId = r.ClientId,
                ClientName = r.Client.Company ?? $"{r.Client.FirstName} {r.Client.LastName}",
                ReportType = r.ReportType,
                Month = r.Month,
                Year = r.Year,
                CreatedAt = r.CreatedAt,
                Status = r.Status,
                Files = r.Files.Select(f => new ReportFileDto
                {
                    Id = f.Id,
                    ReportId = f.ReportId,
                    FileName = f.FileName,
                    Extension = f.Extension,
                    FilePath = f.FilePath,
                    UploadedAt = f.UploadedAt
                }).ToList()
            })
            .ToListAsync();

        return reports;
    }

    public async Task<ReportDetailDto?> GetReportByIdAsync(int id)
    {
        var report = await _db.Set<Report>()
            .Include(r => r.Client)
            .Include(r => r.Files)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (report is null) return null;

        return new ReportDetailDto
        {
            Id = report.Id,
            ClientId = report.ClientId,
            ClientName = report.Client.Company ?? $"{report.Client.FirstName} {report.Client.LastName}",
            ReportType = report.ReportType,
            Month = report.Month,
            Year = report.Year,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt,
            Status = report.Status,
            CreatedBy = report.CreatedBy,
            Files = report.Files.Select(f => new ReportFileDto
            {
                Id = f.Id,
                ReportId = f.ReportId,
                FileName = f.FileName,
                Extension = f.Extension,
                FilePath = f.FilePath,
                UploadedAt = f.UploadedAt
            }).ToList()
        };
    }

    public async Task<ReportFileDto?> GetReportFileByIdAsync(int fileId)
    {
        var file = await _db.Set<ReportFile>().FindAsync(fileId);
        if (file == null) return null;

        return new ReportFileDto
        {
            Id = file.Id,
            ReportId = file.ReportId,
            FileName = file.FileName,
            Extension = file.Extension,
            FilePath = file.FilePath,
            UploadedAt = file.UploadedAt
        };
    }

    public async Task<bool> CheckDuplicateAsync(int clientId, string reportType, int month, int year, int? excludeReportId = null)
    {
        var query = _db.Set<Report>()
            .Where(r => r.ClientId == clientId 
                     && r.ReportType == reportType 
                     && r.Month == month 
                     && r.Year == year);

        // Excluir el reporte actual si estamos actualizando
        if (excludeReportId.HasValue)
            query = query.Where(r => r.Id != excludeReportId.Value);

        return await query.AnyAsync();
    }

    public async Task<(bool success, string? error, int? reportId)> CreateAsync(ReportFormDto dto, List<IFormFile>? files = null)
    {
        try
        {
            // Validar que no exista un reporte duplicado
            var isDuplicate = await CheckDuplicateAsync(dto.ClientId, dto.ReportType, dto.Month, dto.Year);
            if (isDuplicate)
            {
                // Obtener el nombre del cliente para el mensaje
                var client = await _db.Set<Client>().FindAsync(dto.ClientId);
                var clientName = client?.Company ?? $"{client?.FirstName} {client?.LastName}";
                var monthName = GetMonthName(dto.Month);
                
                return (false, $"Ya existe un reporte de tipo '{dto.ReportType}' para el cliente '{clientName}' del mes {monthName} {dto.Year}", null);
            }

            var report = new Report
            {
                ClientId = dto.ClientId,
                ReportType = dto.ReportType,
                Month = dto.Month,
                Year = dto.Year,
                CreatedAt = DateTime.UtcNow,
                Status = dto.Status,
                CreatedBy = "Admin" // TODO: Get from current user
            };

            _db.Set<Report>().Add(report);
            await _db.SaveChangesAsync();

            // Process files if provided
            if (files != null && files.Count > 0)
            {
                var (fileSuccess, fileError) = await _fileService.SaveFilesAsync(
                    report.Id, 
                    dto.ClientId, 
                    dto.Year, 
                    dto.Month,
                    dto.ReportType,  // ← Agregado
                    files
                );

                if (!fileSuccess)
                {
                    // Rollback: delete the report if file upload failed
                    _db.Set<Report>().Remove(report);
                    await _db.SaveChangesAsync();
                    return (false, $"Reporte creado pero ocurrió un error al subir los archivos: {fileError}", null);
                }
            }

            return (true, null, report.Id);
        }
        catch (Exception ex)
        {
            return (false, $"Error al crear el reporte: {ex.Message}", null);
        }
    }

    public async Task<(bool success, string? error)> UpdateAsync(ReportFormDto dto, List<IFormFile>? files = null)
    {
        try
        {
            var report = await _db.Set<Report>().FindAsync(dto.Id);
            if (report is null)
                return (false, "El reporte no fue encontrado en el sistema");

            // Validar que no exista un reporte duplicado (excluyendo el actual)
            var isDuplicate = await CheckDuplicateAsync(dto.ClientId, dto.ReportType, dto.Month, dto.Year, dto.Id);
            if (isDuplicate)
            {
                var client = await _db.Set<Client>().FindAsync(dto.ClientId);
                var clientName = client?.Company ?? $"{client?.FirstName} {client?.LastName}";
                var monthName = GetMonthName(dto.Month);
                
                return (false, $"Ya existe un reporte de tipo '{dto.ReportType}' para el cliente '{clientName}' del mes {monthName} {dto.Year}");
            }

            report.ReportType = dto.ReportType;
            report.Month = dto.Month;
            report.Year = dto.Year;
            report.Status = dto.Status;
            report.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // Process new files if provided
            if (files != null && files.Count > 0)
            {
                var (fileSuccess, fileError) = await _fileService.SaveFilesAsync(
                    report.Id, 
                    report.ClientId, 
                    report.Year, 
                    report.Month,
                    report.ReportType,  // ← Agregado
                    files
                );

                if (!fileSuccess)
                    return (false, $"Reporte actualizado pero ocurrió un error al subir los archivos: {fileError}");
            }

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Error al actualizar el reporte: {ex.Message}");
        }
    }

    public async Task<(bool success, string? error)> DeleteAsync(int id)
    {
        try
        {
            var report = await _db.Set<Report>()
                .Include(r => r.Files)
                .FirstOrDefaultAsync(r => r.Id == id);
            
            if (report is null)
                return (false, "El reporte no fue encontrado en el sistema");

            // Delete physical files first
            if (report.Files.Any())
            {
                await _fileService.DeleteFilesByReportIdAsync(id);
            }

            // Delete report (CASCADE will delete ReportFile records)
            _db.Set<Report>().Remove(report);
            await _db.SaveChangesAsync();

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Error al eliminar el reporte: {ex.Message}");
        }
    }

    public async Task<List<ReportTypeDto>> GetReportTypesAsync()
    {
        // For now return a static list
        // TODO: Move to database if dynamic configuration is required
        return await Task.FromResult(new List<ReportTypeDto>
        {
            new() { Code = "MONTHLY", Name = "Reporte Mensual" },
            new() { Code = "OTHER", Name = "Otros" }
        });
    }

    private static string GetMonthName(int month)
    {
        return month switch
        {
            1 => "Enero",
            2 => "Febrero",
            3 => "Marzo",
            4 => "Abril",
            5 => "Mayo",
            6 => "Junio",
            7 => "Julio",
            8 => "Agosto",
            9 => "Septiembre",
            10 => "Octubre",
            11 => "Noviembre",
            12 => "Diciembre",
            _ => month.ToString()
        };
    }
}
