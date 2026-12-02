using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EMCYA.Application.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;
    private readonly IReportFileService _fileService;
    private readonly IExcelProcessingService _excelService;
    private readonly ILogger<ReportService> _logger;

    public ReportService(
        AppDbContext db, 
        IReportFileService fileService,
        IExcelProcessingService excelService,
        ILogger<ReportService> logger)
    {
        _db = db;
        _fileService = fileService;
        _excelService = excelService;
        _logger = logger;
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
            F931Value = report.F931Value,
            SPValue = report.SPValue,
            SOIPAValue = report.SOIPAValue,
            UTHGRAValue = report.UTHGRAValue,
            AutonomosValue = report.AutonomosValue,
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
                    dto.ReportType,
                    files
                );

                if (!fileSuccess)
                {
                    // Rollback: delete the report if file upload failed
                    _db.Set<Report>().Remove(report);
                    await _db.SaveChangesAsync();
                    return (false, $"Reporte creado pero ocurrió un error al subir los archivos: {fileError}", null);
                }

                // Process Excel if this is a MONTHLY report
                if (dto.ReportType.Equals("MONTHLY", StringComparison.OrdinalIgnoreCase))
                {
                    await ProcessMonthlyReportExcelAsync(report);
                }
                // Process Excel if this is a TAX report (Reporte Impuestos Mensual)
                else if (dto.ReportType.Equals("Reporte Impuestos Mensual", StringComparison.OrdinalIgnoreCase))
                {
                    await ProcessTaxReportExcelAsync(report);
                }
            }

            return (true, null, report.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating report");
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
                    report.ReportType,
                    files
                );

                if (!fileSuccess)
                    return (false, $"Reporte actualizado pero ocurrió un error al subir los archivos: {fileError}");

                // Process Excel if this is a MONTHLY report and new files were added
                if (dto.ReportType.Equals("MONTHLY", StringComparison.OrdinalIgnoreCase))
                {
                    await ProcessMonthlyReportExcelAsync(report);
                }
                // Process Excel if this is a TAX report and new files were added
                else if (dto.ReportType.Equals("Reporte Impuestos Mensual", StringComparison.OrdinalIgnoreCase))
                {
                    await ProcessTaxReportExcelAsync(report);
                }
            }

            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating report");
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

    /// <summary>
    /// Processes the "Proyeccion" Excel file for a monthly report and extracts data
    /// </summary>
    private async Task ProcessMonthlyReportExcelAsync(Report report)
    {
        try
        {
            _logger.LogInformation("Processing monthly report Excel for report ID {ReportId}", report.Id);

            // Reload report with files
            var reportWithFiles = await _db.Set<Report>()
                .Include(r => r.Files)
                .FirstOrDefaultAsync(r => r.Id == report.Id);

            if (reportWithFiles == null) return;

            // Find the "Proyeccion" Excel file
            var proyeccionFile = reportWithFiles.Files.FirstOrDefault(f =>
                f.FileName.StartsWith("Proyeccion", StringComparison.OrdinalIgnoreCase) &&
                (f.Extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
                 f.Extension.Equals(".xls", StringComparison.OrdinalIgnoreCase)));

            if (proyeccionFile == null)
            {
                _logger.LogWarning("No 'Proyeccion' Excel file found for report ID {ReportId}", report.Id);
                return;
            }

            _logger.LogInformation("Found Proyeccion file: {FileName}", proyeccionFile.FileName);

            // Get physical path
            var physicalPath = await _fileService.GetFilePhysicalPathAsync(proyeccionFile.Id);
            if (string.IsNullOrEmpty(physicalPath) || !File.Exists(physicalPath))
            {
                _logger.LogWarning("Physical file not found for Proyeccion file: {Path}", physicalPath);
                return;
            }

            // Extract data from Excel
            var extractedData = await _excelService.ExtractMonthlyReportDataAsync(
                physicalPath,
                reportWithFiles.Month,
                reportWithFiles.Year);

            if (extractedData == null || !extractedData.HasData)
            {
                _logger.LogWarning("No data extracted from Excel for report ID {ReportId}", report.Id);
                return;
            }

            // Update report with extracted values
            reportWithFiles.F931Value = extractedData.F931Value;
            reportWithFiles.SPValue = extractedData.SPValue;
            reportWithFiles.SOIPAValue = extractedData.SOIPAValue;
            reportWithFiles.UTHGRAValue = extractedData.UTHGRAValue;
            reportWithFiles.AutonomosValue = extractedData.AutonomosValue;
            reportWithFiles.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            _logger.LogInformation(
                "Successfully updated report {ReportId} with Excel data - F931: {F931}, SP: {SP}, SOIPA: {SOIPA}, UTHGRA: {UTHGRA}, Autonomos: {Autonomos}",
                report.Id, extractedData.F931Value, extractedData.SPValue, extractedData.SOIPAValue,
                extractedData.UTHGRAValue, extractedData.AutonomosValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing monthly report Excel for report ID {ReportId}", report.Id);
            // Don't throw - we don't want Excel processing errors to fail the entire report creation
        }
    }

    /// <summary>
    /// Processes the "Proyeccion" Excel file for a tax report and extracts data
    /// </summary>
    private async Task ProcessTaxReportExcelAsync(Report report)
    {
        try
        {
            _logger.LogInformation("Processing tax report Excel for report ID {ReportId}", report.Id);

            // Reload report with files
            var reportWithFiles = await _db.Set<Report>()
                .Include(r => r.Files)
                .FirstOrDefaultAsync(r => r.Id == report.Id);

            if (reportWithFiles == null)
            {
                _logger.LogWarning("Report {ReportId} not found when reloading", report.Id);
                return;
            }

            _logger.LogInformation("Report has {FileCount} files attached", reportWithFiles.Files.Count);

            // Find the "Proyeccion" Excel file
            var proyeccionFile = reportWithFiles.Files.FirstOrDefault(f =>
                f.FileName.StartsWith("Proyeccion", StringComparison.OrdinalIgnoreCase) &&
                (f.Extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
                 f.Extension.Equals(".xls", StringComparison.OrdinalIgnoreCase)));

            if (proyeccionFile == null)
            {
                _logger.LogWarning("No 'Proyeccion' Excel file found for tax report ID {ReportId}", report.Id);
                _logger.LogInformation("Available files: {FileNames}", 
                    string.Join(", ", reportWithFiles.Files.Select(f => f.FileName)));
                return;
            }

            _logger.LogInformation("Found Proyeccion file for tax report: {FileName}", proyeccionFile.FileName);

            // Get physical path
            var physicalPath = await _fileService.GetFilePhysicalPathAsync(proyeccionFile.Id);
            if (string.IsNullOrEmpty(physicalPath) || !File.Exists(physicalPath))
            {
                _logger.LogWarning("Physical file not found for Proyeccion file: {Path}", physicalPath);
                return;
            }

            _logger.LogInformation("Processing Excel file at: {Path}", physicalPath);

            // Extract tax data from Excel
            var extractedData = await _excelService.ExtractTaxReportDataAsync(
                physicalPath,
                reportWithFiles.Month,
                reportWithFiles.Year);

            if (extractedData == null || !extractedData.HasData)
            {
                _logger.LogWarning("No tax data extracted from Excel for report ID {ReportId}", report.Id);
                return;
            }

            _logger.LogInformation(
                "Extracted data from Excel - IVA: {Iva}, IIBB: {Iibb}, TEM: {Tem}",
                extractedData.IvaValue, extractedData.IibbValue, extractedData.TemValue);

            // Update report with extracted tax values
            reportWithFiles.IvaValue = extractedData.IvaValue;
            reportWithFiles.IibbValue = extractedData.IibbValue;
            reportWithFiles.TemValue = extractedData.TemValue;
            reportWithFiles.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            _logger.LogInformation(
                "Successfully updated report {ReportId} with tax Excel data - IVA: {Iva}, IIBB: {Iibb}, TEM: {Tem}",
                report.Id, extractedData.IvaValue, extractedData.IibbValue, extractedData.TemValue);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing tax report Excel for report ID {ReportId}", report.Id);
            // Don't throw - we don't want Excel processing errors to fail the entire report creation
        }
    }
}
