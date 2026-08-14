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

    [Required(ErrorMessage = "Client is required")]
    public int ClientId { get; set; }

    [Required(ErrorMessage = "Report type is required")]
    [StringLength(50, ErrorMessage = "Report type cannot exceed 50 characters")]
    public string ReportType { get; set; } = string.Empty;

    [Required(ErrorMessage = "Month is required")]
    [Range(1, 12, ErrorMessage = "Month must be between 1 and 12")]
    public int Month { get; set; }

    [Required(ErrorMessage = "Year is required")]
    [Range(2000, 2100, ErrorMessage = "Year must be between 2000 and 2100")]
    public int Year { get; set; }

    [Required(ErrorMessage = "Status is required")]
    [StringLength(20, ErrorMessage = "Status cannot exceed 20 characters")]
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

