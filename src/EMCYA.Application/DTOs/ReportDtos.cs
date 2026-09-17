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
