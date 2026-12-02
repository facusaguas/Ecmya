using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

/// <summary>
/// Service for processing Excel files and extracting data
/// </summary>
public interface IExcelProcessingService
{
    /// <summary>
    /// Extracts monthly report data from a "Proyeccion" Excel file
    /// Reads the "Informe" sheet and extracts values for F931, SP, SOIPA, UTHGRA, and AUTONOMOS
    /// </summary>
    /// <param name="filePath">Physical path to the Excel file</param>
    /// <param name="month">Month of the report (1-12)</param>
    /// <param name="year">Year of the report</param>
    /// <returns>Extracted data or null if extraction fails</returns>
    Task<MonthlyReportExcelDataDto?> ExtractMonthlyReportDataAsync(string filePath, int month, int year);

    /// <summary>
    /// Extracts tax report data from a "Proyeccion" Excel file
    /// Reads the "Resumen" sheet and extracts values for IVA, Ingresos Brutos (IIBB), and TEM
    /// </summary>
    /// <param name="filePath">Physical path to the Excel file</param>
    /// <param name="month">Month of the report (1-12)</param>
    /// <param name="year">Year of the report</param>
    /// <returns>Extracted data or null if extraction fails</returns>
    Task<TaxReportExcelDataDto?> ExtractTaxReportDataAsync(string filePath, int month, int year);

    /// <summary>
    /// Extracts TOTAL value from SOIPA Excel file
    /// Searches for cells containing "TOTAL" and extracts the adjacent numeric value
    /// </summary>
    /// <param name="filePath">Physical path to the SOIPA Excel file</param>
    /// <returns>Total value or null if extraction fails</returns>
    Task<decimal?> ExtractSOIPATotalAsync(string filePath);

    /// <summary>
    /// Extracts CUIL number from an Excel file
    /// Searches for common CUIL patterns (XX-XXXXXXXX-X) or cells labeled as "CUIL" or "C.U.I.L."
    /// </summary>
    /// <param name="filePath">Physical path to the Excel file</param>
    /// <returns>CUIL string or null if not found</returns>
    Task<string?> ExtractCuilFromExcelAsync(string filePath);

    /// <summary>
    /// Extracts period (month/year) from an Excel file
    /// Searches for date patterns, period cells, and header information
    /// </summary>
    /// <param name="filePath">Physical path to the Excel file</param>
    /// <returns>Tuple with (month, year) or null if not found</returns>
    Task<(int? month, int? year)?> ExtractPeriodFromExcelAsync(string filePath);
}
