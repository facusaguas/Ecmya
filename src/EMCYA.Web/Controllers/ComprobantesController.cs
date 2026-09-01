using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace EMCYA.Web.Controllers;

[Authorize(Roles = "Admin")]
public class ComprobantesController : Controller
{
    private readonly IClientService _clientService;
    private readonly IVoucherReportService _voucherReportService;
    private readonly IVoucherImageService _voucherImageService;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ComprobantesController> _logger;

    public ComprobantesController(
        IClientService clientService,
        IVoucherReportService voucherReportService,
        IVoucherImageService voucherImageService,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<ComprobantesController> logger)
    {
        _clientService = clientService;
        _voucherReportService = voucherReportService;
        _voucherImageService = voucherImageService;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Vista principal de carga de comprobantes con IA
    /// </summary>
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Comprobantes con IA";
        ViewData["ActiveMenu"] = "Comprobantes";
        
        var clients = await _clientService.GetAllAsync();
        return View(clients);
    }

    /// <summary>
    /// Obtener reportes de comprobantes por cliente con filtros
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetComprobantesByCliente(
        int clienteId, 
        int? mes, 
        int? anio, 
        string? status)
    {
        try
        {
            var reportes = await _voucherReportService.GetReportsByClientAsync(
                clienteId, 
                mes, 
                anio, 
                status
            );
            return Json(reportes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting voucher reports for client {ClientId}", clienteId);
            return BadRequest(new { message = "Error al obtener los comprobantes" });
        }
    }

    /// <summary>
    /// Obtener detalle de un reporte de comprobantes
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetComprobanteDetalle(int id)
    {
        try
        {
            var reporte = await _voucherReportService.GetReportByIdAsync(id);
            if (reporte is null) 
                return NotFound(new { message = "Reporte no encontrado" });
            
            return Json(reporte);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting voucher report detail {ReportId}", id);
            return BadRequest(new { message = "Error al obtener el detalle del reporte" });
        }
    }

    /// <summary>
    /// Crear un nuevo reporte de comprobantes con imágenes
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateComprobante(
        [FromForm] VoucherReportFormDto dto, 
        List<IFormFile>? Files)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            return BadRequest(new { message = string.Join(". ", errors) });
        }

        try
        {
            var (success, error, reportId) = await _voucherReportService.CreateAsync(dto, Files);
            
            if (!success)
                return BadRequest(new { message = error });

            _logger.LogInformation("Created voucher report {ReportId} for client {ClientId}", 
                reportId, dto.ClientId);

            return Ok(new { 
                message = "Reporte de comprobantes creado exitosamente", 
                reportId 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating voucher report");
            return BadRequest(new { message = $"Error al crear el reporte: {ex.Message}" });
        }
    }

    /// <summary>
    /// Procesar comprobantes con IA - Dispara webhook a n8n
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessWithAI(int reportId)
    {
        try
        {
            // Obtener el reporte completo con imágenes
            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
                return NotFound(new { message = "Reporte no encontrado" });

            if (report.Images == null || !report.Images.Any())
                return BadRequest(new { message = "El reporte no tiene imágenes para procesar" });

            // Cambiar estado a "Procesando"
            await _voucherReportService.UpdateStatusAsync(reportId, "Procesando");

            // Preparar URLs de las imágenes para n8n
            var baseUrl = $"{Request.Scheme}://{Request.Host}";
            var imageUrls = report.Images.Select(img => new N8nImageDto
            {
                ImageId = img.Id,
                ImageUrl = $"{baseUrl}/Comprobantes/DownloadImage?imageId={img.Id}",
                FileName = img.FileName
            }).ToList();

            // Preparar el payload para n8n
            var payload = new N8nWebhookPayloadDto
            {
                ReportId = reportId,
                ClientId = report.ClientId,
                //ClientName = report.ClientName,
                Month = report.Month,
                Year = report.Year,
                Images = imageUrls,
                CallbackUrl = $"{baseUrl}/Comprobantes/N8nCallback"
            };

            // Obtener URL del webhook de n8n desde configuración
            var n8nWebhookUrl = _configuration["N8n:WebhookUrl"];
            if (string.IsNullOrEmpty(n8nWebhookUrl))
            {
                _logger.LogError("N8n:WebhookUrl not configured");
                await _voucherReportService.UpdateStatusAsync(reportId, "Error");
                return BadRequest(new { message = "La URL del webhook de n8n no está configurada" });
            }

            // Enviar POST a n8n
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromMinutes(2);

            var jsonPayload = JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            _logger.LogInformation("Sending webhook to n8n for report {ReportId}. URL: {Url}", 
                reportId, n8nWebhookUrl);

            var response = await httpClient.PostAsync(n8nWebhookUrl, content);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogError("n8n webhook failed with status {Status}. Response: {Response}", 
                    response.StatusCode, errorContent);
                
                await _voucherReportService.UpdateStatusAsync(reportId, "Error");
                return BadRequest(new { 
                    message = $"Error al comunicarse con n8n: {response.StatusCode}" 
                });
            }

            var responseData = await response.Content.ReadAsStringAsync();
            await _voucherReportService.UpdateWebhookTriggeredAsync(reportId, responseData);

            _logger.LogInformation("Successfully triggered n8n webhook for report {ReportId}", reportId);

            return Ok(new { 
                message = "Procesamiento con IA iniciado. Recibirás una notificación al completarse.",
                reportId 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing with AI for report {ReportId}", reportId);
            await _voucherReportService.UpdateStatusAsync(reportId, "Error");
            return BadRequest(new { message = $"Error al procesar con IA: {ex.Message}" });
        }
    }

    /// <summary>
    /// Callback de n8n con resultados del procesamiento de IA
    /// </summary>
    [HttpPost]
    [AllowAnonymous] // Permitir llamadas desde n8n sin autenticación
    public async Task<IActionResult> N8nCallback([FromBody] N8nCallbackDto callback)
    {
        try
        {
            _logger.LogInformation("Received n8n callback for report {ReportId}. Success: {Success}", 
                callback.ReportId, callback.Success);

            if (!callback.Success)
            {
                // Error en n8n
                await _voucherReportService.UpdateStatusAsync(callback.ReportId, "Error");
                _logger.LogError("n8n processing failed for report {ReportId}: {Error}", 
                    callback.ReportId, callback.ErrorMessage);
                return Ok(new { message = "Status updated to Error" });
            }

            // Guardar datos extraídos por IA
            if (callback.ExtractedData != null && callback.ExtractedData.Any())
            {
                await _voucherReportService.SaveAiExtractedDataAsync(
                    callback.ReportId, 
                    callback.ExtractedData
                );
            }

            // Descargar y guardar el Excel generado por n8n
            if (!string.IsNullOrEmpty(callback.ExcelFileUrl))
            {
                var excelPath = await _voucherReportService.DownloadAndSaveExcelAsync(
                    callback.ReportId, 
                    callback.ExcelFileUrl
                );

                if (excelPath != null)
                {
                    await _voucherReportService.UpdateStatusAsync(
                        callback.ReportId, 
                        "Completado", 
                        excelPath
                    );
                    _logger.LogInformation("Processing completed for report {ReportId}. Excel saved: {Path}", 
                        callback.ReportId, excelPath);
                }
                else
                {
                    await _voucherReportService.UpdateStatusAsync(callback.ReportId, "Error");
                    _logger.LogError("Failed to download Excel for report {ReportId}", callback.ReportId);
                }
            }
            else
            {
                await _voucherReportService.UpdateStatusAsync(callback.ReportId, "Completado");
            }

            // TODO: Enviar email al cliente con el Excel (implementar después)

            return Ok(new { message = "Callback processed successfully" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing n8n callback for report {ReportId}", 
                callback.ReportId);
            return BadRequest(new { message = $"Error processing callback: {ex.Message}" });
        }
    }

    /// <summary>
    /// Descargar imagen - usado por n8n para obtener las imágenes
    /// </summary>
    [HttpGet]
    [AllowAnonymous] // Permitir que n8n descargue las imágenes
    public async Task<IActionResult> DownloadImage(int imageId)
    {
        try
        {
            _logger.LogInformation("=== DOWNLOAD IMAGE START === ImageId: {ImageId}", imageId);
            
            var physicalPath = await _voucherImageService.GetImagePhysicalPathAsync(imageId);
            _logger.LogInformation("Physical path resolved: {Path}", physicalPath);

            if (physicalPath == null || !System.IO.File.Exists(physicalPath))
            {
                _logger.LogWarning("Image {ImageId} not found at path {Path}", imageId, physicalPath);
                return NotFound("Image not found");
            }

            // Leer el archivo como bytes
            var fileBytes = await System.IO.File.ReadAllBytesAsync(physicalPath);
            var contentType = GetImageContentType(Path.GetExtension(physicalPath));

            _logger.LogInformation("Serving image {ImageId}: {Size} bytes, ContentType: {ContentType}", 
                imageId, fileBytes.Length, contentType);

            // Retornar el archivo directamente sin Content-Disposition
            return File(fileBytes, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "=== ERROR downloading image {ImageId} ===", imageId);
            return StatusCode(500, new { message = "Error al descargar la imagen", error = ex.Message });
        }
    }

    /// <summary>
    /// Descargar archivo Excel generado
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> DownloadExcel(int reportId)
    {
        try
        {
            var physicalPath = await _voucherReportService.GetExcelPhysicalPathAsync(reportId);

            if (physicalPath == null || !System.IO.File.Exists(physicalPath))
            {
                _logger.LogWarning("Excel for report {ReportId} not found", reportId);
                return NotFound("Archivo Excel no encontrado");
            }

            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
                return NotFound("Reporte no encontrado");

            var fileName = $"Comprobantes_{report.ClientName}_{report.Month:D2}_{report.Year}.xlsx";
            var contentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

            _logger.LogInformation("Downloading Excel for report {ReportId}", reportId);

            return PhysicalFile(physicalPath, contentType, fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading Excel for report {ReportId}", reportId);
            return BadRequest(new { message = "Error al descargar el archivo Excel" });
        }
    }

    /// <summary>
    /// Eliminar un reporte de comprobantes
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteComprobante(int id)
    {
        try
        {
            var (success, error) = await _voucherReportService.DeleteAsync(id);

            if (!success)
                return BadRequest(new { message = error ?? "Error al eliminar el reporte" });

            _logger.LogInformation("Deleted voucher report {ReportId}", id);

            return Ok(new { message = "Reporte eliminado exitosamente" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting voucher report {ReportId}", id);
            return BadRequest(new { message = $"Error al eliminar el reporte: {ex.Message}" });
        }
    }

    /// <summary>
    /// Eliminar una imagen individual de un reporte
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(int imageId)
    {
        try
        {
            var (success, error) = await _voucherImageService.DeleteImageAsync(imageId);

            if (!success)
                return BadRequest(new { message = error ?? "Error al eliminar la imagen" });

            _logger.LogInformation("Deleted voucher image {ImageId}", imageId);

            return Ok(new { message = "Imagen eliminada exitosamente" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting voucher image {ImageId}", imageId);
            return BadRequest(new { message = $"Error al eliminar la imagen: {ex.Message}" });
        }
    }

    /// <summary>
    /// Endpoint de diagnóstico para verificar configuración
    /// </summary>
    [HttpGet]
    public IActionResult DiagnosticoComprobantes()
    {
        var env = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var uploadsPath = Path.Combine(env.WebRootPath, "uploads", "vouchers");
        var n8nWebhookUrl = _configuration["N8n:WebhookUrl"];
        var useDockerVolume = _configuration.GetValue<bool>("FileUpload:UseDockerVolume", false);

        var diagnostico = new
        {
            WebRootPath = env.WebRootPath,
            WebRootPathExists = Directory.Exists(env.WebRootPath),
            UploadsPath = uploadsPath,
            UploadsPathExists = Directory.Exists(uploadsPath),
            CanWrite = TestWritePermissions(uploadsPath),
            N8nWebhookUrl = n8nWebhookUrl,
            N8nConfigured = !string.IsNullOrEmpty(n8nWebhookUrl),
            UseDockerVolume = useDockerVolume
        };

        return Json(diagnostico);
    }

    private static string GetImageContentType(string extension)
    {
        return extension.ToLower() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".bmp" => "image/bmp",
            ".webp" => "image/webp",
            ".tiff" or ".tif" => "image/tiff",
            _ => "application/octet-stream"
        };
    }

    private bool TestWritePermissions(string path)
    {
        try
        {
            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            var testFile = Path.Combine(path, $"test_{Guid.NewGuid()}.tmp");
            System.IO.File.WriteAllText(testFile, "test");
            System.IO.File.Delete(testFile);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
