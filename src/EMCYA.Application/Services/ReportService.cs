using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Application.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ReportListDto>> GetReportsByClientAsync(int clientId, int? month, int? year, string? reportType)
    {
        var query = _db.Set<Report>()
            .Include(r => r.Client)
            .Where(r => r.ClientId == clientId);

        if (month.HasValue)
            query = query.Where(r => r.Month == month.Value);

        if (year.HasValue)
            query = query.Where(r => r.Year == year.Value);

        if (!string.IsNullOrEmpty(reportType))
            query = query.Where(r => r.ReportType == reportType);

        var reports = await query
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReportListDto
            {
                Id = r.Id,
                ClientId = r.ClientId,
                ClientName = r.Client.Company ?? $"{r.Client.FirstName} {r.Client.LastName}",
                ReportType = r.ReportType,
                Month = r.Month,
                Year = r.Year,
                CreatedAt = r.CreatedAt,
                Status = r.Status,
                Files = r.Files.Select(f => new ReportFileDto
                {
                    Id = f.Id,
                    ReportId = f.ReportId,
                    FileName = f.FileName,
                    Extension = f.Extension,
                    FilePath = f.FilePath,
                    UploadedAt = f.UploadedAt
                }).ToList()
            })
            .ToListAsync();

        return reports;
    }

    public async Task<ReportDetailDto?> GetReportByIdAsync(int id)
    {
        var report = await _db.Set<Report>()
            .Include(r => r.Client)
            .Include(r => r.Files)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (report is null) return null;

        return new ReportDetailDto
        {
            Id = report.Id,
            ClientId = report.ClientId,
            ClientName = report.Client.Company ?? $"{report.Client.FirstName} {report.Client.LastName}",
            ReportType = report.ReportType,
            Month = report.Month,
            Year = report.Year,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt,
            Status = report.Status,
            CreatedBy = report.CreatedBy,
            Files = report.Files.Select(f => new ReportFileDto
            {
                Id = f.Id,
                ReportId = f.ReportId,
                FileName = f.FileName,
                Extension = f.Extension,
                FilePath = f.FilePath,
                UploadedAt = f.UploadedAt
            }).ToList()
        };
    }

    public async Task<(bool success, string? error)> CreateAsync(ReportFormDto dto)
    {
        try
        {
            var report = new Report
            {
                ClientId = dto.ClientId,
                ReportType = dto.ReportType,
                Month = dto.Month,
                Year = dto.Year,
                CreatedAt = DateTime.UtcNow,
                Status = dto.Status,
                CreatedBy = "Admin" // TODO: Get from current user
            };

            _db.Set<Report>().Add(report);
            await _db.SaveChangesAsync();

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Error creating report: {ex.Message}");
        }
    }

    public async Task<(bool success, string? error)> UpdateAsync(ReportFormDto dto)
    {
        try
        {
            var report = await _db.Set<Report>().FindAsync(dto.Id);
            if (report is null)
                return (false, "Report not found");

            report.ReportType = dto.ReportType;
            report.Month = dto.Month;
            report.Year = dto.Year;
            report.Status = dto.Status;
            report.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Error updating report: {ex.Message}");
        }
    }

    public async Task<(bool success, string? error)> DeleteAsync(int id)
    {
        try
        {
            var report = await _db.Set<Report>().FindAsync(id);
            if (report is null)
                return (false, "Report not found");

            _db.Set<Report>().Remove(report);
            await _db.SaveChangesAsync();

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Error deleting report: {ex.Message}");
        }
    }

    public async Task<List<ReportTypeDto>> GetReportTypesAsync()
    {
        // For now return a static list
        // TODO: Move to database if dynamic configuration is required
        return await Task.FromResult(new List<ReportTypeDto>
        {
            new() { Code = "MONTHLY", Name = "Monthly Report" },
            new() { Code = "BONUS", Name = "Bonus" },
            new() { Code = "OVERTIME", Name = "Overtime" },
            new() { Code = "SETTLEMENT", Name = "Final Settlement" },
            new() { Code = "VACATION", Name = "Vacation" },
            new() { Code = "SICK_LEAVE", Name = "Sick Leave" },
            new() { Code = "OTHER", Name = "Other" }
        });
    }
}
