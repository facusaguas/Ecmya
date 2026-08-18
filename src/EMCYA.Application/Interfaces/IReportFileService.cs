using Microsoft.AspNetCore.Http;

namespace EMCYA.Application.Interfaces;

public interface IReportFileService
{
    /// <summary>
    /// Saves uploaded files to disk and creates database records
    /// </summary>
    /// <param name="reportId">The ID of the report these files belong to</param>
    /// <param name="clientId">The client ID for organizing folder structure</param>
    /// <param name="year">Year for organizing folder structure</param>
    /// <param name="month">Month for organizing folder structure</param>
    /// <param name="reportType">Report type for organizing folder structure</param>
    /// <param name="files">The uploaded files</param>
    /// <returns>Success status and error message if any</returns>
    Task<(bool success, string? error)> SaveFilesAsync(int reportId, int clientId, int year, int month, string reportType, List<IFormFile> files);

    /// <summary>
    /// Deletes all files associated with a report (both from disk and database)
    /// </summary>
    /// <param name="reportId">The ID of the report</param>
    /// <returns>Success status and error message if any</returns>
    Task<(bool success, string? error)> DeleteFilesByReportIdAsync(int reportId);

    /// <summary>
    /// Deletes a specific file (both from disk and database)
    /// </summary>
    /// <param name="fileId">The ID of the file to delete</param>
    /// <returns>Success status and error message if any</returns>
    Task<(bool success, string? error)> DeleteFileAsync(int fileId);

    /// <summary>
    /// Gets the physical path for a file
    /// </summary>
    /// <param name="fileId">The ID of the file</param>
    /// <returns>The physical path or null if not found</returns>
    Task<string?> GetFilePhysicalPathAsync(int fileId);
}
