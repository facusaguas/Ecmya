namespace EMCYA.Domain.Entities;

public class Report
{
    public int Id { get; set; }
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public string ReportType { get; set; } = string.Empty;
    public int Month { get; set; }
    public int Year { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public string Status { get; set; } = "Nuevo";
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
    
    // Relationship with files
    public ICollection<ReportFile> Files { get; set; } = new List<ReportFile>();
}
