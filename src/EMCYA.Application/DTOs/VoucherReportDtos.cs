using System.ComponentModel.DataAnnotations;

namespace EMCYA.Application.DTOs;

/// <summary>
/// DTO para listar reportes de comprobantes en grilla
/// </summary>
public class VoucherReportListDto
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public int Month { get; set; }
    public int Year { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = string.Empty; // Nuevo, Procesando, Completado, Error
    public int TotalImagesUploaded { get; set; }
    public int TotalImagesProcessed { get; set; }
    public decimal? TotalAmount { get; set; }
}

/// <summary>
/// DTO para mostrar detalle completo de un reporte con sus imágenes
/// </summary>
public class VoucherReportDetailDto
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public int Month { get; set; }
    public int Year { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? CreatedBy { get; set; }
    
    // Información del procesamiento
    public int TotalImagesUploaded { get; set; }
    public int TotalImagesProcessed { get; set; }
    public DateTime? ProcessingStartedAt { get; set; }
    public DateTime? ProcessingCompletedAt { get; set; }
    
    // Resultado
    public string? ExcelFilePath { get; set; }
    public decimal? TotalAmount { get; set; }
    
    // Imágenes
    public List<VoucherImageDto> Images { get; set; } = new();
}

/// <summary>
/// DTO para crear/actualizar reporte de comprobantes
/// </summary>
public class VoucherReportFormDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Debe seleccionar un cliente")]
    public int ClientId { get; set; }

    [Required(ErrorMessage = "Debe seleccionar el mes")]
    [Range(1, 12, ErrorMessage = "El mes debe estar entre 1 y 12")]
    public int Month { get; set; }

    [Required(ErrorMessage = "Debe ingresar el año")]
    [Range(2000, 2100, ErrorMessage = "El año debe estar entre 2000 y 2100")]
    public int Year { get; set; }
}

/// <summary>
/// DTO para imagen de comprobante
/// </summary>
public class VoucherImageDto
{
    public int Id { get; set; }
    public int VoucherReportId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
    
    // Datos extraídos por IA
    public decimal? AiExtractedTotal { get; set; }
    public decimal? AiConfidence { get; set; }
    public DateTime? AiExtractedDate { get; set; }
    public string? AiExtractedVendor { get; set; }
    public string? AiProcessingError { get; set; }
}

/// <summary>
/// DTO para callback de n8n con resultados del procesamiento
/// </summary>
public class N8nCallbackDto
{
    [Required]
    public int ReportId { get; set; }
    
    [Required]
    public bool Success { get; set; }
    
    public string? ExcelFileUrl { get; set; }
    
    public string? ErrorMessage { get; set; }
    
    public List<AiExtractedDataDto> ExtractedData { get; set; } = new();
}

/// <summary>
/// DTO para datos extraídos por IA de una imagen
/// </summary>
public class AiExtractedDataDto
{
    [Required]
    public int ImageId { get; set; }
    
    public decimal? ExtractedTotal { get; set; }
    
    [Range(0, 100)]
    public decimal? Confidence { get; set; }
    
    public DateTime? ExtractedDate { get; set; }
    
    [StringLength(255)]
    public string? ExtractedVendor { get; set; }
    
    public string? Error { get; set; }
}

/// <summary>
/// DTO para payload enviado al webhook de n8n
/// </summary>
public class N8nWebhookPayloadDto
{
    public int ReportId { get; set; }
    public int ClientId { get; set; }
    public string ClientName { get; set; } = string.Empty;
    public int Month { get; set; }
    public int Year { get; set; }
    public List<N8nImageDto> Images { get; set; } = new();
    public string CallbackUrl { get; set; } = string.Empty;
}

/// <summary>
/// DTO para información de imagen enviada a n8n
/// </summary>
public class N8nImageDto
{
    public int ImageId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
}
