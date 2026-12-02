using System.ComponentModel.DataAnnotations;

namespace EMCYA.Application.DTOs;

public class ReportListDto
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string ReportType { get; set; } = string.Empty;
    public int Month { get; set; }
    public int Year { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<ReportFileDto> Files { get; set; } = new();
}

public class ReportDetailDto
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public string ReportType { get; set; } = string.Empty;
    public int Month { get; set; }
    public int Year { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? CreatedBy { get; set; }
    
    // Monthly report specific fields - Excel extracted values
    public decimal? F931Value { get; set; }
    public decimal? SPValue { get; set; }
    public decimal? SOIPAValue { get; set; }
    public decimal? UTHGRAValue { get; set; }
    public decimal? AutonomosValue { get; set; }
    
    // Tax report specific fields - Excel extracted values
    public decimal? IvaValue { get; set; }
    public decimal? IibbValue { get; set; }
    public decimal? TemValue { get; set; }
    
    public List<ReportFileDto> Files { get; set; } = new();
}

public class ReportFormDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un cliente")]
    public int ClientId { get; set; }

    [Required(ErrorMessage = "Debe seleccionar el tipo de reporte")]
    [StringLength(50, ErrorMessage = "El tipo de reporte no puede exceder los 50 caracteres")]
    public string ReportType { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe seleccionar el mes del reporte")]
    [Range(1, 12, ErrorMessage = "El mes debe estar entre 1 y 12")]
    public int Month { get; set; }

    [Required(ErrorMessage = "Debe ingresar el año del reporte")]
    [Range(2000, 2100, ErrorMessage = "El año debe estar entre 2000 y 2100")]
    public int Year { get; set; }

    [Required(ErrorMessage = "Debe seleccionar el estado del reporte")]
    [StringLength(20, ErrorMessage = "El estado no puede exceder los 20 caracteres")]
    public string Status { get; set; } = "Pending";
}

public class ReportFileDto
{
    public int Id { get; set; }
    public int ReportId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
}

public class ReportTypeDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

/// <summary>
/// Data extracted from "Proyeccion" Excel file for Monthly reports
/// </summary>
public class MonthlyReportExcelDataDto
{
    public decimal? F931Value { get; set; }
    public decimal? SPValue { get; set; }
    public decimal? SOIPAValue { get; set; }
    public decimal? UTHGRAValue { get; set; }
    public decimal? AutonomosValue { get; set; }
    
    public bool HasData => F931Value.HasValue || SPValue.HasValue || SOIPAValue.HasValue || 
                          UTHGRAValue.HasValue || AutonomosValue.HasValue;
}

/// <summary>
/// Data extracted from "Proyeccion" Excel file for Tax reports
/// </summary>
public class TaxReportExcelDataDto
{
    public decimal? IvaValue { get; set; }
    public decimal? IibbValue { get; set; }
    public decimal? TemValue { get; set; }
    
    public bool HasData => IvaValue.HasValue || IibbValue.HasValue || TemValue.HasValue;
}

/// <summary>
/// Data extracted from PDF files for Monthly reports
/// </summary>
public class MonthlyReportPdfDataDto
{
    public decimal? F931Total { get; set; }
    public decimal? SPTotal { get; set; }
    public decimal? SOIPATotal { get; set; }
    public decimal? UTHGRATotal { get; set; }
    public decimal? AutonomosTotal { get; set; }
}

/// <summary>
/// Data extracted from PDF files for Tax reports
/// </summary>
public class TaxReportPdfDataDto
{
    public decimal? IvaTotal { get; set; }
    public decimal? IibbTotal { get; set; }
    public decimal? TemTotal { get; set; }
}

/// <summary>
/// Comparison result between Excel and PDF values
/// </summary>
public class MonthlyReportComparisonDto
{
    public string DocumentName { get; set; } = string.Empty;
    public decimal? ExcelValue { get; set; }
    public decimal? PdfValue { get; set; }
    public bool IsMatch { get; set; }
    public decimal? Difference { get; set; }
    public string Status { get; set; } = string.Empty; // "Match", "Mismatch", "Missing"
}

/// <summary>
/// Complete validation result for a Monthly report
/// </summary>
public class MonthlyReportValidationDto
{
    public int ReportId { get; set; }
    public PeriodValidationDto? PeriodValidation { get; set; }
    public CuilValidationDto? CuilValidation { get; set; }
    public List<MonthlyReportComparisonDto> Comparisons { get; set; } = new();
    public bool AllMatch { get; set; }
    public int MatchCount { get; set; }
    public int TotalCount { get; set; }
}

/// <summary>
/// Complete validation result for a Tax report
/// </summary>
public class TaxReportValidationDto
{
    public int ReportId { get; set; }
    public List<TaxReportComparisonDto> Comparisons { get; set; } = new();
    public bool AllMatch { get; set; }
    public int MatchCount { get; set; }
    public int TotalCount { get; set; }
}

/// <summary>
/// Comparison result between Excel and PDF values for tax reports
/// </summary>
public class TaxReportComparisonDto
{
    public string DocumentName { get; set; } = string.Empty;
    public decimal? ExcelValue { get; set; }
    public decimal? PdfValue { get; set; }
    public bool IsMatch { get; set; }
    public decimal? Difference { get; set; }
    public string Status { get; set; } = string.Empty; // "Match", "Mismatch", "Missing"
}

/// <summary>
/// Period validation result - ensures all documents correspond to the report period
/// </summary>
public class PeriodValidationDto
{
    public bool IsValid { get; set; }
    public int ExpectedMonth { get; set; }
    public int ExpectedYear { get; set; }
    public string ExpectedPeriod { get; set; } = string.Empty; // Formatted: "MM/YYYY"
    public List<PeriodFileValidationDto> FileValidations { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Period validation for a specific file
/// </summary>
public class PeriodFileValidationDto
{
    public string FileName { get; set; } = string.Empty;
    public int? ExtractedMonth { get; set; }
    public int? ExtractedYear { get; set; }
    public string? ExtractedPeriod { get; set; } // Formatted: "MM/YYYY"
    public bool IsValid { get; set; }
    public string Status { get; set; } = string.Empty; // "Match", "Mismatch", "NotFound", "Error"
}

/// <summary>
/// CUIL validation result - ensures all documents have the same CUIL
/// </summary>
public class CuilValidationDto
{
    public bool IsValid { get; set; }
    public string? ExpectedCuil { get; set; }
    public List<CuilFileValidationDto> FileValidations { get; set; } = new();
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// CUIL validation for a specific file
/// </summary>
public class CuilFileValidationDto
{
    public string FileName { get; set; } = string.Empty;
    public string? ExtractedCuil { get; set; }
    public bool IsValid { get; set; }
    public string Status { get; set; } = string.Empty; // "Match", "Mismatch", "NotFound", "Error"
}

/// <summary>
/// Result of CUIT extraction using Gemini AI
/// </summary>
public class CuitExtractionResultDto
{
    /// <summary>
    /// The CUIT extracted from the document
    /// </summary>
    public string? ExtractedCuit { get; set; }

    /// <summary>
    /// The expected CUIT that was validated against
    /// </summary>
    public string ExpectedCuit { get; set; } = string.Empty;

    /// <summary>
    /// Whether the extracted CUIT was found
    /// </summary>
    public bool Found { get; set; }

    /// <summary>
    /// Whether the extracted CUIT matches the expected CUIT
    /// </summary>
    public bool Matches { get; set; }

    /// <summary>
    /// Message from Gemini AI explaining the extraction or error
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Confidence level (0-100) from Gemini AI
    /// </summary>
    public decimal? Confidence { get; set; }
}

/// <summary>
/// Result of period extraction using Gemini AI
/// </summary>
public class PeriodExtractionResultDto
{
    /// <summary>
    /// The month extracted from the document (1-12)
    /// </summary>
    public int? ExtractedMonth { get; set; }

    /// <summary>
    /// The year extracted from the document
    /// </summary>
    public int? ExtractedYear { get; set; }

    /// <summary>
    /// The expected month that was validated against
    /// </summary>
    public int ExpectedMonth { get; set; }

    /// <summary>
    /// The expected year that was validated against
    /// </summary>
    public int ExpectedYear { get; set; }

    /// <summary>
    /// Whether the period was found in the document
    /// </summary>
    public bool Found { get; set; }

    /// <summary>
    /// Whether the extracted period matches the expected period
    /// </summary>
    public bool Matches { get; set; }

    /// <summary>
    /// Message from Gemini AI explaining the extraction or error
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Confidence level (0-100) from Gemini AI
    /// </summary>
    public decimal? Confidence { get; set; }
}

/// <summary>
/// Consolidated result of PDF validation (CUIT + Period) using Gemini AI
/// </summary>
public class PdfValidationResultDto
{
    /// <summary>
    /// File name of the validated PDF
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// CUIT validation result
    /// </summary>
    public CuitExtractionResultDto CuitValidation { get; set; } = new();

    /// <summary>
    /// Period validation result
    /// </summary>
    public PeriodExtractionResultDto PeriodValidation { get; set; } = new();

    /// <summary>
    /// Whether both validations passed
    /// </summary>
    public bool IsValid => CuitValidation.Matches && PeriodValidation.Matches;

    /// <summary>
    /// Overall confidence (average of both validations)
    /// </summary>
    public decimal? OverallConfidence
    {
        get
        {
            if (CuitValidation.Confidence.HasValue && PeriodValidation.Confidence.HasValue)
            {
                return (CuitValidation.Confidence.Value + PeriodValidation.Confidence.Value) / 2;
            }
            return CuitValidation.Confidence ?? PeriodValidation.Confidence;
        }
    }

    /// <summary>
    /// Error message if validation failed
    /// </summary>
    public string? ErrorMessage { get; set; }
}
