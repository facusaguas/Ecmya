using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EMCYA.Application.Services;

/// <summary>
/// Service for validating tax reports by comparing Excel and PDF data
/// Unlike monthly reports, this service does NOT validate period or CUIL
/// Uses Gemini AI to extract amounts from tax PDFs
/// </summary>
public class TaxReportValidationService : ITaxReportValidationService
{
    private readonly AppDbContext _db;
    private readonly IReportFileService _fileService;
    private readonly IPdfProcessingService _pdfService;
    private readonly IGeminiTaxPdfService _geminiTaxService;
    private readonly ILogger<TaxReportValidationService> _logger;

    // Tolerance for decimal comparison (compare only integer parts)
    private const decimal ComparisonTolerance = 1.0m;

    public TaxReportValidationService(
        AppDbContext db,
        IReportFileService fileService,
        IPdfProcessingService pdfService,
        IGeminiTaxPdfService geminiTaxService,
        ILogger<TaxReportValidationService> logger)
    {
        _db = db;
        _fileService = fileService;
        _pdfService = pdfService;
        _geminiTaxService = geminiTaxService;
        _logger = logger;
    }

    public async Task<TaxReportValidationDto> ValidateTaxReportAsync(int reportId)
    {
        _logger.LogInformation("Starting validation for tax report ID: {ReportId}", reportId);

        var result = new TaxReportValidationDto
        {
            ReportId = reportId
        };

        try
        {
            // Load report with files
            var report = await _db.Set<Report>()
                .Include(r => r.Files)
                .FirstOrDefaultAsync(r => r.Id == reportId);

            if (report == null)
            {
                _logger.LogWarning("Report not found: {ReportId}", reportId);
                return result;
            }

            if (!report.ReportType.Equals("Reporte Impuestos Mensual", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Report {ReportId} is not a tax report", reportId);
                return result;
            }

            // Find tax PDF files
            var filesPaths = await GetTaxReportFilesAsync(report);

            // Extract totals from PDFs
            var pdfData = await ExtractTaxPdfDataAsync(filesPaths);

            // Compare IVA (only if value exists in report)
            if (report.IvaValue.HasValue && report.IvaValue.Value > 0)
            {
                result.Comparisons.Add(CompareValues(
                    "IVA (DJ-IVA)",
                    report.IvaValue,
                    pdfData.IvaTotal,
                    filesPaths.DjIvaPath != null
                ));
            }
            else
            {
                _logger.LogInformation("Skipping IVA validation - value is null or zero in report");
            }

            // Compare IIBB (only if value exists in report)
            if (report.IibbValue.HasValue && report.IibbValue.Value > 0)
            {
                result.Comparisons.Add(CompareValues(
                    "Ingresos Brutos (DJ-IIBB)",
                    report.IibbValue,
                    pdfData.IibbTotal,
                    filesPaths.DjIibbPath != null
                ));
            }
            else
            {
                _logger.LogInformation("Skipping IIBB validation - value is null or zero in report");
            }

            // Compare TEM (only if value exists in report)
            if (report.TemValue.HasValue && report.TemValue.Value > 0)
            {
                result.Comparisons.Add(CompareValues(
                    "TEM (TEM-Boleta)",
                    report.TemValue,
                    pdfData.TemTotal,
                    filesPaths.TemBoletaPath != null
                ));
            }
            else
            {
                _logger.LogInformation("Skipping TEM validation - value is null or zero in report");
            }

            // Calculate summary
            result.TotalCount = result.Comparisons.Count;
            result.MatchCount = result.Comparisons.Count(c => c.Status == "Match");
            result.AllMatch = result.MatchCount == result.TotalCount;

            _logger.LogInformation(
                "Validation completed for tax report {ReportId}. Matches: {MatchCount}/{TotalCount}",
                reportId, result.MatchCount, result.TotalCount);

            // Update report status to "Validado" if all validations pass
            if (result.AllMatch && result.TotalCount > 0)
            {
                report.Status = "Validado";
                report.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                
                _logger.LogInformation(
                    "Report {ReportId} status updated to 'Validado' after successful validation",
                    reportId);
            }
            else
            {
                report.Status = "Fallido";
                report.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();

                _logger.LogInformation(
                    "Report {ReportId} status updated to 'Fallido' after unsuccessful validation",
                    reportId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating tax report {ReportId}", reportId);
        }

        return result;
    }

    private TaxReportComparisonDto CompareValues(
        string documentName,
        decimal? excelValue,
        decimal? extractedValue,
        bool fileExists)
    {
        var comparison = new TaxReportComparisonDto
        {
            DocumentName = documentName,
            ExcelValue = excelValue,
            PdfValue = extractedValue
        };

        // Check if file exists
        if (!fileExists)
        {
            comparison.Status = "Missing";
            comparison.IsMatch = false;
            _logger.LogWarning("File missing for {DocumentName}", documentName);
            return comparison;
        }

        // Check if we have both values
        if (!excelValue.HasValue || !extractedValue.HasValue)
        {
            comparison.Status = "Missing";
            comparison.IsMatch = false;
            _logger.LogWarning(
                "Missing values for {DocumentName} - Excel: {Excel}, Extracted: {Extracted}",
                documentName, excelValue, extractedValue);
            return comparison;
        }

        // Compare integer parts only (as per requirement)
        var excelInt = Math.Floor(excelValue.Value);
        var extractedInt = Math.Floor(extractedValue.Value);
        
        comparison.Difference = excelValue.Value - extractedValue.Value;
        comparison.IsMatch = excelInt == extractedInt;
        comparison.Status = comparison.IsMatch ? "Match" : "Mismatch";

        if (comparison.IsMatch)
        {
            _logger.LogInformation(
                "{DocumentName} values match - Excel: {Excel}, PDF: {Pdf}",
                documentName, excelValue.Value, extractedValue.Value);
        }
        else
        {
            _logger.LogWarning(
                "{DocumentName} values mismatch - Excel: {Excel}, PDF: {Pdf}, Difference: {Diff}",
                documentName, excelValue.Value, extractedValue.Value, comparison.Difference);
        }

        return comparison;
    }

    /// <summary>
    /// Gets file paths for tax report validation
    /// Looks for: DJ-IVA, DJ-IIBB, TEM-Boleta
    /// </summary>
    private async Task<TaxReportFilePaths> GetTaxReportFilesAsync(Report report)
    {
        var paths = new TaxReportFilePaths();

        foreach (var file in report.Files)
        {
            var physicalPath = await _fileService.GetFilePhysicalPathAsync(file.Id);
            if (string.IsNullOrEmpty(physicalPath) || !File.Exists(physicalPath))
            {
                _logger.LogWarning("File not found: {FileName} (ID: {FileId})", file.FileName, file.Id);
                continue;
            }

            var fileName = file.FileName.ToUpper();

            // Match DJ-IVA
            if (fileName.StartsWith("DJ-IVA") || fileName.Contains("DJ-IVA"))
            {
                paths.DjIvaPath = physicalPath;
                _logger.LogInformation("Found DJ-IVA file: {FileName}", file.FileName);
            }
            // Match DJ-IIBB
            else if (fileName.StartsWith("DJ-IIBB") || fileName.Contains("DJ-IIBB") || 
                     fileName.Contains("INGRESOS") && fileName.Contains("BRUTOS"))
            {
                paths.DjIibbPath = physicalPath;
                _logger.LogInformation("Found DJ-IIBB file: {FileName}", file.FileName);
            }
            // Match TEM-Boleta
            else if (fileName.StartsWith("TEM-BOLETA") || fileName.Contains("TEM-BOLETA") ||
                     fileName.StartsWith("TEM") && fileName.Contains("BOLETA"))
            {
                paths.TemBoletaPath = physicalPath;
                _logger.LogInformation("Found TEM-Boleta file: {FileName}", file.FileName);
            }
        }

        return paths;
    }

    /// <summary>
    /// Extracts totals from tax PDF files using Gemini AI
    /// </summary>
    private async Task<TaxReportPdfDataDto> ExtractTaxPdfDataAsync(TaxReportFilePaths paths)
    {
        var result = new TaxReportPdfDataDto();

        // Extract IVA total from DJ-IVA PDF using Gemini
        if (!string.IsNullOrEmpty(paths.DjIvaPath))
        {
            try
            {
                _logger.LogInformation("Extracting IVA total using Gemini AI from: {Path}", paths.DjIvaPath);
                result.IvaTotal = await _geminiTaxService.ExtractIvaFromPdfAsync(paths.DjIvaPath);
                _logger.LogInformation("Gemini extracted IVA total: {Total}", result.IvaTotal);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting IVA total from {Path}", paths.DjIvaPath);
            }
        }

        // Extract IIBB total from DJ-IIBB PDF using Gemini
        if (!string.IsNullOrEmpty(paths.DjIibbPath))
        {
            try
            {
                _logger.LogInformation("Extracting IIBB total using Gemini AI from: {Path}", paths.DjIibbPath);
                result.IibbTotal = await _geminiTaxService.ExtractIibbFromPdfAsync(paths.DjIibbPath);
                _logger.LogInformation("Gemini extracted IIBB total: {Total}", result.IibbTotal);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting IIBB total from {Path}", paths.DjIibbPath);
            }
        }

        // Extract TEM total from TEM-Boleta PDF using Gemini
        if (!string.IsNullOrEmpty(paths.TemBoletaPath))
        {
            try
            {
                _logger.LogInformation("Extracting TEM total using Gemini AI from: {Path}", paths.TemBoletaPath);
                result.TemTotal = await _geminiTaxService.ExtractTemFromPdfAsync(paths.TemBoletaPath);
                _logger.LogInformation("Gemini extracted TEM total: {Total}", result.TemTotal);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting TEM total from {Path}", paths.TemBoletaPath);
            }
        }

        return result;
    }
}

/// <summary>
/// Helper class to store file paths for tax report validation
/// </summary>
internal class TaxReportFilePaths
{
    public string? DjIvaPath { get; set; }
    public string? DjIibbPath { get; set; }
    public string? TemBoletaPath { get; set; }
}
