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
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<VoucherReportService> _logger;
    private readonly string _webRootPath;
    private readonly bool _useDockerVolume;

    public VoucherReportService(
        AppDbContext db,
        IVoucherImageService imageService,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        string webRootPath,
        ILogger<VoucherReportService> logger)
    {
        _db = db;
        _imageService = imageService;
        _httpClientFactory = httpClientFactory;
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
                AiExtractedTotal = vi.AiExtractedTotal,
                AiConfidence = vi.AiConfidence,
                AiExtractedDate = vi.AiExtractedDate,
                AiExtractedVendor = vi.AiExtractedVendor,
                AiProcessingError = vi.AiProcessingError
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
                TotalImagesUploaded = files.Count,
                CreatedBy = "Admin" // TODO: Get from current user
            };

            _db.Set<VoucherReport>().Add(report);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Created voucher report {ReportId} for client {ClientId}", 
                report.Id, dto.ClientId);

            // Guardar imágenes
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

            return (true, null, report.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating voucher report");
            return (false, $"Error al crear el reporte: {ex.Message}", null);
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

                // Actualizar contador de imágenes
                report.TotalImagesUploaded += files.Count;
                await _db.SaveChangesAsync();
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
            if (report == null) return false;

            report.Status = newStatus;
            report.UpdatedAt = DateTime.UtcNow;

            if (!string.IsNullOrEmpty(excelPath))
            {
                report.ExcelFilePath = excelPath;
            }

            if (newStatus == "Procesando" && !report.ProcessingStartedAt.HasValue)
            {
                report.ProcessingStartedAt = DateTime.UtcNow;
            }

            if (newStatus == "Completado" && !report.ProcessingCompletedAt.HasValue)
            {
                report.ProcessingCompletedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync();
            _logger.LogInformation("Updated status of report {ReportId} to {Status}", reportId, newStatus);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating status for report {ReportId}", reportId);
            return false;
        }
    }

    public async Task<bool> UpdateWebhookTriggeredAsync(int reportId, string? responseData = null)
    {
        try
        {
            var report = await _db.Set<VoucherReport>().FindAsync(reportId);
            if (report == null) return false;

            report.N8nWebhookTriggered = true;
            report.N8nResponseData = responseData;
            report.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            _logger.LogInformation("Updated webhook triggered flag for report {ReportId}", reportId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating webhook flag for report {ReportId}", reportId);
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
            int processedCount = 0;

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

                    if (item.ExtractedTotal.HasValue)
                    {
                        totalAmount += item.ExtractedTotal.Value;
                        processedCount++;
                    }
                }
            }

            report.TotalAmount = totalAmount;
            report.TotalImagesProcessed = processedCount;
            report.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            _logger.LogInformation("Saved AI extracted data for report {ReportId}. Total: {Total}, Processed: {Count}",
                reportId, totalAmount, processedCount);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving AI extracted data for report {ReportId}", reportId);
            return false;
        }
    }

    public async Task<string?> DownloadAndSaveExcelAsync(int reportId, string excelUrl)
    {
        try
        {
            var report = await _db.Set<VoucherReport>()
                .Include(vr => vr.Client)
                .FirstOrDefaultAsync(vr => vr.Id == reportId);

            if (report == null)
            {
                _logger.LogWarning("Report {ReportId} not found for Excel download", reportId);
                return null;
            }

            _logger.LogInformation("Downloading Excel from {Url} for report {ReportId}", excelUrl, reportId);

            // Descargar Excel desde n8n
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromMinutes(5); // Timeout de 5 minutos

            var excelBytes = await httpClient.GetByteArrayAsync(excelUrl);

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

            var fileName = $"Comprobantes_{report.ClientId}_{report.Month:D2}_{report.Year}.xlsx";
            var physicalPath = Path.Combine(directoryPath, fileName);

            await File.WriteAllBytesAsync(physicalPath, excelBytes);
            _logger.LogInformation("Excel saved to {Path}", physicalPath);

            // Guardar ruta relativa en BD
            string relativePath;
            if (_useDockerVolume)
            {
                relativePath = $"/vouchers/{report.ClientId}/{report.Year}/{report.Month:D2}/results/{fileName}";
            }
            else
            {
                relativePath = $"/uploads/vouchers/{report.ClientId}/{report.Year}/{report.Month:D2}/results/{fileName}";
            }

            return relativePath;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading Excel for report {ReportId} from {Url}", reportId, excelUrl);
            return null;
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
