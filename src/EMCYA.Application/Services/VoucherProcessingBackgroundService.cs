using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace EMCYA.Application.Services;

/// <summary>
/// Servicio para procesar vouchers en background usando Hangfire
/// Procesa imágenes en lotes para permitir procesamiento paralelo de múltiples reportes
/// </summary>
public class VoucherProcessingBackgroundService
{
    private readonly IVoucherReportService _voucherReportService;
    private readonly IVoucherImageService _voucherImageService;
    private readonly IGeminiVoucherService _geminiVoucherService;
    private readonly IVoucherExcelService _voucherExcelService;
    private readonly ILogger<VoucherProcessingBackgroundService> _logger;

    public VoucherProcessingBackgroundService(
        IVoucherReportService voucherReportService,
        IVoucherImageService voucherImageService,
        IGeminiVoucherService geminiVoucherService,
        IVoucherExcelService voucherExcelService,
        ILogger<VoucherProcessingBackgroundService> logger)
    {
        _voucherReportService = voucherReportService;
        _voucherImageService = voucherImageService;
        _geminiVoucherService = geminiVoucherService;
        _voucherExcelService = voucherExcelService;
        _logger = logger;
    }

    /// <summary>
    /// Procesa un reporte completo de vouchers en background
    /// Este método es llamado por Hangfire
    /// </summary>
    public async Task ProcessVoucherReportAsync(int reportId)
    {
        try
        {
            _logger.LogInformation("=== [HANGFIRE] Starting voucher processing for report {ReportId} ===", reportId);

            // Obtener el reporte completo con imágenes
            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
            {
                _logger.LogError("Report {ReportId} not found", reportId);
                return;
            }

            if (report.Images == null || !report.Images.Any())
            {
                _logger.LogWarning("Report {ReportId} has no images to process", reportId);
                await _voucherReportService.UpdateStatusAsync(reportId, "Error");
                return;
            }

            // Cambiar estado a "Procesando"
            await _voucherReportService.UpdateStatusAsync(reportId, "Procesando");

            // Contar cuántas imágenes provienen de PDFs
            var pdfSourcedImages = report.Images.Where(img => img.IsFromPdf).ToList();
            var directImages = report.Images.Where(img => !img.IsFromPdf).ToList();
            
            if (pdfSourcedImages.Any())
            {
                var pdfGroups = pdfSourcedImages
                    .GroupBy(img => img.SourcePdfFileName)
                    .Select(g => new { PdfName = g.Key, PageCount = g.Count() })
                    .ToList();
                
                _logger.LogInformation(
                    "Report {ReportId} contains {DirectImageCount} direct images and {PdfImageCount} images from {PdfCount} PDF(s): {PdfDetails}",
                    reportId,
                    directImages.Count,
                    pdfSourcedImages.Count,
                    pdfGroups.Count,
                    string.Join(", ", pdfGroups.Select(g => $"{g.PdfName} ({g.PageCount} pages)"))
                );
            }

            // Preparar lista de imágenes con sus rutas físicas
            var imagesToProcess = new List<(int ImageId, string FilePath, string FileName)>();

            foreach (var image in report.Images)
            {
                var physicalPath = await _voucherImageService.GetImagePhysicalPathAsync(image.Id);
                if (!string.IsNullOrEmpty(physicalPath) && System.IO.File.Exists(physicalPath))
                {
                    // Agregar información adicional si viene de PDF
                    var displayName = image.IsFromPdf 
                        ? $"{image.SourcePdfFileName} - Página {image.PdfPageNumber}"
                        : image.FileName;
                    
                    imagesToProcess.Add((image.Id, physicalPath, displayName));
                }
                else
                {
                    _logger.LogWarning("Image {ImageId} not found at path for report {ReportId}", 
                        image.Id, reportId);
                }
            }

            if (!imagesToProcess.Any())
            {
                await _voucherReportService.UpdateStatusAsync(reportId, "Error");
                _logger.LogError("No valid images found to process for report {ReportId}", reportId);
                return;
            }

            _logger.LogInformation("Processing {Count} images with Gemini for report {ReportId}", 
                imagesToProcess.Count, reportId);

            // Procesar todas las imágenes con Gemini
            var results = await _geminiVoucherService.ProcessMultipleImagesAsync(
                imagesToProcess,
                onProgress: (processed, total) =>
                {
                    _logger.LogInformation("[PROGRESS] Report {ReportId}: {Processed}/{Total} images processed", 
                        reportId, processed, total);
                },
                cancellationToken: CancellationToken.None
            );

            // Actualizar datos extraídos en la base de datos
            // Incluir TODAS las imágenes (exitosas Y con error) para tener registro completo
            var aiExtractedData = results
                .Select(r => new AiExtractedDataDto
                {
                    ImageId = r.ImageId,
                    ExtractedTotal = r.Success && r.ExtractedData != null ? r.ExtractedData.ImporteTotalComprobante : null,
                    Confidence = r.Success && r.ExtractedData != null ? r.ExtractedData.Confianza : null,
                    ExtractedDate = r.Success && r.ExtractedData != null ? ParseDate(r.ExtractedData.FechaEmision) : null,
                    ExtractedVendor = r.Success && r.ExtractedData != null ? r.ExtractedData.RazonSocialCliente : null,
                    Error = !r.Success ? r.Error : (r.ExtractedData?.MensajeError)
                })
                .ToList();

            await _voucherReportService.SaveAiExtractedDataAsync(reportId, aiExtractedData);
            
            _logger.LogInformation("Saved {Count} AI extracted data records for report {ReportId}", 
                aiExtractedData.Count, reportId);

            // Generar Excel con los resultados
            _logger.LogInformation("Generating Excel for report {ReportId}", reportId);

            var excelBytes = _voucherExcelService.GenerateExcel(
                results,
                report.ClientName,
                report.Month,
                report.Year
            );

            // Guardar Excel
            var excelPath = await _voucherReportService.SaveExcelBytesAsync(
                reportId,
                excelBytes,
                $"Comprobantes_{report.ClientId}_{report.Month:D2}_{report.Year}.xlsx"
            );

            // Calcular totales
            var totalAmount = results
                .Where(r => r.Success && r.ExtractedData?.ImporteTotalComprobante != null)
                .Sum(r => r.ExtractedData!.ImporteTotalComprobante!.Value);

            var successCount = results.Count(r => r.Success);
            var errorCount = results.Count(r => !r.Success);

            _logger.LogInformation(
                "Processing summary for report {ReportId}: Total images={Total}, Success={Success}, Errors={Errors}, TotalAmount={Amount:C}",
                reportId, results.Count, successCount, errorCount, totalAmount);

            // Actualizar estado final
            var finalStatus = errorCount == 0 ? "Completado" : "Completado con errores";
            
            var updateSuccess = await _voucherReportService.UpdateStatusAsync(reportId, finalStatus, excelPath);
            
            if (!updateSuccess)
            {
                _logger.LogError("Failed to update final status for report {ReportId}", reportId);
            }
            else
            {
                _logger.LogInformation("Report {ReportId} status updated to '{Status}'", reportId, finalStatus);
            }

            _logger.LogInformation(
                "=== [HANGFIRE] Processing completed for report {ReportId}. Success: {Success}, Errors: {Errors}, Total: {Total:C} ===",
                reportId, successCount, errorCount, totalAmount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "=== [HANGFIRE] ERROR processing report {ReportId} ===", reportId);
            await _voucherReportService.UpdateStatusAsync(reportId, "Error");
            throw; // Re-throw para que Hangfire lo reintente
        }
    }

    /// <summary>
    /// Procesa una sola imagen (para procesamiento más granular)
    /// Útil si querés procesar imagen por imagen en jobs separados
    /// </summary>
    public async Task ProcessSingleImageAsync(int reportId, int imageId, string imagePath, string fileName)
    {
        try
        {
            _logger.LogInformation("Processing image {ImageId} for report {ReportId}", imageId, reportId);

            var extractedData = await _geminiVoucherService.ProcessImageAsync(imagePath);

            var aiData = new List<AiExtractedDataDto>
            {
                new AiExtractedDataDto
                {
                    ImageId = imageId,
                    ExtractedTotal = extractedData.ImporteTotalComprobante,
                    Confidence = extractedData.Confianza,
                    ExtractedDate = ParseDate(extractedData.FechaEmision),
                    ExtractedVendor = extractedData.RazonSocialCliente,
                    Error = extractedData.MensajeError
                }
            };

            await _voucherReportService.SaveAiExtractedDataAsync(reportId, aiData);

            _logger.LogInformation("Image {ImageId} processed successfully. Total: {Total}", 
                imageId, extractedData.ImporteTotalComprobante);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing image {ImageId} for report {ReportId}", imageId, reportId);
            
            // Guardar el error en la base de datos
            var aiData = new List<AiExtractedDataDto>
            {
                new AiExtractedDataDto
                {
                    ImageId = imageId,
                    Error = ex.Message
                }
            };
            await _voucherReportService.SaveAiExtractedDataAsync(reportId, aiData);
            
            throw; // Re-throw para Hangfire retry
        }
    }

    private static DateTime? ParseDate(string? dateStr)
    {
        if (string.IsNullOrWhiteSpace(dateStr))
            return null;

        if (DateTime.TryParseExact(dateStr, "dd/MM/yyyy", 
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, 
            out var date))
        {
            return date;
        }

        if (DateTime.TryParse(dateStr, out date))
        {
            return date;
        }

        return null;
    }
}
