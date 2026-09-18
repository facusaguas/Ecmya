namespace EMCYA.Application.Interfaces;

/// <summary>
/// Service for sending emails with HTML templates and attachments
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Generates HTML email preview for a monthly report
    /// </summary>
    /// <param name="reportId">Report ID</param>
    /// <returns>HTML string of the email content</returns>
    Task<string> GenerateReportEmailPreviewAsync(int reportId);

    /// <summary>
    /// Sends validation report email to specified recipients with attachments
    /// </summary>
    /// <param name="reportId">Report ID</param>
    /// <param name="recipientEmails">List of recipient email addresses (first one becomes TO, rest become CC)</param>
    /// <returns>Success status and error message if any</returns>
    Task<(bool Success, string? ErrorMessage)> SendReportValidationEmailAsync(int reportId, List<string>? recipientEmails = null);
}
