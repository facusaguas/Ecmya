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
                    Error = !r.Success ? r.Error : (r.ExtractedData?.MensajeError),
                    ProcessDataJson = r.ExtractedData != null 
                        ? System.Text.Json.JsonSerializer.Serialize(r.ExtractedData, new System.Text.Json.JsonSerializerOptions 
                        { 
                            WriteIndented = false,
                            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
                        })
                        : null
                })
                .ToList();

            await _voucherReportService.SaveAiExtractedDataAsync(reportId, aiExtractedData);
            
            _logger.LogInformation("Saved {Count} AI extracted data records for report {ReportId}", 
                aiExtractedData.Count, reportId);

            // Calcular totales
            var totalAmount = results
                .Where(r => r.Success && r.ExtractedData?.ImporteTotalComprobante != null)
                .Sum(r => r.ExtractedData!.ImporteTotalComprobante!.Value);

            var successCount = results.Count(r => r.Success);
            var errorCount = results.Count(r => !r.Success);

            _logger.LogInformation(
                "Processing summary for report {ReportId}: Total images={Total}, Success={Success}, Errors={Errors}, TotalAmount={Amount:C}",
                reportId, results.Count, successCount, errorCount, totalAmount);

            // Actualizar estado final (SIN generar Excel aquí)
            var finalStatus = errorCount == 0 ? "Completado" : "Completado con errores";
            
            var updateSuccess = await _voucherReportService.UpdateStatusAsync(reportId, finalStatus);
            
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

            // Serializar JSON completo
            var processDataJson = System.Text.Json.JsonSerializer.Serialize(extractedData,
                new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = false,
                    PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
                });

            var aiData = new List<AiExtractedDataDto>
            {
                new AiExtractedDataDto
                {
                    ImageId = imageId,
                    ExtractedTotal = extractedData.ImporteTotalComprobante,
                    Confidence = extractedData.Confianza,
                    ExtractedDate = ParseDate(extractedData.FechaEmision),
                    ExtractedVendor = extractedData.RazonSocialCliente,
                    Error = extractedData.MensajeError,
                    ProcessDataJson = processDataJson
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

    /// <summary>
    /// Reprocesa una sola imagen que falló anteriormente
    /// Llamado desde el botón "Reprocesar" en la UI
    /// </summary>
    public async Task ReprocessSingleImageAsync(int imageId)
    {
        try
        {
            _logger.LogInformation("=== [REPROCESS] Starting reprocessing for image {ImageId} ===", imageId);

            // Obtener información de la imagen desde el reporte service (que tiene acceso completo)
            var image = await _voucherReportService.GetImageByIdAsync(imageId);
            if (image == null)
            {
                _logger.LogError("Image {ImageId} not found", imageId);
                return;
            }

            // Obtener la ruta física de la imagen
            var physicalPath = await _voucherImageService.GetImagePhysicalPathAsync(imageId);
            if (string.IsNullOrEmpty(physicalPath) || !System.IO.File.Exists(physicalPath))
            {
                _logger.LogError("Physical file not found for image {ImageId} at path {Path}", 
                    imageId, physicalPath);
                
                // Guardar el error
                var errorData = new List<AiExtractedDataDto>
                {
                    new AiExtractedDataDto
                    {
                        ImageId = imageId,
                        Error = "Archivo físico no encontrado"
                    }
                };
                await _voucherReportService.SaveAiExtractedDataAsync(image.VoucherReportId, errorData);
                return;
            }

            _logger.LogInformation("Reprocessing image {ImageId} from report {ReportId} with Gemini", 
                imageId, image.VoucherReportId);

            // Procesar la imagen con Gemini
            var extractedData = await _geminiVoucherService.ProcessImageAsync(physicalPath);

            // Serializar el JSON completo
            var processDataJson = System.Text.Json.JsonSerializer.Serialize(extractedData, 
                new System.Text.Json.JsonSerializerOptions 
                { 
                    WriteIndented = false,
                    PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
                });

            // Guardar los datos extraídos
            var aiData = new List<AiExtractedDataDto>
            {
                new AiExtractedDataDto
                {
                    ImageId = imageId,
                    ExtractedTotal = extractedData.ImporteTotalComprobante,
                    Confidence = extractedData.Confianza,
                    ExtractedDate = ParseDate(extractedData.FechaEmision),
                    ExtractedVendor = extractedData.RazonSocialCliente,
                    Error = extractedData.MensajeError,
                    ProcessDataJson = processDataJson
                }
            };

            await _voucherReportService.SaveAiExtractedDataAsync(image.VoucherReportId, aiData);

            var status = extractedData.ImporteTotalComprobante.HasValue ? "exitosamente" : "con errores";
            _logger.LogInformation(
                "=== [REPROCESS] Image {ImageId} reprocessed {Status}. Total: {Total}, Confidence: {Confidence} ===",
                imageId, status, extractedData.ImporteTotalComprobante, extractedData.Confianza);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "=== [REPROCESS] ERROR reprocessing image {ImageId} ===", imageId);
            
            // Intentar guardar el error si tenemos acceso a la imagen
            try
            {
                var image = await _voucherReportService.GetImageByIdAsync(imageId);
                if (image != null)
                {
                    var errorData = new List<AiExtractedDataDto>
                    {
                        new AiExtractedDataDto
                        {
                            ImageId = imageId,
                            Error = $"Error al reprocesar: {ex.Message}"
                        }
                    };
                    await _voucherReportService.SaveAiExtractedDataAsync(image.VoucherReportId, errorData);
                }
            }
            catch (Exception innerEx)
            {
                _logger.LogError(innerEx, "Failed to save error for image {ImageId}", imageId);
            }
            
            throw; // Re-throw para que Hangfire lo reintente si está configurado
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
