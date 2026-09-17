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

            // FIRST VALIDATION: Check that all documents have the correct period (month/year)
            _logger.LogInformation("Starting Period validation for report {ReportId}", reportId);
            result.PeriodValidation = await ValidatePeriodConsistencyAsync(filesPaths, report.Month, report.Year);
            
            if (!result.PeriodValidation.IsValid)
            {
                _logger.LogError(
                    "Period validation failed for report {ReportId}: {ErrorMessage}",
                    reportId, result.PeriodValidation.ErrorMessage);
                
                // Update report status to "Fallido" due to period mismatch
                report.Status = "Fallido";
                report.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                
                // Return early - no need to continue if periods don't match
                return result;
            }
            
            _logger.LogInformation(
                "Period validation passed for report {ReportId}. Period: {Month}/{Year}",
                reportId, report.Month, report.Year);

            // SECOND VALIDATION: Check that all documents have the same CUIL
            _logger.LogInformation("Starting CUIL validation for report {ReportId}", reportId);
            result.CuilValidation = await ValidateCuilConsistencyAsync(filesPaths);
            
            if (!result.CuilValidation.IsValid)
            {
                _logger.LogError(
                    "CUIL validation failed for report {ReportId}: {ErrorMessage}",
                    reportId, result.CuilValidation.ErrorMessage);
                
                // Update report status to "Fallido" due to CUIL mismatch
                report.Status = "Fallido";
                report.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                
                // Return early - no need to continue with value validation if CUILs don't match
                return result;
            }
            
            _logger.LogInformation(
                "CUIL validation passed for report {ReportId}. CUIL: {Cuil}",
                reportId, result.CuilValidation.ExpectedCuil);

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

    private async Task<PeriodValidationDto> ValidatePeriodConsistencyAsync(ReportFilePaths paths, int expectedMonth, int expectedYear)
    {
        var validation = new PeriodValidationDto
        {
            IsValid = true,
            ExpectedMonth = expectedMonth,
            ExpectedYear = expectedYear,
            ExpectedPeriod = $"{expectedMonth:D2}/{expectedYear}"
        };

        try
        {
            // Get ALL files from paths (excluding AUT-, Proyeccion, and SOIPA files)
            var allFilesToValidate = new List<(string path, string fileName)>();

            if (!string.IsNullOrEmpty(paths.F931Path))
                allFilesToValidate.Add((paths.F931Path, Path.GetFileName(paths.F931Path)));

            if (!string.IsNullOrEmpty(paths.SPPath))
                allFilesToValidate.Add((paths.SPPath, Path.GetFileName(paths.SPPath)));

            // EXCLUDE: Do not validate SOIPA files
            // if (!string.IsNullOrEmpty(paths.SOIPAExcelPath))
            //     allFilesToValidate.Add((paths.SOIPAExcelPath, Path.GetFileName(paths.SOIPAExcelPath)));

            if (paths.UTHGRAPaths != null)
            {
                foreach (var uthgraPath in paths.UTHGRAPaths)
                {
                    allFilesToValidate.Add((uthgraPath, Path.GetFileName(uthgraPath)));
                }
            }

            // EXCLUDE: Do not validate AUTONOMOS/AUT- files
            // if (!string.IsNullOrEmpty(paths.AutonomosPath))
            //     allFilesToValidate.Add((paths.AutonomosPath, Path.GetFileName(paths.AutonomosPath)));

            // Add any other files that might not be in the main categories
            // EXCLUDE: Files starting with AUT-, Proyeccion, or SOIPA
            if (paths.OtherFiles != null)
            {
                foreach (var otherFile in paths.OtherFiles)
                {
                    var fileName = Path.GetFileName(otherFile).ToUpper();
                    
                    // Skip files that start with AUT-, Proyeccion, or SOIPA
                    if (fileName.StartsWith("AUT-") || 
                        fileName.StartsWith("PROYECCION") || 
                        fileName.StartsWith("PROYECCIÓN") ||
                        fileName.StartsWith("SOIPA"))
                    {
                        _logger.LogInformation("Skipping period validation for excluded file: {FileName}", fileName);
                        continue;
                    }
                    
                    allFilesToValidate.Add((otherFile, Path.GetFileName(otherFile)));
                }
            }

            _logger.LogInformation("Validating period for {Count} files (excluded AUT-, Proyeccion, and SOIPA files)", allFilesToValidate.Count);

            // Extract period from each file
            foreach (var (filePath, fileName) in allFilesToValidate)
            {
                (int? month, int? year)? extractedPeriod = null;
                var extension = Path.GetExtension(filePath).ToLower();

                if (extension == ".pdf")
                {
                    extractedPeriod = await _pdfService.ExtractPeriodFromPdfAsync(filePath);
                }
                else if (extension == ".xlsx" || extension == ".xls")
                {
                    extractedPeriod = await _excelService.ExtractPeriodFromExcelAsync(filePath);
                }

                var fileValidation = new PeriodFileValidationDto
                {
                    FileName = fileName
                };

                if (extractedPeriod.HasValue)
                {
                    fileValidation.ExtractedMonth = extractedPeriod.Value.month;
                    fileValidation.ExtractedYear = extractedPeriod.Value.year;
                    fileValidation.ExtractedPeriod = $"{extractedPeriod.Value.month:D2}/{extractedPeriod.Value.year}";

                    // Validate if it matches the expected period
                    if (extractedPeriod.Value.month == expectedMonth && extractedPeriod.Value.year == expectedYear)
                    {
                        fileValidation.Status = "Match";
                        fileValidation.IsValid = true;
                        _logger.LogInformation(
                            "Period matches in file {FileName}: {Month}/{Year}",
                            fileName, extractedPeriod.Value.month, extractedPeriod.Value.year);
                    }
                    else
                    {
                        fileValidation.Status = "Mismatch";
                        fileValidation.IsValid = false;
                        validation.IsValid = false;
                        _logger.LogError(
                            "Period mismatch in file {FileName}: Expected {ExpectedMonth}/{ExpectedYear}, Found {FoundMonth}/{FoundYear}",
                            fileName, expectedMonth, expectedYear, extractedPeriod.Value.month, extractedPeriod.Value.year);
                    }
                }
                else
                {
                    fileValidation.Status = "NotFound";
                    fileValidation.IsValid = false;
                    validation.IsValid = false;
                    _logger.LogWarning("Period not found in file: {FileName}", fileName);
                }

                validation.FileValidations.Add(fileValidation);
            }

            if (!validation.IsValid)
            {
                var mismatchedFiles = validation.FileValidations
                    .Where(f => !f.IsValid)
                    .Select(f => $"{f.FileName} ({f.Status})")
                    .ToList();

                validation.ErrorMessage = $"Los siguientes archivos no corresponden al período esperado ({validation.ExpectedPeriod}): {string.Join(", ", mismatchedFiles)}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during period validation");
            validation.IsValid = false;
            validation.ErrorMessage = $"Error al validar períodos: {ex.Message}";
        }

        return validation;
    }

    private async Task<CuilValidationDto> ValidateCuilConsistencyAsync(ReportFilePaths paths)
    {
        var validation = new CuilValidationDto
        {
            IsValid = true
        };

        var allCuils = new List<(string fileName, string? cuil)>();

        try
        {
            // Extract CUIL from F931 PDF
            if (!string.IsNullOrEmpty(paths.F931Path))
            {
                var cuil = await _pdfService.ExtractCuilFromPdfAsync(paths.F931Path);
                allCuils.Add((Path.GetFileName(paths.F931Path), cuil));
                validation.FileValidations.Add(new CuilFileValidationDto
                {
                    FileName = Path.GetFileName(paths.F931Path),
                    ExtractedCuil = cuil,
                    IsValid = !string.IsNullOrEmpty(cuil),
                    Status = string.IsNullOrEmpty(cuil) ? "NotFound" : "Pending"
                });
            }

            // Extract CUIL from SP PDF
            if (!string.IsNullOrEmpty(paths.SPPath))
            {
                var cuil = await _pdfService.ExtractCuilFromPdfAsync(paths.SPPath);
                allCuils.Add((Path.GetFileName(paths.SPPath), cuil));
                validation.FileValidations.Add(new CuilFileValidationDto
                {
                    FileName = Path.GetFileName(paths.SPPath),
                    ExtractedCuil = cuil,
                    IsValid = !string.IsNullOrEmpty(cuil),
                    Status = string.IsNullOrEmpty(cuil) ? "NotFound" : "Pending"
                });
            }

            // EXCLUDE: Do not validate CUIL in SOIPA files
            // if (!string.IsNullOrEmpty(paths.SOIPAExcelPath))
            // {
            //     var cuil = await _excelService.ExtractCuilFromExcelAsync(paths.SOIPAExcelPath);
            //     allCuils.Add((Path.GetFileName(paths.SOIPAExcelPath), cuil));
            //     validation.FileValidations.Add(new CuilFileValidationDto
            //     {
            //         FileName = Path.GetFileName(paths.SOIPAExcelPath),
            //         ExtractedCuil = cuil,
            //         IsValid = !string.IsNullOrEmpty(cuil),
            //         Status = string.IsNullOrEmpty(cuil) ? "NotFound" : "Pending"
            //     });
            // }

            // Extract CUIL from all UTHGRA PDFs
            if (paths.UTHGRAPaths != null)
            {
                foreach (var uthgraPath in paths.UTHGRAPaths)
                {
                    var cuil = await _pdfService.ExtractCuilFromPdfAsync(uthgraPath);
                    allCuils.Add((Path.GetFileName(uthgraPath), cuil));
                    validation.FileValidations.Add(new CuilFileValidationDto
                    {
                        FileName = Path.GetFileName(uthgraPath),
                        ExtractedCuil = cuil,
                        IsValid = !string.IsNullOrEmpty(cuil),
                        Status = string.IsNullOrEmpty(cuil) ? "NotFound" : "Pending"
                    });
                }
            }

            // EXCLUDE: Do not validate CUIL in AUTONOMOS/AUT- files
            // if (!string.IsNullOrEmpty(paths.AutonomosPath))
            // {
            //     var cuil = await _pdfService.ExtractCuilFromPdfAsync(paths.AutonomosPath);
            //     allCuils.Add((Path.GetFileName(paths.AutonomosPath), cuil));
            //     validation.FileValidations.Add(new CuilFileValidationDto
            //     {
            //         FileName = Path.GetFileName(paths.AutonomosPath),
            //         ExtractedCuil = cuil,
            //         IsValid = !string.IsNullOrEmpty(cuil),
            //         Status = string.IsNullOrEmpty(cuil) ? "NotFound" : "Pending"
            //     });
            // }

            // Extract CUIL from other files (EXCLUDE: AUT-, Proyeccion, and SOIPA files)
            if (paths.OtherFiles != null)
            {
                foreach (var otherFile in paths.OtherFiles)
                {
                    var fileName = Path.GetFileName(otherFile).ToUpper();
                    
                    // Skip files that start with AUT-, Proyeccion, or SOIPA
                    if (fileName.StartsWith("AUT-") || 
                        fileName.StartsWith("PROYECCION") || 
                        fileName.StartsWith("PROYECCIÓN") ||
                        fileName.StartsWith("SOIPA"))
                    {
                        _logger.LogInformation("Skipping CUIL validation for excluded file: {FileName}", fileName);
                        continue;
                    }

                    var extension = Path.GetExtension(otherFile).ToLower();
                    string? cuil = null;

                    if (extension == ".pdf")
                    {
                        cuil = await _pdfService.ExtractCuilFromPdfAsync(otherFile);
                    }
                    else if (extension == ".xlsx" || extension == ".xls")
                    {
                        cuil = await _excelService.ExtractCuilFromExcelAsync(otherFile);
                    }

                    allCuils.Add((Path.GetFileName(otherFile), cuil));
                    validation.FileValidations.Add(new CuilFileValidationDto
                    {
                        FileName = Path.GetFileName(otherFile),
                        ExtractedCuil = cuil,
                        IsValid = !string.IsNullOrEmpty(cuil),
                        Status = string.IsNullOrEmpty(cuil) ? "NotFound" : "Pending"
                    });
                }
            }

            // Get the first valid CUIL as the expected one
            var validCuils = allCuils.Where(c => !string.IsNullOrEmpty(c.cuil)).ToList();
            
            if (validCuils.Count == 0)
            {
                validation.IsValid = false;
                validation.ErrorMessage = "No se pudo extraer el CUIL de ningún documento";
                _logger.LogError("No CUIL found in any document");
                
                foreach (var fileVal in validation.FileValidations)
                {
                    fileVal.Status = "NotFound";
                    fileVal.IsValid = false;
                }
                
                return validation;
            }

            // Set the expected CUIL (first valid one found)
            validation.ExpectedCuil = validCuils.First().cuil;
            
            _logger.LogInformation("Expected CUIL: {Cuil}", validation.ExpectedCuil);

            // Validate that all CUILs match the expected one
            foreach (var fileVal in validation.FileValidations)
            {
                if (string.IsNullOrEmpty(fileVal.ExtractedCuil))
                {
                    fileVal.Status = "NotFound";
                    fileVal.IsValid = false;
                    validation.IsValid = false;
                    _logger.LogWarning(
                        "CUIL not found in file: {FileName}",
                        fileVal.FileName);
                }
                else if (fileVal.ExtractedCuil != validation.ExpectedCuil)
                {
                    fileVal.Status = "Mismatch";
                    fileVal.IsValid = false;
                    validation.IsValid = false;
                    _logger.LogError(
                        "CUIL mismatch in file {FileName}: Expected {Expected}, Found {Found}",
                        fileVal.FileName, validation.ExpectedCuil, fileVal.ExtractedCuil);
                }
                else
                {
                    fileVal.Status = "Match";
                    fileVal.IsValid = true;
                }
            }

            if (!validation.IsValid)
            {
                var mismatchedFiles = validation.FileValidations
                    .Where(f => !f.IsValid)
                    .Select(f => f.FileName)
                    .ToList();
                    
                validation.ErrorMessage = $"Los siguientes archivos no tienen el CUIL esperado ({validation.ExpectedCuil}): {string.Join(", ", mismatchedFiles)}";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during CUIL validation");
            validation.IsValid = false;
            validation.ErrorMessage = $"Error al validar CUILs: {ex.Message}";
        }

        return validation;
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

            var fileName = file.FileName.ToUpper();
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

            var fileName = file.FileName.ToUpper();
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
            "Found files for report {ReportId} - F931-DJ: {F931}, F621-DJ/SP: {SP}, SOIPA (Excel): {SOIPA}, UTHGRA: {UTHGRA} files, AUTONOMOS/AUT: {AUTONOMOS}, Other: {Other} files",
            report.Id,
            paths.F931Path != null,
            paths.SPPath != null,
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
        public string? SOIPAExcelPath { get; set; } // SOIPA es un archivo Excel
        public List<string>? UTHGRAPaths { get; set; } // UTHGRA puede tener múltiples archivos (3)
        public string? AutonomosPath { get; set; }
        public List<string>? OtherFiles { get; set; } // Cualquier otro archivo adicional
    }
}
