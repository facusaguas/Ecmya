using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EMCYA.Application.Services;

/// <summary>
/// Service for validating monthly reports by comparing Excel and PDF data
/// </summary>
public class MonthlyReportValidationService : IMonthlyReportValidationService
{
    private readonly AppDbContext _db;
    private readonly IReportFileService _fileService;
    private readonly IPdfProcessingService _pdfService;
    private readonly IExcelProcessingService _excelService;
    private readonly ILogger<MonthlyReportValidationService> _logger;

    // Tolerance for decimal comparison (compare only integer parts)
    private const decimal ComparisonTolerance = 1.0m;

    public MonthlyReportValidationService(
        AppDbContext db,
        IReportFileService fileService,
        IPdfProcessingService pdfService,
        IExcelProcessingService excelService,
        ILogger<MonthlyReportValidationService> logger)
    {
        _db = db;
        _fileService = fileService;
        _pdfService = pdfService;
        _excelService = excelService;
        _logger = logger;
    }

    public async Task<MonthlyReportValidationDto> ValidateMonthlyReportAsync(int reportId)
    {
        _logger.LogInformation("Starting validation for monthly report ID: {ReportId}", reportId);

        var result = new MonthlyReportValidationDto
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

            if (!report.ReportType.Equals("MONTHLY", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Report {ReportId} is not a MONTHLY report", reportId);
                return result;
            }

            // Find PDF and Excel files
            var filesPaths = await GetReportFilesAsync(report);

            // Extract SOIPA from Excel file
            decimal? soipaTotal = null;
            if (!string.IsNullOrEmpty(filesPaths.SOIPAExcelPath))
            {
                soipaTotal = await _excelService.ExtractSOIPATotalAsync(filesPaths.SOIPAExcelPath);
            }

            // Extract UTHGRA from multiple PDFs
            decimal? uthgraTotal = null;
            if (filesPaths.UTHGRAPaths != null && filesPaths.UTHGRAPaths.Count > 0)
            {
                uthgraTotal = await _pdfService.ExtractUTHGRATotalFromMultipleFilesAsync(filesPaths.UTHGRAPaths);
            }

            // Extract other PDF data
            var pdfData = await _pdfService.ExtractMonthlyReportPdfDataAsync(
                filesPaths.F931Path,
                filesPaths.SPPath,
                null, // SOIPA se procesa como Excel
                null, // UTHGRA se procesa por separado con múltiples archivos
                filesPaths.AutonomosPath
            );

            // Override with Excel/multi-file extracted values
            pdfData.SOIPATotal = soipaTotal;
            pdfData.UTHGRATotal = uthgraTotal;

            // Compare F931 (only if value exists in report)
            if (report.F931Value.HasValue && report.F931Value.Value > 0)
            {
                result.Comparisons.Add(CompareValues(
                    "F931",
                    report.F931Value,
                    pdfData.F931Total,
                    filesPaths.F931Path != null
                ));
            }
            else
            {
                _logger.LogInformation("Skipping F931 validation - value is null or zero in report");
            }

            // Compare SP (only if value exists in report)
            if (report.SPValue.HasValue && report.SPValue.Value > 0)
            {
                result.Comparisons.Add(CompareValues(
                    "SP",
                    report.SPValue,
                    pdfData.SPTotal,
                    filesPaths.SPPath != null
                ));
            }
            else
            {
                _logger.LogInformation("Skipping SP validation - value is null or zero in report");
            }

            // Compare SOIPA (only if value exists in report)
            if (report.SOIPAValue.HasValue && report.SOIPAValue.Value > 0)
            {
                result.Comparisons.Add(CompareValues(
                    "SOIPA",
                    report.SOIPAValue,
                    pdfData.SOIPATotal,
                    filesPaths.SOIPAExcelPath != null
                ));
            }
            else
            {
                _logger.LogInformation("Skipping SOIPA validation - value is null or zero in report");
            }

            // Compare UTHGRA (only if value exists in report)
            if (report.UTHGRAValue.HasValue && report.UTHGRAValue.Value > 0)
            {
                result.Comparisons.Add(CompareValues(
                    "UTHGRA",
                    report.UTHGRAValue,
                    pdfData.UTHGRATotal,
                    filesPaths.UTHGRAPaths != null && filesPaths.UTHGRAPaths.Count > 0
                ));
            }
            else
            {
                _logger.LogInformation("Skipping UTHGRA validation - value is null or zero in report");
            }

            // Compare AUTONOMOS (only if value exists in report)
            if (report.AutonomosValue.HasValue && report.AutonomosValue.Value > 0)
            {
                result.Comparisons.Add(CompareValues(
                    "AUTONOMOS",
                    report.AutonomosValue,
                    pdfData.AutonomosTotal,
                    filesPaths.AutonomosPath != null
                ));
            }
            else
            {
                _logger.LogInformation("Skipping AUTONOMOS validation - value is null or zero in report");
            }

            // Calculate summary
            result.TotalCount = result.Comparisons.Count;
            result.MatchCount = result.Comparisons.Count(c => c.Status == "Match");
            result.AllMatch = result.MatchCount == result.TotalCount;

            _logger.LogInformation(
                "Validation completed for report {ReportId}. Matches: {MatchCount}/{TotalCount}",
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
            _logger.LogError(ex, "Error validating monthly report {ReportId}", reportId);
        }

        return result;
    }

    private MonthlyReportComparisonDto CompareValues(
        string documentName,
        decimal? excelValue,
        decimal? extractedValue,
        bool fileExists)
    {
        var comparison = new MonthlyReportComparisonDto
        {
            DocumentName = documentName,
            ExcelValue = excelValue,
            PdfValue = extractedValue // Keep property name for backwards compatibility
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
                "{DocumentName} values match - Excel: {Excel}, Extracted: {Extracted}",
                documentName, excelValue.Value, extractedValue.Value);
        }
        else
        {
            _logger.LogWarning(
                "{DocumentName} values mismatch - Excel: {Excel}, Extracted: {Extracted}, Difference: {Diff}",
                documentName, excelValue.Value, extractedValue.Value, comparison.Difference);
        }

        return comparison;
    }

    private async Task<ReportFilePaths> GetReportFilesAsync(Report report)
    {
        var paths = new ReportFilePaths();

        // Process PDF files
        foreach (var file in report.Files.Where(f => f.Extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase)))
        {
            var physicalPath = await _fileService.GetFilePhysicalPathAsync(file.Id);
            if (string.IsNullOrEmpty(physicalPath)) continue;

            var fileName = file.FileName.ToUpper();

            // F931-DJ - Declaración Jurada AFIP (solo archivos que empiecen con F931-DJ)
            if (fileName.StartsWith("F931-DJ") || fileName.StartsWith("F931-Dj"))
                paths.F931Path = physicalPath;
            // F621-DJ o SP - Sindicato de Pasteleros (solo archivos que empiecen con F621-DJ)
            else if (fileName.StartsWith("F621-DJ") || fileName.StartsWith("F621-Dj") || fileName.StartsWith("SP"))
                paths.SPPath = physicalPath;
            // UTHGRA - Pueden ser múltiples archivos
            else if (fileName.StartsWith("UTHGRA"))
            {
                if (paths.UTHGRAPaths == null)
                    paths.UTHGRAPaths = new List<string>();
                paths.UTHGRAPaths.Add(physicalPath);
            }
            // AUTONOMOS o AUT
            else if (fileName.StartsWith("AUTONOMOS") || fileName.StartsWith("AUTÓNOMOS") || fileName.StartsWith("AUT"))
                paths.AutonomosPath = physicalPath;
        }

        // Process Excel files
        foreach (var file in report.Files.Where(f => 
            f.Extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
            f.Extension.Equals(".xls", StringComparison.OrdinalIgnoreCase)))
        {
            var physicalPath = await _fileService.GetFilePhysicalPathAsync(file.Id);
            if (string.IsNullOrEmpty(physicalPath)) continue;

            var fileName = file.FileName.ToUpper();

            // SOIPA - Excel file
            if (fileName.StartsWith("SOIPA"))
                paths.SOIPAExcelPath = physicalPath;
        }

        _logger.LogInformation(
            "Found files for report {ReportId} - F931-DJ: {F931}, F621-DJ/SP: {SP}, SOIPA (Excel): {SOIPA}, UTHGRA: {UTHGRA} files, AUTONOMOS/AUT: {AUTONOMOS}",
            report.Id,
            paths.F931Path != null,
            paths.SPPath != null,
            paths.SOIPAExcelPath != null,
            paths.UTHGRAPaths?.Count ?? 0,
            paths.AutonomosPath != null
        );

        return paths;
    }

    private class ReportFilePaths
    {
        public string? F931Path { get; set; }
        public string? SPPath { get; set; }
        public string? SOIPAExcelPath { get; set; } // SOIPA es un archivo Excel
        public List<string>? UTHGRAPaths { get; set; } // UTHGRA puede tener múltiples archivos (3)
        public string? AutonomosPath { get; set; }
    }
}
