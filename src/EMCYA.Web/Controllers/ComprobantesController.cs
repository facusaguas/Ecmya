using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Hangfire;

namespace EMCYA.Web.Controllers;

[Authorize(Roles = "Admin")]
public class ComprobantesController : Controller
{
    private readonly IClientService _clientService;
    private readonly IVoucherReportService _voucherReportService;
    private readonly IVoucherImageService _voucherImageService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ComprobantesController> _logger;
    private readonly IBackgroundJobClient _backgroundJobClient;

    public ComprobantesController(
        IClientService clientService,
        IVoucherReportService voucherReportService,
        IVoucherImageService voucherImageService,
        IConfiguration configuration,
        ILogger<ComprobantesController> logger,
        IBackgroundJobClient backgroundJobClient)
    {
        _clientService = clientService;
        _voucherReportService = voucherReportService;
        _voucherImageService = voucherImageService;
        _configuration = configuration;
        _logger = logger;
        _backgroundJobClient = backgroundJobClient;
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
    /// Procesar comprobantes con Gemini AI en background usando Hangfire
    /// El usuario puede cerrar el navegador mientras procesa
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcessWithAI(int reportId)
    {
        try
        {
            _logger.LogInformation("Enqueuing voucher processing for report {ReportId}", reportId);

            // Obtener el reporte para validar que existe
            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
                return NotFound(new { message = "Reporte no encontrado" });

            if (report.Images == null || !report.Images.Any())
                return BadRequest(new { message = "El reporte no tiene imágenes para procesar" });

            // Encolar el trabajo en Hangfire (cola prioritaria "vouchers")
            var jobId = _backgroundJobClient.Enqueue<VoucherProcessingBackgroundService>(
                service => service.ProcessVoucherReportAsync(reportId)
            );

            _logger.LogInformation("Voucher processing enqueued with JobId {JobId} for report {ReportId}", 
                jobId, reportId);

            return Ok(new
            {
                message = "Procesamiento iniciado en segundo plano. Puede cerrar esta ventana.",
                reportId,
                jobId,
                dashboardUrl = "/hangfire/jobs/details/" + jobId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enqueuing voucher processing for report {ReportId}", reportId);
            return BadRequest(new { message = $"Error al iniciar el procesamiento: {ex.Message}" });
        }
    }

    /// <summary>
    /// Obtener el estado actual del procesamiento de un reporte
    /// Usado por el frontend para refrescar la UI automáticamente
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetProcessingStatus(int reportId)
    {
        try
        {
            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
                return NotFound(new { message = "Reporte no encontrado" });

            return Ok(new
            {
                reportId = report.Id,
                status = report.Status,
                totalImages = report.TotalImagesUploaded,
                processedImages = report.TotalImagesProcessed,
                totalAmount = report.TotalAmount,
                excelFilePath = report.ExcelFilePath,
                hasExcel = !string.IsNullOrEmpty(report.ExcelFilePath),
                processingStartedAt = report.ProcessingStartedAt,
                processingCompletedAt = report.ProcessingCompletedAt,
                isProcessing = report.Status == "Procesando",
                isCompleted = report.Status == "Completado" || report.Status == "Completado con errores",
                hasErrors = report.Status == "Error" || report.Status == "Completado con errores"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting processing status for report {ReportId}", reportId);
            return BadRequest(new { message = "Error al obtener el estado" });
        }
    }

    /// <summary>
    /// Descargar imagen de comprobante
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> DownloadImage(int imageId)
    {
        try
        {
            _logger.LogDebug("Downloading image {ImageId}", imageId);
            
            var physicalPath = await _voucherImageService.GetImagePhysicalPathAsync(imageId);

            if (physicalPath == null || !System.IO.File.Exists(physicalPath))
            {
                _logger.LogWarning("Image {ImageId} not found at path {Path}", imageId, physicalPath);
                return NotFound("Imagen no encontrada");
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(physicalPath);
            var contentType = GetImageContentType(Path.GetExtension(physicalPath));

            return File(fileBytes, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading image {ImageId}", imageId);
            return StatusCode(500, new { message = "Error al descargar la imagen" });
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
        var geminiApiKey = _configuration["Gemini:ApiKey"];
        var geminiModel = _configuration["Gemini:Model"];
        var useDockerVolume = _configuration.GetValue<bool>("FileUpload:UseDockerVolume", false);

        var diagnostico = new
        {
            WebRootPath = env.WebRootPath,
            WebRootPathExists = Directory.Exists(env.WebRootPath),
            UploadsPath = uploadsPath,
            UploadsPathExists = Directory.Exists(uploadsPath),
            CanWrite = TestWritePermissions(uploadsPath),
            GeminiConfigured = !string.IsNullOrEmpty(geminiApiKey) && geminiApiKey != "<your_gemini_api_key>",
            GeminiModel = geminiModel,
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

    private static bool TestWritePermissions(string path)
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
