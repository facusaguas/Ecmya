using System.ComponentModel.DataAnnotations.Schema;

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
    
    // Información sobre origen del archivo
    [Column("is_from_pdf")]
    public bool IsFromPdf { get; set; } // Indica si esta imagen fue extraída de un PDF
    
    [Column("source_pdf_file_name")]
    public string? SourcePdfFileName { get; set; } // Nombre del PDF original
    
    [Column("pdf_page_number")]
    public int? PdfPageNumber { get; set; } // Número de página del PDF (1-based)
    
    // Datos extraídos por IA
    public decimal? AiExtractedTotal { get; set; }
    public decimal? AiConfidence { get; set; } // Porcentaje de confianza 0-100
    public DateTime? AiExtractedDate { get; set; }
    public string? AiExtractedVendor { get; set; }
    public string? AiProcessingError { get; set; }
    
    // JSON completo de la respuesta de Gemini
    [Column("process_data")]
    public string? ProcessData { get; set; } // JSONB almacenado como string
}
