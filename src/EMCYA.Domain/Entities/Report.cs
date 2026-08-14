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
    public string Status { get; set; } = "Pending";
    public string? CreatedBy { get; set; }
    
    // Relationship with files
    public ICollection<ReportFile> Files { get; set; } = new List<ReportFile>();
}
