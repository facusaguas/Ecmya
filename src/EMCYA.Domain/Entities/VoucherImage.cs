namespace EMCYA.Domain.Entities;

/// <summary>
/// Imagen de comprobante con datos extraídos por IA
/// </summary>
public class VoucherImage
{
    public int Id { get; set; }
    public int VoucherReportId { get; set; }
    public VoucherReport VoucherReport { get; set; } = null!;
    public string FileName { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    
    // Datos extraídos por IA
    public decimal? AiExtractedTotal { get; set; }
    public decimal? AiConfidence { get; set; } // Porcentaje de confianza 0-100
    public DateTime? AiExtractedDate { get; set; }
    public string? AiExtractedVendor { get; set; }
    public string? AiProcessingError { get; set; }
}
