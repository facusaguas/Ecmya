using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EMCYA.Web.Controllers;

[Authorize]
public class ImpuestosController : Controller
{
    private readonly IClientService _clientService;
    private readonly IReportService _reportService;
    private readonly ITaxReportValidationService _validationService;
    private readonly IClientEmailService _clientEmailService;

    public ImpuestosController(
        IClientService clientService, 
        IReportService reportService,
        ITaxReportValidationService validationService,
        IClientEmailService clientEmailService)
    {
        _clientService = clientService;
        _reportService = reportService;
        _validationService = validationService;
        _clientEmailService = clientEmailService;
    }

    // Vista principal de reportes de impuestos
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Reportes de Impuestos";
        ViewData["ActiveMenu"] = "Impuestos";
        
        var clients = await _clientService.GetAllAsync();
        return View(clients);
    }

    // Endpoint para obtener reportes por cliente (filtrado por tipo "Reporte Impuestos Mensual")
    [HttpGet]
    public async Task<IActionResult> GetReportesByCliente(int clienteId, int? mes, int? anio)
    {
        var reportes = await _reportService.GetReportsByClientAsync(clienteId, mes, anio, "Reporte Impuestos Mensual");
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

    // Endpoint para crear un nuevo reporte de impuestos
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReporte([FromForm] ReportFormDto dto, List<IFormFile>? Files)
    {
        // Force report type to "Reporte Impuestos Mensual"
        dto.ReportType = "Reporte Impuestos Mensual";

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
        
        return Ok(new { message = "Reporte de impuestos creado exitosamente", reportId });
    }

    // Endpoint para actualizar un reporte de impuestos
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateReporte([FromForm] ReportFormDto dto, List<IFormFile>? Files)
    {
        // Force report type to "Reporte Impuestos Mensual"
        dto.ReportType = "Reporte Impuestos Mensual";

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
        
        return Ok(new { message = "Reporte de impuestos actualizado exitosamente" });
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

    // Endpoint para validar reporte de impuestos (comparar Excel vs PDFs)
    // NO valida período ni CUIL, solo montos
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ValidateTaxReport(int reportId)
    {
        try
        {
            var validation = await _validationService.ValidateTaxReportAsync(reportId);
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
}
