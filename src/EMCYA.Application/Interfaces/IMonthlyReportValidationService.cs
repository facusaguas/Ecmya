using EMCYA.Application.DTOs;

namespace EMCYA.Application.Interfaces;

/// <summary>
/// Service for validating monthly reports by comparing Excel and PDF data
/// </summary>
public interface IMonthlyReportValidationService
{
    /// <summary>
    /// Validates a monthly report by comparing Excel values with PDF values
    /// </summary>
    /// <param name="reportId">The report ID to validate</param>
    /// <returns>Validation results with comparisons</returns>
    Task<MonthlyReportValidationDto> ValidateMonthlyReportAsync(int reportId);
}
