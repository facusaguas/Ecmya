using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

/// <summary>
/// Service for processing monthly salary report PDFs using Google Gemini AI
/// Validates CUIT and period (month/year) in PDF documents by sending the image
/// </summary>
public interface IGeminiMonthlyPdfService
{
    /// <summary>
    /// Validates both CUIT and period in a PDF document by sending the image to Gemini
    /// Returns validation result for both CUIT and period in a single call
    /// </summary>
    /// <param name="pdfPath">Path to the PDF file</param>
    /// <param name="expectedCuit">Expected CUIT to validate (format: XX-XXXXXXXX-X)</param>
    /// <param name="expectedMonth">Expected month (1-12)</param>
    /// <param name="expectedYear">Expected year (e.g., 2024)</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Validation result with both CUIT and period validation</returns>
    Task<PdfValidationResultDto> ValidatePdfDocumentAsync(
        string pdfPath,
        string expectedCuit,
        int expectedMonth,
        int expectedYear,
        CancellationToken cancellationToken = default);
}
