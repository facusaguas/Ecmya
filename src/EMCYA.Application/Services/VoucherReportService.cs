using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EMCYA.Application.Services;

public class VoucherReportService : IVoucherReportService
{
    private readonly AppDbContext _db;
    private readonly IVoucherImageService _imageService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<VoucherReportService> _logger;
    private readonly string _webRootPath;
    private readonly bool _useDockerVolume;

    public VoucherReportService(
        AppDbContext db,
        IVoucherImageService imageService,
        IConfiguration configuration,
        string webRootPath,
        ILogger<VoucherReportService> logger)
    {
        _db = db;
        _imageService = imageService;
        _configuration = configuration;
        _webRootPath = webRootPath;
        _logger = logger;
        _useDockerVolume = configuration.GetValue<bool>("FileUpload:UseDockerVolume", false);
    }

    public async Task<List<VoucherReportListDto>> GetReportsByClientAsync(
        int clientId,
        int? month,
        int? year,
        string? status)
    {
        var query = _db.Set<VoucherReport>()
            .Include(vr => vr.Client)
            .Where(vr => vr.ClientId == clientId);

        if (month.HasValue)
            query = query.Where(vr => vr.Month == month.Value);

        if (year.HasValue)
            query = query.Where(vr => vr.Year == year.Value);

        if (!string.IsNullOrEmpty(status))
            query = query.Where(vr => vr.Status == status);

        var reports = await query
            .OrderByDescending(vr => vr.CreatedAt)
            .Select(vr => new VoucherReportListDto
            {
                Id = vr.Id,
                ClientId = vr.ClientId,
                ClientName = vr.Client.Company ?? $"{vr.Client.FirstName} {vr.Client.LastName}",
                Month = vr.Month,
                Year = vr.Year,
                CreatedAt = vr.CreatedAt,
                Status = vr.Status,
                TotalImagesUploaded = vr.TotalImagesUploaded,
                TotalImagesProcessed = vr.TotalImagesProcessed,
                TotalAmount = vr.TotalAmount
            })
            .ToListAsync();

        return reports;
    }

    public async Task<VoucherReportDetailDto?> GetReportByIdAsync(int id)
    {
        var report = await _db.Set<VoucherReport>()
            .Include(vr => vr.Client)
            .Include(vr => vr.Images)
            .FirstOrDefaultAsync(vr => vr.Id == id);

        if (report is null) return null;

        return new VoucherReportDetailDto
        {
            Id = report.Id,
            ClientId = report.ClientId,
            ClientName = report.Client.Company ?? $"{report.Client.FirstName} {report.Client.LastName}",
            Month = report.Month,
            Year = report.Year,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt,
            Status = report.Status,
            CreatedBy = report.CreatedBy,
            TotalImagesUploaded = report.TotalImagesUploaded,
            TotalImagesProcessed = report.TotalImagesProcessed,
            ProcessingStartedAt = report.ProcessingStartedAt,
            ProcessingCompletedAt = report.ProcessingCompletedAt,
            ExcelFilePath = report.ExcelFilePath,
            TotalAmount = report.TotalAmount,
            Images = report.Images.Select(vi => new VoucherImageDto
            {
                Id = vi.Id,
                VoucherReportId = vi.VoucherReportId,
                FileName = vi.FileName,
                Extension = vi.Extension,
                FilePath = vi.FilePath,
                UploadedAt = vi.UploadedAt,
                IsFromPdf = vi.IsFromPdf,
                SourcePdfFileName = vi.SourcePdfFileName,
                PdfPageNumber = vi.PdfPageNumber,
                AiExtractedTotal = vi.AiExtractedTotal,
                AiConfidence = vi.AiConfidence,
                AiExtractedDate = vi.AiExtractedDate,
                AiExtractedVendor = vi.AiExtractedVendor,
                AiProcessingError = vi.AiProcessingError,
                ProcessData = vi.ProcessData
            }).ToList()
        };
    }

    public async Task<VoucherImageDto?> GetImageByIdAsync(int imageId)
    {
        var image = await _db.Set<VoucherImage>().FindAsync(imageId);
        if (image == null) return null;

        return new VoucherImageDto
        {
            Id = image.Id,
            VoucherReportId = image.VoucherReportId,
            FileName = image.FileName,
            Extension = image.Extension,
            FilePath = image.FilePath,
            UploadedAt = image.UploadedAt,
            AiExtractedTotal = image.AiExtractedTotal,
            AiConfidence = image.AiConfidence,
            AiExtractedDate = image.AiExtractedDate,
            AiExtractedVendor = image.AiExtractedVendor,
            AiProcessingError = image.AiProcessingError
        };
    }

    public async Task<bool> CheckDuplicateAsync(
        int clientId,
        int month,
        int year,
        int? excludeReportId = null)
    {
        var query = _db.Set<VoucherReport>()
            .Where(vr => vr.ClientId == clientId
                      && vr.Month == month
                      && vr.Year == year);

        if (excludeReportId.HasValue)
            query = query.Where(vr => vr.Id != excludeReportId.Value);

        return await query.AnyAsync();
    }

    public async Task<(bool success, string? error, int? reportId)> CreateAsync(
        VoucherReportFormDto dto,
        List<IFormFile>? files = null)
    {
        try
        {
            // Validar que no exista un reporte duplicado
            var isDuplicate = await CheckDuplicateAsync(dto.ClientId, dto.Month, dto.Year);
            if (isDuplicate)
            {
                var client = await _db.Set<Client>().FindAsync(dto.ClientId);
                var clientName = client?.Company ?? $"{client?.FirstName} {client?.LastName}";
                var monthName = GetMonthName(dto.Month);

                return (false, $"Ya existe un reporte de comprobantes para '{clientName}' del mes {monthName} {dto.Year}", null);
            }

            // Validar que haya imágenes
            if (files == null || files.Count == 0)
            {
                return (false, "Debe subir al menos una imagen de comprobante", null);
            }

            var report = new VoucherReport
            {
                ClientId = dto.ClientId,
                Month = dto.Month,
                Year = dto.Year,
                CreatedAt = DateTime.UtcNow,
                Status = "Nuevo",
                TotalImagesUploaded = 0, // Se actualizará después de guardar las imágenes
                CreatedBy = "Admin" // TODO: Get from current user
            };

            _db.Set<VoucherReport>().Add(report);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Created voucher report {ReportId} for client {ClientId}", 
                report.Id, dto.ClientId);

            // Guardar imágenes (incluye extracción de PDFs)
            var (imageSuccess, imageError) = await _imageService.SaveImagesAsync(
                report.Id,
                dto.ClientId,
                dto.Year,
                dto.Month,
                files
            );

            if (!imageSuccess)
            {
                // Rollback: eliminar el reporte si falla subir imágenes
                _db.Set<VoucherReport>().Remove(report);
                await _db.SaveChangesAsync();
                return (false, $"Error al subir las imágenes: {imageError}", null);
            }

            // Actualizar contador con el número REAL de imágenes guardadas
            // (incluye imágenes extraídas de PDFs)
            var totalImages = await _db.Set<VoucherImage>()
                .Where(vi => vi.VoucherReportId == report.Id)
                .CountAsync();
            
            report.TotalImagesUploaded = totalImages;
            await _db.SaveChangesAsync();

            _logger.LogInformation(
                "Report {ReportId} created with {TotalImages} images ({FileCount} files uploaded)",
                report.Id, totalImages, files.Count);

            return (true, null, report.Id);
        }
        catch (Exception ex)
        {
            var innerMessage = ex.InnerException?.Message ?? "No inner exception";
            var innerStack = ex.InnerException?.StackTrace ?? "No stack trace";
            _logger.LogError(ex, "Error creating voucher report. Inner: {Inner}. Stack: {Stack}", 
                innerMessage, innerStack);
            return (false, $"Error al crear el reporte: {ex.Message}. Inner: {innerMessage}", null);
        }
    }

    public async Task<(bool success, string? error)> UpdateAsync(
        VoucherReportFormDto dto,
        List<IFormFile>? files = null)
    {
        try
        {
            var report = await _db.Set<VoucherReport>().FindAsync(dto.Id);
            if (report is null)
                return (false, "Reporte no encontrado");

            // Validar duplicados (excluyendo el actual)
            var isDuplicate = await CheckDuplicateAsync(dto.ClientId, dto.Month, dto.Year, dto.Id);
            if (isDuplicate)
            {
                var client = await _db.Set<Client>().FindAsync(dto.ClientId);
                var clientName = client?.Company ?? $"{client?.FirstName} {client?.LastName}";
                var monthName = GetMonthName(dto.Month);

                return (false, $"Ya existe un reporte de comprobantes para '{clientName}' del mes {monthName} {dto.Year}");
            }

            report.Month = dto.Month;
            report.Year = dto.Year;
            report.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            // Agregar nuevas imágenes si se proporcionaron
            if (files != null && files.Count > 0)
            {
                var (imageSuccess, imageError) = await _imageService.SaveImagesAsync(
                    report.Id,
                    report.ClientId,
                    report.Year,
                    report.Month,
                    files
                );

                if (!imageSuccess)
                    return (false, $"Reporte actualizado pero ocurrió un error al subir las imágenes: {imageError}");

                // Actualizar contador con el número REAL de imágenes
                // (incluye imágenes extraídas de PDFs)
                var totalImages = await _db.Set<VoucherImage>()
                    .Where(vi => vi.VoucherReportId == report.Id)
                    .CountAsync();
                
                report.TotalImagesUploaded = totalImages;
                await _db.SaveChangesAsync();
                
                _logger.LogInformation(
                    "Report {ReportId} updated. Total images: {TotalImages} ({FileCount} files added)",
                    report.Id, totalImages, files.Count);
            }

            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating voucher report");
            return (false, $"Error al actualizar el reporte: {ex.Message}");
        }
    }

    public async Task<(bool success, string? error)> DeleteAsync(int id)
    {
        try
        {
            var report = await _db.Set<VoucherReport>()
                .Include(vr => vr.Images)
                .FirstOrDefaultAsync(vr => vr.Id == id);

            if (report is null)
                return (false, "Reporte no encontrado");

            // Eliminar imágenes físicas
            if (report.Images.Any())
            {
                await _imageService.DeleteImagesByReportIdAsync(id);
            }

            // Eliminar Excel si existe
            if (!string.IsNullOrEmpty(report.ExcelFilePath))
            {
                DeletePhysicalFile(report.ExcelFilePath);
            }

            // Eliminar reporte (CASCADE eliminará imágenes de BD)
            _db.Set<VoucherReport>().Remove(report);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Deleted voucher report {ReportId}", id);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting voucher report {ReportId}", id);
            return (false, $"Error al eliminar el reporte: {ex.Message}");
        }
    }

    public async Task<bool> UpdateStatusAsync(int reportId, string newStatus, string? excelPath = null)
    {
        try
        {
            var report = await _db.Set<VoucherReport>().FindAsync(reportId);
            if (report == null) 
            {
                _logger.LogWarning("Report {ReportId} not found when trying to update status to {Status}", 
                    reportId, newStatus);
                return false;
            }

            var oldStatus = report.Status;
            report.Status = newStatus;
            report.UpdatedAt = DateTime.UtcNow;

            if (!string.IsNullOrEmpty(excelPath))
            {
                report.ExcelFilePath = excelPath;
            }

            // Marcar inicio de procesamiento
            if (newStatus == "Procesando" && !report.ProcessingStartedAt.HasValue)
            {
                report.ProcessingStartedAt = DateTime.UtcNow;
                _logger.LogInformation("Report {ReportId} processing started at {Time}", 
                    reportId, report.ProcessingStartedAt);
            }

            // Marcar fin de procesamiento
            if (newStatus == "Completado" || newStatus == "Completado con errores" || newStatus == "Error")
            {
                report.ProcessingCompletedAt = DateTime.UtcNow;
                _logger.LogInformation("Report {ReportId} processing completed at {Time}", 
                    reportId, report.ProcessingCompletedAt);
            }

            await _db.SaveChangesAsync();
            _logger.LogInformation("Updated status of report {ReportId} from '{OldStatus}' to '{NewStatus}'", 
                reportId, oldStatus, newStatus);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating status for report {ReportId} to {Status}", reportId, newStatus);
            return false;
        }
    }

    public async Task<bool> SaveAiExtractedDataAsync(int reportId, List<AiExtractedDataDto> data)
    {
        try
        {
            var report = await _db.Set<VoucherReport>()
                .Include(vr => vr.Images)
                .FirstOrDefaultAsync(vr => vr.Id == reportId);

            if (report == null) return false;

            decimal totalAmount = 0;
            int processedCount = 0; // Cuenta TODAS las imágenes procesadas (con éxito o error)
            int successCount = 0;   // Solo las exitosas con total extraído

            foreach (var item in data)
            {
                var image = report.Images.FirstOrDefault(img => img.Id == item.ImageId);
                if (image != null)
                {
                    image.AiExtractedTotal = item.ExtractedTotal;
                    image.AiConfidence = item.Confidence;
                    image.AiExtractedDate = item.ExtractedDate;
                    image.AiExtractedVendor = item.ExtractedVendor;
                    image.AiProcessingError = item.Error;
                    image.ProcessData = item.ProcessDataJson; // Guardar JSON completo

                    // Contar como procesada (aunque haya tenido error)
                    processedCount++;

                    if (item.ExtractedTotal.HasValue)
                    {
                        totalAmount += item.ExtractedTotal.Value;
                        successCount++;
                    }
                }
            }

            report.TotalAmount = totalAmount;
            report.TotalImagesProcessed = processedCount; // Ahora cuenta todas, no solo exitosas
            //report.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            _logger.LogInformation(
                "Saved AI extracted data for report {ReportId}. Total: {Total}, Processed: {Processed}, Success: {Success}",
                reportId, totalAmount, processedCount, successCount);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving AI extracted data for report {ReportId}", reportId);
            return false;
        }
    }

    public async Task<string?> GetExcelPhysicalPathAsync(int reportId)
    {
        var report = await _db.Set<VoucherReport>().FindAsync(reportId);
        if (report == null || string.IsNullOrEmpty(report.ExcelFilePath))
            return null;

        string physicalPath;

        if (_useDockerVolume)
        {
            var storagePath = _configuration["FileUpload:VoucherStoragePath"] ?? "/data/clientes/vouchers";
            var relativePart = report.ExcelFilePath.TrimStart('/').Replace("vouchers/", "");
            physicalPath = Path.Combine(storagePath, relativePart.Replace('/', Path.DirectorySeparatorChar));
        }
        else
        {
            physicalPath = Path.Combine(_webRootPath, report.ExcelFilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        }

        return File.Exists(physicalPath) ? physicalPath : null;
    }

    public async Task<string?> SaveExcelBytesAsync(int reportId, byte[] fileBytes, string fileName)
    {
        try
        {
            var report = await _db.Set<VoucherReport>()
                .Include(vr => vr.Client)
                .FirstOrDefaultAsync(vr => vr.Id == reportId);

            if (report == null)
            {
                _logger.LogWarning("Report {ReportId} not found for Excel save", reportId);
                return null;
            }

            _logger.LogInformation("Saving Excel for report {ReportId}, Size: {Size} bytes", 
                reportId, fileBytes.Length);

            // Determinar ruta de guardado
            string directoryPath;
            if (_useDockerVolume)
            {
                var storagePath = _configuration["FileUpload:VoucherStoragePath"] ?? "/data/clientes/vouchers";
                directoryPath = Path.Combine(
                    storagePath,
                    report.ClientId.ToString(),
                    report.Year.ToString(),
                    report.Month.ToString("D2"),
                    "results"
                );
            }
            else
            {
                directoryPath = Path.Combine(
                    _webRootPath,
                    "uploads",
                    "vouchers",
                    report.ClientId.ToString(),
                    report.Year.ToString(),
                    report.Month.ToString("D2"),
                    "results"
                );
            }

            Directory.CreateDirectory(directoryPath);

            var finalFileName = $"Comprobantes_{report.ClientId}_{report.Month:D2}_{report.Year}.xlsx";
            var physicalPath = Path.Combine(directoryPath, finalFileName);

            // Guardar archivo desde bytes
            await File.WriteAllBytesAsync(physicalPath, fileBytes);

            _logger.LogInformation("Excel saved to {Path} ({Size} bytes)", physicalPath, fileBytes.Length);

            // Guardar ruta relativa en BD
            string relativePath;
            if (_useDockerVolume)
            {
                relativePath = $"/vouchers/{report.ClientId}/{report.Year}/{report.Month:D2}/results/{finalFileName}";
            }
            else
            {
                relativePath = $"/uploads/vouchers/{report.ClientId}/{report.Year}/{report.Month:D2}/results/{finalFileName}";
            }

            // Actualizar el registro en la base de datos con la ruta del Excel
            report.ExcelFilePath = relativePath;
            await _db.SaveChangesAsync();

            _logger.LogInformation("Excel path updated in database for report {ReportId}: {Path}", reportId, relativePath);

            return relativePath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving Excel for report {ReportId}", reportId);
            return null;
        }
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

    private void DeletePhysicalFile(string relativePath)
    {
        try
        {
            string physicalPath;

            if (_useDockerVolume)
            {
                var storagePath = _configuration["FileUpload:VoucherStoragePath"] ?? "/data/clientes/vouchers";
                var relativePart = relativePath.TrimStart('/').Replace("vouchers/", "");
                physicalPath = Path.Combine(storagePath, relativePart.Replace('/', Path.DirectorySeparatorChar));
            }
            else
            {
                physicalPath = Path.Combine(_webRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            }

            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
                _logger.LogDebug("Deleted physical file: {Path}", physicalPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting physical file: {Path}", relativePath);
        }
    }
}
