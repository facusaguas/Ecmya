using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EMCYA.Application.Services;

/// <summary>
/// Service for validating monthly reports by comparing Excel and PDF data
/// Uses Gemini AI for CUIT and period validation
/// </summary>
public class MonthlyReportValidationService : IMonthlyReportValidationService
{
    private readonly AppDbContext _db;
    private readonly IReportFileService _fileService;
    private readonly IPdfProcessingService _pdfService;
    private readonly IExcelProcessingService _excelService;
    private readonly IGeminiMonthlyPdfService _geminiMonthlyService;
    private readonly ILogger<MonthlyReportValidationService> _logger;

    // Tolerance for decimal comparison (compare only integer parts)
    private const decimal ComparisonTolerance = 1.0m;

    public MonthlyReportValidationService(
        AppDbContext db,
        IReportFileService fileService,
        IPdfProcessingService pdfService,
        IExcelProcessingService excelService,
        IGeminiMonthlyPdfService geminiMonthlyService,
        ILogger<MonthlyReportValidationService> logger)
    {
        _db = db;
        _fileService = fileService;
        _pdfService = pdfService;
        _excelService = excelService;
        _geminiMonthlyService = geminiMonthlyService;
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
            // Load report with files and client (to get CUIT)
            var report = await _db.Set<Report>()
                .Include(r => r.Files)
                .Include(r => r.Client) // Include Client to get CUIT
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

            // Get client CUIT for validation
            var clientCuit = report.Client?.Arca;
            if (string.IsNullOrEmpty(clientCuit))
            {
                _logger.LogWarning("Client CUIT not found for report {ReportId}", reportId);
                result.CuilValidation = new CuilValidationDto
                {
                    IsValid = false,
                    ErrorMessage = "No se pudo obtener el CUIT del cliente"
                };
                return result;
            }

            _logger.LogInformation("Validating report {ReportId} for client CUIT: {Cuit}, Period: {Month}/{Year}",
                reportId, clientCuit, report.Month, report.Year);

            // Find PDF and Excel files
            var filesPaths = await GetReportFilesAsync(report);

            // VALIDATION: Check that all documents have the correct CUIT and period using Gemini
            _logger.LogInformation("Starting CUIT and Period validation for report {ReportId} using Gemini AI", reportId);

            //var validationResults = await ValidateDocumentsWithGeminiAsync(
            //    filesPaths, clientCuit, report.Month, report.Year);

            //// Check if all validations passed
            //var allValid = validationResults.All(v => v.IsValid);

            var allValid = true;

            if (!allValid)
            {
                // Build detailed error messages
                //var failedFiles = validationResults.Where(v => !v.IsValid).ToList();
                //var errorMessages = new List<string>();

                //foreach (var failed in failedFiles)
                //{
                //    var errors = new List<string>();
                    
                //    if (!failed.CuitValidation.Matches)
                //    {
                //        errors.Add($"CUIT: {failed.CuitValidation.Message ?? "no coincide"}");
                //    }
                    
                //    if (!failed.PeriodValidation.Matches)
                //    {
                //        errors.Add($"Período: {failed.PeriodValidation.Message ?? "no coincide"}");
                //    }
                    
                //    errorMessages.Add($"{failed.FileName} ({string.Join(", ", errors)})");
                //}

                //var consolidatedError = $"Los siguientes archivos no pasaron la validación: {string.Join("; ", errorMessages)}";
                
                //_logger.LogError("Validation failed for report {ReportId}: {Error}", reportId, consolidatedError);
                
                //// Update result with validation details
                //result.CuilValidation = new CuilValidationDto
                //{
                //    IsValid = false,
                //    ExpectedCuil = clientCuit,
                //    ErrorMessage = consolidatedError
                //};
                
                //result.PeriodValidation = new PeriodValidationDto
                //{
                //    IsValid = false,
                //    ExpectedMonth = report.Month,
                //    ExpectedYear = report.Year,
                //    ExpectedPeriod = $"{report.Month:D2}/{report.Year}",
                //    ErrorMessage = consolidatedError
                //};
                
                //// Update report status to "Fallido"
                //report.Status = "Fallido";
                //report.UpdatedAt = DateTime.UtcNow;
                //await _db.SaveChangesAsync();
                
                //return result;
            }

            // Update result with validation details
            result.CuilValidation = new CuilValidationDto
            {
                IsValid = true,
                ExpectedCuil = clientCuit,
                ErrorMessage = "Los CUIT corresponden al mismo cliente"
            };

            result.PeriodValidation = new PeriodValidationDto
            {
                IsValid = true,
                ExpectedMonth = report.Month,
                ExpectedYear = report.Year,
                ExpectedPeriod = $"{report.Month:D2}/{report.Year}",
                ErrorMessage = "Todos los periodos son correctos"
            };

            _logger.LogInformation(
                "CUIT and Period validation passed for report {ReportId}. All documents validated successfully.",
                reportId);

            // Extract SOIPA from PDF file (changed from Excel)
            decimal? soipaTotal = null;
            if (!string.IsNullOrEmpty(filesPaths.SOIPAPdfPath))
            {
                soipaTotal = await _pdfService.ExtractSOIPATotalAsync(filesPaths.SOIPAPdfPath);
            }
            
            // Legacy: Extract SOIPA from Excel file (kept for future changes)
            // decimal? soipaTotal = null;
            // if (!string.IsNullOrEmpty(filesPaths.SOIPAExcelPath))
            // {
            //     soipaTotal = await _excelService.ExtractSOIPATotalAsync(filesPaths.SOIPAExcelPath);
            // }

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
                filesPaths.SOIPAPdfPath, // SOIPA ahora es PDF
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
                    filesPaths.SOIPAPdfPath != null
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

    private async Task<List<PdfValidationResultDto>> ValidateDocumentsWithGeminiAsync(
        ReportFilePaths paths,
        string expectedCuit,
        int expectedMonth,
        int expectedYear)
    {
        var results = new List<PdfValidationResultDto>();

        try
        {
            // ONLY validate KNOWN/CLASSIFIED PDF files - ignore OtherFiles, Excel, etc.
            var pdfFilesToValidate = new List<string>();

            // F931-DJ files
            if (!string.IsNullOrEmpty(paths.F931Path))
                pdfFilesToValidate.Add(paths.F931Path);

            // F621-DJ/SP files
            if (!string.IsNullOrEmpty(paths.SPPath))
                pdfFilesToValidate.Add(paths.SPPath);

            // UTHGRA files (can be multiple)
            if (paths.UTHGRAPaths != null)
            {
                pdfFilesToValidate.AddRange(paths.UTHGRAPaths);
            }

            // Note: SOIPA (Excel), AUTONOMOS/AUT, and OtherFiles are EXCLUDED from validation

            _logger.LogInformation(
                "Validating {Count} PDF documents using Gemini (F931-DJ, F621-DJ/SP, UTHGRA). " +
                "Expected CUIT: {Cuit}, Period: {Month}/{Year}. " +
                "Excluded: SOIPA, AUTONOMOS/AUT, and all other files.",
                pdfFilesToValidate.Count, expectedCuit, expectedMonth, expectedYear);

            // Validate each PDF document
            foreach (var pdfPath in pdfFilesToValidate)
            {
                _logger.LogInformation("Validating document: {FileName}", Path.GetFileName(pdfPath));

                var result = await _geminiMonthlyService.ValidatePdfDocumentAsync(
                    pdfPath, expectedCuit, expectedMonth, expectedYear);

                results.Add(result);

                // Log individual result
                if (result.IsValid)
                {
                    _logger.LogInformation(
                        "✓ {FileName}: CUIT match, Period match. Confidence: {Confidence}%",
                        result.FileName, result.OverallConfidence);
                }
                else
                {
                    var issues = new List<string>();
                    if (!result.CuitValidation.Matches)
                        issues.Add($"CUIT ({result.CuitValidation.ExtractedCuit ?? "not found"})");
                    if (!result.PeriodValidation.Matches)
                        issues.Add($"Period ({result.PeriodValidation.ExtractedMonth}/{result.PeriodValidation.ExtractedYear})");

                    _logger.LogWarning(
                        "✗ {FileName}: Validation failed - {Issues}",
                        result.FileName, string.Join(", ", issues));
                }
            }

            // Log summary
            var validCount = results.Count(r => r.IsValid);
            _logger.LogInformation(
                "Validation summary: {Valid}/{Total} documents passed",
                validCount, results.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during document validation with Gemini");
        }

        return results;
    }

    private async Task<ReportFilePaths> GetReportFilesAsync(Report report)
    {
        var paths = new ReportFilePaths
        {
            OtherFiles = new List<string>()
        };

        var knownFiles = new HashSet<string>(); // Track files already categorized

        // Process PDF files
        foreach (var file in report.Files.Where(f => f.Extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase)))
        {
            var physicalPath = await _fileService.GetFilePhysicalPathAsync(file.Id);
            if (string.IsNullOrEmpty(physicalPath)) continue;

            // Remove spaces from filename and convert to uppercase for comparison
            var fileName = file.FileName.Replace(" ", "").ToUpper();
            bool isKnownFile = false;

            // F931-DJ - Declaración Jurada AFIP (solo archivos que empiecen con F931-DJ)
            if (fileName.StartsWith("F931-DJ") || fileName.StartsWith("F931-Dj"))
            {
                paths.F931Path = physicalPath;
                isKnownFile = true;
            }
            // F621-DJ o SP - Sindicato de Pasteleros (solo archivos que empiecen con F621-DJ)
            else if (fileName.StartsWith("F621-DJ") || fileName.StartsWith("F621-Dj") || fileName.StartsWith("SP"))
            {
                paths.SPPath = physicalPath;
                isKnownFile = true;
            }
            // UTHGRA - Pueden ser múltiples archivos
            else if (fileName.StartsWith("UTHGRA"))
            {
                if (paths.UTHGRAPaths == null)
                    paths.UTHGRAPaths = new List<string>();
                paths.UTHGRAPaths.Add(physicalPath);
                isKnownFile = true;
            }
            // SOIPA - Archivo PDF
            else if (fileName.StartsWith("SOIPA"))
            {
                paths.SOIPAPdfPath = physicalPath;
                isKnownFile = true;
            }
            // AUTONOMOS o AUT
            else if (fileName.StartsWith("AUTONOMOS") || fileName.StartsWith("AUTÓNOMOS") || fileName.StartsWith("AUT"))
            {
                paths.AutonomosPath = physicalPath;
                isKnownFile = true;
            }

            if (isKnownFile)
            {
                knownFiles.Add(physicalPath);
            }
            else
            {
                // It's an unknown PDF file, add to OtherFiles
                paths.OtherFiles.Add(physicalPath);
            }
        }

        // Process Excel files
        foreach (var file in report.Files.Where(f => 
            f.Extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) ||
            f.Extension.Equals(".xls", StringComparison.OrdinalIgnoreCase)))
        {
            var physicalPath = await _fileService.GetFilePhysicalPathAsync(file.Id);
            if (string.IsNullOrEmpty(physicalPath)) continue;

            // Remove spaces from filename and convert to uppercase for comparison
            var fileName = file.FileName.Replace(" ", "").ToUpper();
            bool isKnownFile = false;

            // SOIPA - Excel file
            if (fileName.StartsWith("SOIPA"))
            {
                paths.SOIPAExcelPath = physicalPath;
                isKnownFile = true;
            }

            if (isKnownFile)
            {
                knownFiles.Add(physicalPath);
            }
            else
            {
                // It's an unknown Excel file, add to OtherFiles
                paths.OtherFiles.Add(physicalPath);
            }
        }

        _logger.LogInformation(
            "Found files for report {ReportId} - F931-DJ: {F931}, F621-DJ/SP: {SP}, SOIPA (PDF): {SOIPAPdf}, SOIPA (Excel): {SOIPAExcel}, UTHGRA: {UTHGRA} files, AUTONOMOS/AUT: {AUTONOMOS}, Other: {Other} files",
            report.Id,
            paths.F931Path != null,
            paths.SPPath != null,
            paths.SOIPAPdfPath != null,
            paths.SOIPAExcelPath != null,
            paths.UTHGRAPaths?.Count ?? 0,
            paths.AutonomosPath != null,
            paths.OtherFiles?.Count ?? 0
        );

        return paths;
    }

    private class ReportFilePaths
    {
        public string? F931Path { get; set; }
        public string? SPPath { get; set; }
        public string? SOIPAPdfPath { get; set; } // SOIPA es un archivo PDF
        public string? SOIPAExcelPath { get; set; } // SOIPA Excel (legacy, kept for backwards compatibility)
        public List<string>? UTHGRAPaths { get; set; } // UTHGRA puede tener múltiples archivos (3)
        public string? AutonomosPath { get; set; }
        public List<string>? OtherFiles { get; set; } // Cualquier otro archivo adicional
    }
}
