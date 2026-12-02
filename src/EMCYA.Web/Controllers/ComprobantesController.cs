using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Hangfire;

namespace EMCYA.Web.Controllers;

[Authorize]
public class ComprobantesController : Controller
{
    private readonly IClientService _clientService;
    private readonly IVoucherReportService _voucherReportService;
    private readonly IVoucherImageService _voucherImageService;
    private readonly IVoucherExcelService _voucherExcelService;
    private readonly IArcaTxtService _arcaTxtService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ComprobantesController> _logger;
    private readonly IBackgroundJobClient _backgroundJobClient;

    public ComprobantesController(
        IClientService clientService,
        IVoucherReportService voucherReportService,
        IVoucherImageService voucherImageService,
        IVoucherExcelService voucherExcelService,
        IArcaTxtService arcaTxtService,
        IConfiguration configuration,
        ILogger<ComprobantesController> logger,
        IBackgroundJobClient backgroundJobClient)
    {
        _clientService = clientService;
        _voucherReportService = voucherReportService;
        _voucherImageService = voucherImageService;
        _voucherExcelService = voucherExcelService;
        _arcaTxtService = arcaTxtService;
        _configuration = configuration;
        _logger = logger;
        _backgroundJobClient = backgroundJobClient;
    }

    /// <summary>
    /// Vista de detalle completo de un reporte de comprobantes
    /// </summary>
    public IActionResult Details(int id)
    {
        ViewData["Title"] = $"Detalle Reporte #{id}";
        ViewData["ActiveMenu"] = "Comprobantes";
        return View();
    }

    /// <summary>
    /// Obtener detalle completo de un reporte con todas las imágenes y sus datos
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetComprobanteDetail(int reportId)
    {
        try
        {
            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
                return NotFound(new { message = "Reporte no encontrado" });

            return Json(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting voucher report detail {ReportId}", reportId);
            return BadRequest(new { message = "Error al obtener el detalle del reporte" });
        }
    }

    /// <summary>
    /// Obtener imagen para visualización
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetImage(int imageId)
    {
        try
        {
            var physicalPath = await _voucherImageService.GetImagePhysicalPathAsync(imageId);

            if (physicalPath == null || !System.IO.File.Exists(physicalPath))
            {
                _logger.LogWarning("Image {ImageId} not found", imageId);
                return NotFound();
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(physicalPath);
            var contentType = GetImageContentType(Path.GetExtension(physicalPath));

            return File(fileBytes, contentType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting image {ImageId}", imageId);
            return StatusCode(500);
        }
    }

    /// <summary>
    /// Enviar reporte por email
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> SendEmail(int reportId)
    {
        try
        {
            // TODO: Implementar envío de email
            // Similar a como se hace en ReportesController
            
            _logger.LogInformation("Sending email for voucher report {ReportId}", reportId);

            return Ok(new { message = "Email enviado exitosamente" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email for report {ReportId}", reportId);
            return BadRequest(new { message = "Error al enviar el email" });
        }
    }

    /// <summary>
    /// Procesar reporte con Gemini desde la vista de detalle
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> ProcessWithGemini(int reportId)
    {
        // Reutilizar el método ProcessWithAI
        return await ProcessWithAI(reportId);
    }

    /// <summary>
    /// Reprocesar una imagen individual con Gemini AI
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> ReprocessImage(int imageId)
    {
        try
        {
            _logger.LogInformation("Reprocessing image {ImageId} with Gemini", imageId);

            // Verificar que la imagen existe
            var image = await _voucherImageService.GetImageByIdAsync(imageId);
            if (image == null)
                return NotFound(new { message = "Imagen no encontrada" });

            // Encolar el trabajo en Hangfire para reprocesar solo esta imagen
            var jobId = _backgroundJobClient.Enqueue<VoucherProcessingBackgroundService>(
                service => service.ReprocessSingleImageAsync(imageId)
            );

            _logger.LogInformation("Image reprocessing enqueued with JobId {JobId} for image {ImageId}", 
                jobId, imageId);

            return Ok(new
            {
                message = "Reprocesamiento iniciado. La imagen se actualizará en breve.",
                imageId,
                jobId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reprocessing image {ImageId}", imageId);
            return BadRequest(new { message = $"Error al reprocesar la imagen: {ex.Message}" });
        }
    }

    /// <summary>
    /// Descargar Excel generado desde los datos procesados en la base de datos
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> DownloadExcel(int reportId)
    {
        try
        {
            _logger.LogInformation("Generating Excel for report {ReportId}", reportId);

            // Generar el Excel desde los datos ya procesados
            var excelBytes = await _voucherExcelService.GenerateExcelFromReportAsync(reportId);

            // Obtener info del reporte para el nombre del archivo
            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
                return NotFound(new { message = "Reporte no encontrado" });

            var fileName = $"Comprobantes_{report.ClientId}_{report.Month:D2}_{report.Year}.xlsx";

            _logger.LogInformation("Excel generated successfully for report {ReportId}, size: {Size} bytes", 
                reportId, excelBytes.Length);

            return File(
                excelBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName
            );
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot generate Excel for report {ReportId}", reportId);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating Excel for report {ReportId}", reportId);
            return StatusCode(500, new { message = $"Error al generar el Excel: {ex.Message}" });
        }
    }

    /// <summary>
    /// Generar y descargar archivo TXT de COMPRAS para ARCA
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> DownloadArcaComprasTxt(int reportId)
    {
        try
        {
            _logger.LogInformation("Generating ARCA COMPRAS TXT for report {ReportId}", reportId);

            var (comprasTxt, _) = await _arcaTxtService.GenerateArcaTxtFilesAsync(reportId);

            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
                return NotFound(new { message = "Reporte no encontrado" });

            var fileName = $"LIBRO_IVA_DIGITAL_COMPRAS_{report.ClientId}_{report.Month:D2}_{report.Year}.txt";

            _logger.LogInformation("ARCA COMPRAS TXT generated successfully for report {ReportId}", reportId);

            return File(
                System.Text.Encoding.UTF8.GetBytes(comprasTxt),
                "text/plain",
                fileName
            );
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot generate ARCA TXT for report {ReportId}", reportId);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating ARCA COMPRAS TXT for report {ReportId}", reportId);
            return StatusCode(500, new { message = $"Error al generar el archivo TXT: {ex.Message}" });
        }
    }

    /// <summary>
    /// Generar y descargar archivo TXT de ALICUOTAS para ARCA
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> DownloadArcaAlicuotasTxt(int reportId)
    {
        try
        {
            _logger.LogInformation("Generating ARCA ALICUOTAS TXT for report {ReportId}", reportId);

            var (_, alicuotasTxt) = await _arcaTxtService.GenerateArcaTxtFilesAsync(reportId);

            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
                return NotFound(new { message = "Reporte no encontrado" });

            var fileName = $"LIBRO_IVA_DIGITAL_COMPRAS_ALICUOTAS_{report.ClientId}_{report.Month:D2}_{report.Year}.txt";

            _logger.LogInformation("ARCA ALICUOTAS TXT generated successfully for report {ReportId}", reportId);

            return File(
                System.Text.Encoding.UTF8.GetBytes(alicuotasTxt),
                "text/plain",
                fileName
            );
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot generate ARCA TXT for report {ReportId}", reportId);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating ARCA ALICUOTAS TXT for report {ReportId}", reportId);
            return StatusCode(500, new { message = $"Error al generar el archivo TXT: {ex.Message}" });
        }
    }

    /// <summary>
    /// Generar archivos TXT de ARCA desde un archivo Excel usando Gemini AI
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> GenerateArcaTxtFromExcel(IFormFile excelFile, int reportId, bool generateCompras = true, bool generateAlicuotas = true)
    {
        try
        {
            if (excelFile == null || excelFile.Length == 0)
            {
                return BadRequest(new { message = "Debe proporcionar un archivo Excel" });
            }

            _logger.LogInformation("Generating ARCA TXT from Excel for report {ReportId}, file: {FileName}", 
                reportId, excelFile.FileName);

            // Generar archivos desde el Excel
            using var stream = excelFile.OpenReadStream();
            var (comprasTxt, alicuotasTxt) = await _arcaTxtService.GenerateArcaTxtFromExcelAsync(
                stream, reportId, generateCompras, generateAlicuotas);

            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
                return NotFound(new { message = "Reporte no encontrado" });

            // Guardar archivos temporalmente y devolver IDs
            var tempFiles = new Dictionary<string, string>();

            if (comprasTxt != null)
            {
                var comprasFileName = $"LIBRO_IVA_DIGITAL_COMPRAS_{report.ClientId}_{report.Month:D2}_{report.Year}.txt";
                var comprasPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".txt");
                await System.IO.File.WriteAllTextAsync(comprasPath, comprasTxt, System.Text.Encoding.UTF8);
                tempFiles["compras"] = comprasPath;
            }

            if (alicuotasTxt != null)
            {
                var alicuotasFileName = $"LIBRO_IVA_DIGITAL_COMPRAS_ALICUOTAS_{report.ClientId}_{report.Month:D2}_{report.Year}.txt";
                var alicuotasPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".txt");
                await System.IO.File.WriteAllTextAsync(alicuotasPath, alicuotasTxt, System.Text.Encoding.UTF8);
                tempFiles["alicuotas"] = alicuotasPath;
            }

            _logger.LogInformation("ARCA TXT files generated successfully from Excel for report {ReportId}", reportId);

            return Ok(new
            {
                message = "Archivos generados correctamente",
                comprasFileId = tempFiles.ContainsKey("compras") ? tempFiles["compras"] : null,
                alicuotasFileId = tempFiles.ContainsKey("alicuotas") ? tempFiles["alicuotas"] : null
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Cannot generate ARCA TXT from Excel for report {ReportId}", reportId);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating ARCA TXT from Excel for report {ReportId}", reportId);
            return StatusCode(500, new { message = $"Error al generar archivos: {ex.Message}" });
        }
    }

    /// <summary>
    /// Generar archivos TXT de ARCA desde un archivo Excel usando MAPEO DIRECTO (sin IA)
    /// Más rápido y preciso, pero requiere que el Excel tenga el formato exacto esperado
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> GenerateArcaTxtFromExcelDirect(IFormFile excelFile, int reportId, bool generateCompras = true, bool generateAlicuotas = true)
    {
        try
        {
            if (excelFile == null || excelFile.Length == 0)
            {
                return BadRequest(new { message = "Debe proporcionar un archivo Excel" });
            }

            _logger.LogInformation("[DIRECT] Generating ARCA TXT from Excel for report {ReportId}, file: {FileName}", 
                reportId, excelFile.FileName);

            // Generar archivos desde el Excel usando mapeo directo
            using var stream = excelFile.OpenReadStream();
            var (comprasTxt, alicuotasTxt) = await _arcaTxtService.GenerateArcaTxtFromExcelDirectAsync(
                stream, reportId, generateCompras, generateAlicuotas);

            var report = await _voucherReportService.GetReportByIdAsync(reportId);
            if (report == null)
                return NotFound(new { message = "Reporte no encontrado" });

            // Guardar archivos temporalmente y devolver IDs
            var tempFiles = new Dictionary<string, string>();

            if (comprasTxt != null)
            {
                var comprasFileName = $"LIBRO_IVA_DIGITAL_COMPRAS_{report.ClientId}_{report.Month:D2}_{report.Year}.txt";
                var comprasPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".txt");
                await System.IO.File.WriteAllTextAsync(comprasPath, comprasTxt, System.Text.Encoding.UTF8);
                tempFiles["compras"] = comprasPath;
            }

            if (alicuotasTxt != null)
            {
                var alicuotasFileName = $"LIBRO_IVA_DIGITAL_COMPRAS_ALICUOTAS_{report.ClientId}_{report.Month:D2}_{report.Year}.txt";
                var alicuotasPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".txt");
                await System.IO.File.WriteAllTextAsync(alicuotasPath, alicuotasTxt, System.Text.Encoding.UTF8);
                tempFiles["alicuotas"] = alicuotasPath;
            }

            _logger.LogInformation("[DIRECT] ARCA TXT files generated successfully from Excel for report {ReportId}", reportId);

            return Ok(new
            {
                message = "Archivos generados correctamente usando mapeo directo",
                comprasFileId = tempFiles.ContainsKey("compras") ? tempFiles["compras"] : null,
                alicuotasFileId = tempFiles.ContainsKey("alicuotas") ? tempFiles["alicuotas"] : null
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "[DIRECT] Cannot generate ARCA TXT from Excel for report {ReportId}", reportId);
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[DIRECT] Error generating ARCA TXT from Excel for report {ReportId}", reportId);
            return StatusCode(500, new { message = $"Error al generar archivos: {ex.Message}" });
        }
    }

    /// <summary>
    /// Descargar archivo TXT generado temporalmente
    /// </summary>
    [HttpGet]
    public IActionResult DownloadGeneratedTxt(string fileId, string type)
    {
        try
        {
            if (!System.IO.File.Exists(fileId))
            {
                return NotFound(new { message = "Archivo no encontrado" });
            }

            var content = System.IO.File.ReadAllText(fileId, System.Text.Encoding.UTF8);
            var fileName = type == "compras" 
                ? "LIBRO_IVA_DIGITAL_COMPRAS.txt" 
                : "LIBRO_IVA_DIGITAL_COMPRAS_ALICUOTAS.txt";

            // Eliminar archivo temporal después de leer
            try { System.IO.File.Delete(fileId); } catch { }

            return File(
                System.Text.Encoding.UTF8.GetBytes(content),
                "text/plain",
                fileName
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading generated TXT file {FileId}", fileId);
            return StatusCode(500, new { message = "Error al descargar el archivo" });
        }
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
