using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

/// <summary>
/// Service for validating tax reports by comparing Excel and PDF data
/// Does NOT validate period or CUIL - only validates amounts
/// </summary>
public interface ITaxReportValidationService
{
    /// <summary>
    /// Validates a tax report by comparing Excel values with PDF values
    /// - IVA from Excel must match DJ-IVA PDF
    /// - IIBB from Excel must match DJ-IIBB PDF  
    /// - TEM from Excel must match TEM-Boleta PDF
    /// </summary>
    /// <param name="reportId">ID of the report to validate</param>
    /// <returns>Validation result with comparisons</returns>
    Task<TaxReportValidationDto> ValidateTaxReportAsync(int reportId);
}
