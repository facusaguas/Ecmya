using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;

namespace EMCYA.Web.Controllers;

[Authorize]
public class SalariosController : Controller
{
    private readonly IClientService _clientService;
    private readonly IReportService _reportService;
    private readonly IMonthlyReportValidationService _validationService;
    private readonly IClientEmailService _clientEmailService;

    public SalariosController(
        IClientService clientService, 
        IReportService reportService,
        IMonthlyReportValidationService validationService,
        IClientEmailService clientEmailService)
    {
        _clientService = clientService;
        _reportService = reportService;
        _validationService = validationService;
        _clientEmailService = clientEmailService;
    }

    // Vista principal de reportes
    public async Task<IActionResult> Reportes()
    {
        ViewData["Title"] = "Reportes de Sueldos";
        ViewData["ActiveMenu"] = "Salarios";
        
        var clients = await _clientService.GetAllAsync();
        return View(clients);
    }

    // Endpoint para obtener reportes por cliente
    [HttpGet]
    public async Task<IActionResult> GetReportesByCliente(int clienteId, int? mes, int? anio, string? tipoReporte)
    {
        var reportes = await _reportService.GetReportsByClientAsync(clienteId, mes, anio, tipoReporte);
        return Json(reportes);
    }

    // Endpoint para obtener detalle de un reporte
    [HttpGet]
    public async Task<IActionResult> GetReporteDetalle(int id)
    {
        var reporte = await _reportService.GetReportByIdAsync(id);
        if (reporte is null) return NotFound();
        return Json(reporte);
    }

    // Endpoint para crear un nuevo reporte
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReporte([FromForm] ReportFormDto dto, List<IFormFile>? Files)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            return BadRequest(new { message = string.Join(". ", errors) });
        }

        var (success, error, reportId) = await _reportService.CreateAsync(dto, Files);
        if (!success) 
            return BadRequest(new { message = error });
        
        return Ok(new { message = "Reporte creado exitosamente", reportId });
    }

    // Endpoint para actualizar un reporte
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateReporte([FromForm] ReportFormDto dto, List<IFormFile>? Files)
    {
        if (!ModelState.IsValid)
        {
            var errors = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();
            return BadRequest(new { message = string.Join(". ", errors) });
        }

        var (success, error) = await _reportService.UpdateAsync(dto, Files);
        if (!success) 
            return BadRequest(new { message = error });
        
        return Ok(new { message = "Reporte actualizado exitosamente" });
    }

    // Endpoint para eliminar un reporte
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReporte(int id)
    {
        var (success, error) = await _reportService.DeleteAsync(id);
        if (!success) 
            return BadRequest(new { message = error ?? "Error al eliminar el reporte" });
        
        return Ok(new { message = "Reporte eliminado exitosamente" });
    }

    // Endpoint para obtener tipos de reporte
    [HttpGet]
    public async Task<IActionResult> GetTiposReporte()
    {
        var tipos = await _reportService.GetReportTypesAsync();
        return Json(tipos);
    }

    // Endpoint para validar reporte mensual (comparar Excel vs PDFs)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ValidateMonthlyReport(int reportId)
    {
        try
        {
            var validation = await _validationService.ValidateMonthlyReportAsync(reportId);
            return Ok(validation);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"Error al validar el reporte: {ex.Message}" });
        }
    }

    // Endpoint para obtener preview del email de validación
    [HttpGet]
    public async Task<IActionResult> GetEmailPreview(int reportId)
    {
        try
        {
            var emailService = HttpContext.RequestServices.GetRequiredService<IEmailService>();
            var htmlContent = await emailService.GenerateReportEmailPreviewAsync(reportId);
            return Content(htmlContent, "text/html");
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"Error al generar preview del email: {ex.Message}" });
        }
    }

    // Endpoint para obtener emails del cliente asociados a un reporte
    [HttpGet]
    public async Task<IActionResult> GetClientEmailsForReport(int reportId)
    {
        try
        {
            var report = await _reportService.GetReportByIdAsync(reportId);
            if (report == null)
            {
                return NotFound(new { message = "Reporte no encontrado" });
            }

            // Obtener el cliente para acceder al email principal
            var client = await _clientService.GetByIdAsync(report.ClientId);
            
            // Obtener emails relacionados del cliente
            var emails = await _clientEmailService.GetByClientAsync(report.ClientId);
            
            // Construir el nombre completo del cliente
            string? primaryName = null;
            if (client != null)
            {
                primaryName = !string.IsNullOrWhiteSpace(client.Company) 
                    ? client.Company 
                    : $"{client.FirstName} {client.LastName}".Trim();
            }
            
            return Ok(new { 
                primaryEmail = client?.Email,
                primaryName = primaryName,
                emails 
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"Error al obtener emails: {ex.Message}" });
        }
    }

    // Endpoint para enviar email de validación al cliente
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendValidationEmail([FromBody] SendEmailRequest request)
    {
        try
        {
            var emailService = HttpContext.RequestServices.GetRequiredService<IEmailService>();
            var (success, errorMessage) = await emailService.SendReportValidationEmailAsync(
                request.ReportId, 
                request.RecipientEmails ?? new List<string>()
            );
            
            if (!success)
            {
                return BadRequest(new { message = errorMessage ?? "Error al enviar el email" });
            }
            
            return Ok(new { message = "Email enviado exitosamente al cliente" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = $"Error al enviar el email: {ex.Message}" });
        }
    }

    // DTO para la solicitud de envío de email
    public class SendEmailRequest
    {
        public int ReportId { get; set; }
        public List<string>? RecipientEmails { get; set; }
    }

    // Endpoint para descargar un archivo
    [HttpGet]
    public async Task<IActionResult> DownloadFile(int fileId)
    {
        var fileService = HttpContext.RequestServices.GetRequiredService<IReportFileService>();
        var physicalPath = await fileService.GetFilePhysicalPathAsync(fileId);
        
        if (physicalPath == null || !System.IO.File.Exists(physicalPath))
            return NotFound("File not found");

        // Obtener el registro de la BD para el nombre original
        var reportFile = await _reportService.GetReportFileByIdAsync(fileId);
        if (reportFile == null)
            return NotFound("File record not found");

        var fileName = reportFile.FileName;
        var contentType = GetContentType(Path.GetExtension(physicalPath));

        return PhysicalFile(physicalPath, contentType, fileName);
    }

    // Endpoint para eliminar un archivo individual
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFile(int fileId)
    {
        var fileService = HttpContext.RequestServices.GetRequiredService<IReportFileService>();
        var (success, error) = await fileService.DeleteFileAsync(fileId);
        
        if (!success)
            return BadRequest(new { message = error ?? "Error al eliminar el archivo" });
        
        return Ok(new { message = "Archivo eliminado exitosamente" });
    }

    private static string GetContentType(string extension)
    {
        return extension.ToLower() switch
        {
            ".pdf" => "application/pdf",
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".xls" => "application/vnd.ms-excel",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            ".doc" => "application/msword",
            ".txt" => "text/plain",
            ".csv" => "text/csv",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            _ => "application/octet-stream"
        };
    }

    // Endpoint de diagnóstico para verificar configuración de archivos
    [HttpGet]
    public IActionResult DiagnosticoArchivos()
    {
        var env = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var uploadsPath = Path.Combine(env.WebRootPath, "uploads", "reports");
        
        var diagnostico = new
        {
            WebRootPath = env.WebRootPath,
            WebRootPathExists = Directory.Exists(env.WebRootPath),
            UploadsPath = uploadsPath,
            UploadsPathExists = Directory.Exists(uploadsPath),
            CanWrite = TestWritePermissions(uploadsPath)
        };
        
        return Json(diagnostico);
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
