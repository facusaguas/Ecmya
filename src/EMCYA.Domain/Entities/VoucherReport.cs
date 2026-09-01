namespace EMCYA.Domain.Entities;

/// <summary>
/// Reporte de comprobantes para procesamiento con IA
/// </summary>
public class VoucherReport
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public int Month { get; set; }
    public int Year { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public string Status { get; set; } = "Nuevo"; // Nuevo, Procesando, Completado, Error
    public string? CreatedBy { get; set; }
    
    // Información del procesamiento con IA
    public int TotalImagesUploaded { get; set; }
    public int TotalImagesProcessed { get; set; }
    public DateTime? ProcessingStartedAt { get; set; }
    public DateTime? ProcessingCompletedAt { get; set; }
    
    // Resultado del procesamiento
    public string? ExcelFilePath { get; set; }
    public decimal? TotalAmount { get; set; }
    
    // Webhook n8n
    public bool N8nWebhookTriggered { get; set; }
    public string? N8nResponseData { get; set; } // JSON serializado
    
    // Relación con imágenes
    public ICollection<VoucherImage> Images { get; set; } = new List<VoucherImage>();
}
