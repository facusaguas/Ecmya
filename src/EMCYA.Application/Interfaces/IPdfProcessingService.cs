using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

/// <summary>
/// Service for processing PDF files and extracting data for monthly reports
/// </summary>
public interface IPdfProcessingService
{
    /// <summary>
    /// Extracts data from F931 PDF document
    /// Sums all values under section "VIII - MONTOS QUE SE INGRESAN"
    /// </summary>
    Task<decimal?> ExtractF931TotalAsync(string filePath);

    /// <summary>
    /// Extracts data from SP PDF document
    /// </summary>
    Task<decimal?> ExtractSPTotalAsync(string filePath);

    /// <summary>
    /// Extracts data from SOIPA PDF document
    /// </summary>
    Task<decimal?> ExtractSOIPATotalAsync(string filePath);

    /// <summary>
    /// Extracts data from UTHGRA PDF document
    /// </summary>
    Task<decimal?> ExtractUTHGRATotalAsync(string filePath);

    /// <summary>
    /// Extracts UTHGRA total from multiple PDF files and sums them
    /// UTHGRA requires processing 3 separate PDF files
    /// </summary>
    Task<decimal?> ExtractUTHGRATotalFromMultipleFilesAsync(List<string> filePaths);

    /// <summary>
    /// Extracts data from AUTONOMOS PDF document
    /// </summary>
    Task<decimal?> ExtractAutonomosTotalAsync(string filePath);

    /// <summary>
    /// Extracts all PDF data for a monthly report
    /// </summary>
    Task<MonthlyReportPdfDataDto> ExtractMonthlyReportPdfDataAsync(
        string? f931Path, 
        string? spPath, 
        string? soipaPath, 
        string? uthgraPath, 
        string? autonomosPath);

    /// <summary>
    /// Extracts CUIL number from a PDF document
    /// Searches for common CUIL patterns (XX-XXXXXXXX-X)
    /// </summary>
    Task<string?> ExtractCuilFromPdfAsync(string filePath);

    /// <summary>
    /// Extracts period (month/year) from a PDF document
    /// Searches for date patterns and period indicators
    /// </summary>
    /// <returns>Tuple with (month, year) or null if not found</returns>
    Task<(int? month, int? year)?> ExtractPeriodFromPdfAsync(string filePath);
}
