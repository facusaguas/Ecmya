using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace EMCYA.Application.Services;

/// <summary>
/// Service for sending HTML emails with attachments
/// </summary>
public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;
    private readonly IConfiguration _configuration;
    private readonly AppDbContext _context;
    private readonly IReportFileService _fileService;

    public EmailService(
        ILogger<EmailService> logger,
        IConfiguration configuration,
        AppDbContext context,
        IReportFileService fileService)
    {
        _logger = logger;
        _configuration = configuration;
        _context = context;
        _fileService = fileService;
    }

    /// <summary>
    /// Generates HTML email preview for a monthly report
    /// </summary>
    public async Task<string> GenerateReportEmailPreviewAsync(int reportId)
    {
        try
        {
            var report = await _context.Reports
                .Include(r => r.Client)
                .FirstOrDefaultAsync(r => r.Id == reportId);

            if (report == null)
            {
                _logger.LogWarning("Report {ReportId} not found for email preview", reportId);
                return "<p>Error: Reporte no encontrado</p>";
            }

            // Generate appropriate HTML based on report type
            if (report.ReportType.Equals("Reporte Impuestos Mensual", StringComparison.OrdinalIgnoreCase))
            {
                return GenerateTaxEmailHtml(report);
            }
            else
            {
                return GenerateEmailHtml(report);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating email preview for report {ReportId}", reportId);
            return $"<p>Error: {ex.Message}</p>";
        }
    }

    /// <summary>
    /// Sends validation report email to client with attachments
    /// </summary>
    public async Task<(bool Success, string? ErrorMessage)> SendReportValidationEmailAsync(int reportId, List<string>? recipientEmails = null)
    {
        try
        {
            // Get report with client and files
            var report = await _context.Reports
                .Include(r => r.Client)
                .Include(r => r.Files)
                .FirstOrDefaultAsync(r => r.Id == reportId);

            if (report == null)
            {
                return (false, "Reporte no encontrado");
            }

            // Validar que haya al menos un email destinatario
            if (recipientEmails == null || recipientEmails.Count == 0)
            {
                return (false, "Debe especificar al menos un destinatario");
            }

            // Get SMTP configuration
            var smtpHost = _configuration["EmailSettings:SmtpHost"];
            var smtpPort = int.Parse(_configuration["EmailSettings:SmtpPort"] ?? "587");
            var smtpUsername = _configuration["EmailSettings:SmtpUsername"];
            var smtpPassword = _configuration["EmailSettings:SmtpPassword"];
            var fromEmail = _configuration["EmailSettings:FromEmail"];
            var fromName = _configuration["EmailSettings:FromName"] ?? "EMCYA - Estudio Contable";

            if (string.IsNullOrEmpty(smtpHost) || string.IsNullOrEmpty(smtpUsername) || 
                string.IsNullOrEmpty(smtpPassword) || string.IsNullOrEmpty(fromEmail))
            {
                return (false, "Configuración de email incompleta. Contacte al administrador.");
            }

            // Create email message
            using var message = new MailMessage();
            message.From = new MailAddress(fromEmail, fromName);
            
            // Agregar destinatarios desde la lista proporcionada
            // El primer email será el destinatario principal (TO)
            // Los demás irán en copia (CC)
            bool firstEmail = true;
            foreach (var email in recipientEmails)
            {
                if (!string.IsNullOrWhiteSpace(email) && IsValidEmail(email))
                {
                    if (firstEmail)
                    {
                        message.To.Add(new MailAddress(email));
                        _logger.LogInformation("Added TO: {Email} for report {ReportId}", email, reportId);
                        firstEmail = false;
                    }
                    else
                    {
                        message.CC.Add(new MailAddress(email));
                        _logger.LogInformation("Added CC: {Email} for report {ReportId}", email, reportId);
                    }
                }
            }
            
            // Validar que se haya agregado al menos un destinatario válido
            if (message.To.Count == 0)
            {
                return (false, "No se encontraron direcciones de email válidas");
            }
            
            var clientName = !string.IsNullOrEmpty(report.Client.Company) 
                ? report.Client.Company 
                : $"{report.Client.FirstName} {report.Client.LastName}";
            
            message.Subject = $"{clientName} - PREV {report.Month:D2}/{report.Year} ({clientName} - PREV {report.Month:D2}/{report.Year})";
            message.IsBodyHtml = true;
            
            // Use appropriate email template based on report type
            if (report.ReportType.Equals("Reporte Impuestos Mensual", StringComparison.OrdinalIgnoreCase))
            {
                message.Body = GenerateTaxEmailHtml(report);
            }
            else
            {
                message.Body = GenerateEmailHtml(report);
            }

            // Attach all files except "Proyeccion"
            var filesToAttach = report.Files
                .Where(f => !f.FileName.Contains("Proyeccion", StringComparison.OrdinalIgnoreCase))
                .ToList();

            _logger.LogInformation(
                "Attempting to attach {Count} files (excluding Proyeccion) to email for report {ReportId}",
                filesToAttach.Count, reportId);

            foreach (var file in filesToAttach)
            {
                // Get physical path using the file service
                var physicalPath = await _fileService.GetFilePhysicalPathAsync(file.Id);
                
                if (string.IsNullOrEmpty(physicalPath))
                {
                    _logger.LogWarning(
                        "Could not get physical path for file {FileId} ({FileName})", 
                        file.Id, file.FileName);
                    continue;
                }
                
                if (!File.Exists(physicalPath))
                {
                    _logger.LogWarning(
                        "File not found for attachment: {FilePath} (File: {FileName})", 
                        physicalPath, file.FileName);
                    continue;
                }
                
                var attachment = new Attachment(physicalPath);
                // Set the file name as it appears in the database
                attachment.Name = file.FileName;
                message.Attachments.Add(attachment);
                
                _logger.LogInformation(
                    "Successfully attached file: {FileName} from {FilePath}", 
                    file.FileName, physicalPath);
            }

            _logger.LogInformation(
                "Total attachments added to email: {Count}", 
                message.Attachments.Count);

            // Send email
            using var smtpClient = new SmtpClient(smtpHost, smtpPort);
            smtpClient.EnableSsl = true;
            smtpClient.UseDefaultCredentials = false;
            smtpClient.Credentials = new NetworkCredential(smtpUsername, smtpPassword);

            await smtpClient.SendMailAsync(message);

            _logger.LogInformation(
                "Email sent successfully to {ToCount} recipient(s) (CC: {CcCount}) for report {ReportId}", 
                message.To.Count, message.CC.Count, reportId);

            // Update report status to "Enviado" after successful email send
            report.Status = "Enviado";
            report.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Report {ReportId} status updated to 'Enviado' after email send",
                reportId);

            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending email for report {ReportId}", reportId);
            return (false, $"Error al enviar email: {ex.Message}");
        }
    }

    /// <summary>
    /// Validates email address format
    /// </summary>
    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Generates the HTML content for the email based on the report data
    /// Format matches the image: client name header, period, table with impuestos
    /// </summary>
    private string GenerateEmailHtml(Report report)
    {
        var clientName = !string.IsNullOrEmpty(report.Client.Company) 
            ? report.Client.Company 
            : $"{report.Client.FirstName} {report.Client.LastName}";

        var monthName = GetSpanishMonthName(report.Month).ToUpper();
        var periodText = $"PERÍODO FISCAL {monthName} {report.Year}";

        // Calculate total
        var total = (report.F931Value ?? 0) + 
                    (report.SPValue ?? 0) + 
                    (report.SOIPAValue ?? 0) + 
                    (report.UTHGRAValue ?? 0) + 
                    (report.AutonomosValue ?? 0);

        // Generate VTO dates (typically 10th of next month for most, 16th for UTHGRA, 5th for AUT)
        var nextMonth = report.Month == 12 ? 1 : report.Month + 1;
        var vtoYear = report.Month == 12 ? report.Year + 1 : report.Year;

        var f931Vto = new DateTime(vtoYear, nextMonth, 10).ToString("dd/MM/yyyy");
        var spVto = new DateTime(vtoYear, nextMonth, 10).ToString("dd/MM/yyyy");
        var soipaVto = new DateTime(vtoYear, nextMonth, 10).ToString("dd/MM/yyyy");
        var uthgraVto = new DateTime(vtoYear, nextMonth, 16).ToString("dd/MM/yyyy");
        var autVto = new DateTime(vtoYear, nextMonth, 5).ToString("dd/MM/yyyy");
        var informeDate = DateTime.Now.ToString("dd/MM/yyyy");

        var html = new StringBuilder();
        html.Append(@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {
            font-family: Arial, sans-serif;
            margin: 20px;
        }
        .report-container {
            max-width: 600px;
            margin: 0 auto;
            border: 2px solid #000;
            padding: 0;
        }
        .header {
            background-color: #fff;
            border-bottom: 2px solid #000;
            padding: 15px;
            text-align: center;
            font-weight: bold;
            font-size: 16px;
        }
        .period {
            background-color: #fff;
            border-bottom: 2px solid #000;
            padding: 12px;
            text-align: center;
            font-weight: bold;
            font-size: 14px;
        }
        table {
            width: 100%;
            border-collapse: collapse;
        }
        th {
            background-color: #fff;
            border-bottom: 2px solid #000;
            padding: 10px;
            text-align: center;
            font-weight: bold;
            text-decoration: underline;
        }
        td {
            padding: 10px;
            text-align: center;
            border-bottom: 1px solid #000;
        }
        td:first-child {
            text-align: center;
        }
        .total-row {
            border-top: 2px solid #000;
            font-weight: bold;
        }
        .footer {
            background-color: #fff;
            border-top: 2px solid #000;
            padding: 12px;
            text-align: center;
            font-weight: bold;
        }
    </style>
</head>
<body>
    <div class='report-container'>
        <div class='header'>");
        html.Append(clientName.ToUpper());
        html.Append(@"</div>
        <div class='period'>");
        html.Append(periodText);
        html.Append(@"</div>
        <table>
            <thead>
                <tr>
                    <th>IMPUESTO</th>
                    <th>IMPORTE</th>
                    <th>VTO</th>
                </tr>
            </thead>
            <tbody>");

        // F931 row
        if (report.F931Value.HasValue && report.F931Value.Value > 0)
        {
            html.Append($@"
                <tr>
                    <td>F931</td>
                    <td>$ {report.F931Value.Value:N2}</td>
                    <td>{f931Vto}</td>
                </tr>");
        }

        // SP row
        if (report.SPValue.HasValue && report.SPValue.Value > 0)
        {
            html.Append($@"
                <tr>
                    <td>SP</td>
                    <td>$ {report.SPValue.Value:N2}</td>
                    <td>{spVto}</td>
                </tr>");
        }

        // SOIPA row
        if (report.SOIPAValue.HasValue && report.SOIPAValue.Value > 0)
        {
            html.Append($@"
                <tr>
                    <td>SOIPA</td>
                    <td>$ {report.SOIPAValue.Value:N2}</td>
                    <td>{soipaVto}</td>
                </tr>");
        }

        // UTHGRA row
        if (report.UTHGRAValue.HasValue && report.UTHGRAValue.Value > 0)
        {
            html.Append($@"
                <tr>
                    <td>UTHGRA</td>
                    <td>$ {report.UTHGRAValue.Value:N2}</td>
                    <td>{uthgraVto}</td>
                </tr>");
        }

        // AUT row
        if (report.AutonomosValue.HasValue && report.AutonomosValue.Value > 0)
        {
            html.Append($@"
                <tr>
                    <td>AUT</td>
                    <td>$ {report.AutonomosValue.Value:N2}</td>
                    <td>{autVto}</td>
                </tr>");
        }

        // Total row
        html.Append($@"
                <tr class='total-row'>
                    <td colspan='4'>$ {total:N2}</td>
                    <td></td>
                </tr>");

        html.Append(@"
            </tbody>
        </table>
        <div class='footer'>Informe al&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;");
        html.Append(informeDate);
        html.Append(@"</div>
    </div>
</body>
</html>");

        return html.ToString();
    }

    /// <summary>
    /// Gets Spanish month name from month number
    /// </summary>
    private string GetSpanishMonthName(int month)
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
            _ => "Desconocido"
        };
    }

    /// <summary>
    /// Generates the HTML content for tax report emails
    /// Format: client name header, period, table with IVA, IIBB, and TEM
    /// </summary>
    private string GenerateTaxEmailHtml(Report report)
    {
        var clientName = !string.IsNullOrEmpty(report.Client.Company) 
            ? report.Client.Company 
            : $"{report.Client.FirstName} {report.Client.LastName}";

        var monthName = GetSpanishMonthName(report.Month).ToUpper();
        var periodText = $"PERÍODO FISCAL {monthName} {report.Year}";

        // Log the values for debugging
        _logger.LogInformation(
            "Generating tax email for report {ReportId} - IVA: {IVA}, IIBB: {IIBB}, TEM: {TEM}",
            report.Id, report.IvaValue, report.IibbValue, report.TemValue);

        // Calculate total
        var total = (report.IvaValue ?? 0) + 
                    (report.IibbValue ?? 0) + 
                    (report.TemValue ?? 0);

        // Generate VTO dates (typically 20th of next month for IVA, 15th for IIBB, 10th for TEM)
        var nextMonth = report.Month == 12 ? 1 : report.Month + 1;
        var vtoYear = report.Month == 12 ? report.Year + 1 : report.Year;

        var ivaVto = new DateTime(vtoYear, nextMonth, 20).ToString("dd/MM/yyyy");
        var iibbVto = new DateTime(vtoYear, nextMonth, 15).ToString("dd/MM/yyyy");
        var temVto = new DateTime(vtoYear, nextMonth, 10).ToString("dd/MM/yyyy");
        var informeDate = DateTime.Now.ToString("dd/MM/yyyy");

        var html = new StringBuilder();
        html.Append(@"
<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <style>
        body {
            font-family: Arial, sans-serif;
            margin: 20px;
        }
        .report-container {
            max-width: 600px;
            margin: 0 auto;
            border: 2px solid #000;
            padding: 0;
        }
        .header {
            background-color: #fff;
            border-bottom: 2px solid #000;
            padding: 15px;
            text-align: center;
            font-weight: bold;
            font-size: 16px;
        }
        .period {
            background-color: #fff;
            border-bottom: 2px solid #000;
            padding: 12px;
            text-align: center;
            font-weight: bold;
            font-size: 14px;
        }
        table {
            width: 100%;
            border-collapse: collapse;
        }
        th {
            background-color: #fff;
            border-bottom: 2px solid #000;
            padding: 10px;
            text-align: center;
            font-weight: bold;
            text-decoration: underline;
        }
        td {
            padding: 10px;
            text-align: center;
            border-bottom: 1px solid #000;
        }
        td:first-child {
            text-align: center;
        }
        .total-row {
            border-top: 2px solid #000;
            font-weight: bold;
        }
        .footer {
            background-color: #fff;
            border-top: 2px solid #000;
            padding: 12px;
            text-align: center;
            font-weight: bold;
        }
    </style>
</head>
<body>
    <div class='report-container'>
        <div class='header'>");
        html.Append(clientName.ToUpper());
        html.Append(@"</div>
        <div class='period'>");
        html.Append(periodText);
        html.Append(@"</div>
        <table>
            <thead>
                <tr>
                    <th>IMPUESTO</th>
                    <th>IMPORTE</th>
                    <th>VTO</th>
                </tr>
            </thead>
            <tbody>");

        // IVA row
        if (report.IvaValue.HasValue && report.IvaValue.Value > 0)
        {
            html.Append($@"
                <tr>
                    <td>IVA</td>
                    <td>$ {report.IvaValue.Value:N2}</td>
                    <td>{ivaVto}</td>
                </tr>");
        }

        // Ingresos Brutos row
        if (report.IibbValue.HasValue && report.IibbValue.Value > 0)
        {
            html.Append($@"
                <tr>
                    <td>INGRESOS BRUTOS</td>
                    <td>$ {report.IibbValue.Value:N2}</td>
                    <td>{iibbVto}</td>
                </tr>");
        }

        // TEM row
        if (report.TemValue.HasValue && report.TemValue.Value > 0)
        {
            html.Append($@"
                <tr>
                    <td>TEM</td>
                    <td>$ {report.TemValue.Value:N2}</td>
                    <td>{temVto}</td>
                </tr>");
        }

        // Total row
        html.Append($@"
                <tr class='total-row'>
                    <td colspan='1'>TOTAL</td>
                    <td>$ {total:N2}</td>
                </tr>");

        html.Append(@"
            </tbody>
        </table>
        <div class='footer'>Informe al&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;");
        html.Append(informeDate);
        html.Append(@"</div>
    </div>
</body>
</html>");

        return html.ToString();
    }
}
