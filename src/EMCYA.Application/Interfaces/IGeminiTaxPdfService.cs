using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

/// <summary>
/// Service for processing tax PDFs using Google Gemini AI
/// </summary>
public interface IGeminiTaxPdfService
{
    /// <summary>
    /// Extracts IVA amount from DJ-IVA PDF using Gemini AI
    /// </summary>
    Task<decimal?> ExtractIvaFromPdfAsync(string pdfPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts IIBB amount from DJ-IIBB PDF using Gemini AI
    /// </summary>
    Task<decimal?> ExtractIibbFromPdfAsync(string pdfPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Extracts TEM amount from TEM-Boleta PDF using Gemini AI
    /// </summary>
    Task<decimal?> ExtractTemFromPdfAsync(string pdfPath, CancellationToken cancellationToken = default);
}
