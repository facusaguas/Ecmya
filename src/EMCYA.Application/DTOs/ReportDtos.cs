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

