using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EMCYA.Application.Services;

public class ReportFileService : IReportFileService
{
    private readonly AppDbContext _db;
    private readonly string _uploadsPath;
    private readonly string _webRootPath;
    private readonly bool _useDockerVolume;
    
    // Allowed file extensions
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".xlsx", ".xls", ".docx", ".doc", ".txt", ".csv", ".jpg", ".jpeg", ".png"
    };
    
    // Maximum file size: 10 MB
    private const long MaxFileSize = 10 * 1024 * 1024;

    public ReportFileService(AppDbContext db, string webRootPath, IConfiguration configuration)
    {
        _db = db;
        _webRootPath = webRootPath;
        
        // Leer configuración
        var storagePath = configuration["FileUpload:StoragePath"];
        _useDockerVolume = configuration.GetValue<bool>("FileUpload:UseDockerVolume", false);
        
        // Determinar la ruta de almacenamiento
        if (_useDockerVolume && !string.IsNullOrEmpty(storagePath))
        {
            // Usar volumen de Docker en producción
            _uploadsPath = storagePath;
        }
        else
        {
            // Usar wwwroot en desarrollo local
            _uploadsPath = Path.Combine(webRootPath, "uploads", "reports");
        }
    }

    public async Task<(bool success, string? error)> SaveFilesAsync(
        int reportId, 
        int clientId, 
        int year, 
        int month, 
        string reportType,
        List<IFormFile> files)
    {
        if (files == null || files.Count == 0)
            return (true, null);

        var savedPhysicalFiles = new List<string>(); // Track saved files for rollback

        try
        {
            // Validar nombres duplicados en los archivos a subir
            var duplicatesInUpload = files
                .GroupBy(f => f.FileName, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicatesInUpload.Any())
            {
                return (false, $"Archivos duplicados detectados: {string.Join(", ", duplicatesInUpload)}. Por favor, elimine los duplicados.");
            }

            // Validar nombres duplicados con archivos ya existentes en el reporte
            var existingFileNames = await _db.Set<ReportFile>()
                .Where(rf => rf.ReportId == reportId)
                .Select(rf => rf.FileName)
                .ToListAsync();

            var duplicatesWithExisting = files
                .Where(f => existingFileNames.Contains(f.FileName, StringComparer.OrdinalIgnoreCase))
                .Select(f => f.FileName)
                .ToList();

            if (duplicatesWithExisting.Any())
            {
                return (false, $"Los siguientes archivos ya existen en el reporte: {string.Join(", ", duplicatesWithExisting)}. Por favor, elimine primero los archivos existentes o use un nombre diferente.");
            }

            var savedFiles = new List<ReportFile>();

            // Verify webRootPath exists
            if (string.IsNullOrEmpty(_webRootPath) || !Directory.Exists(_webRootPath))
            {
                return (false, $"WebRootPath no válido o no existe: '{_webRootPath}'");
            }

            foreach (var file in files)
            {
                // Validate file
                var validationError = ValidateFile(file);
                if (validationError != null)
                {
                    // Rollback: delete already saved physical files
                    RollbackPhysicalFiles(savedPhysicalFiles);
                    return (false, validationError);
                }

                // Create directory structure: uploads/reports/{clientId}/{year}/{month}/{reportType}
                var directoryPath = Path.Combine(
                    _uploadsPath, 
                    clientId.ToString(), 
                    year.ToString(), 
                    month.ToString("D2"),
                    reportType
                );
                
                try
                {
                    if (!Directory.Exists(directoryPath))
                    {
                        Directory.CreateDirectory(directoryPath);
                    }
                }
                catch (Exception ex)
                {
                    RollbackPhysicalFiles(savedPhysicalFiles);
                    return (false, $"Error creando directorio '{directoryPath}': {ex.Message}");
                }

                // Generate unique filename to avoid conflicts
                var extension = Path.GetExtension(file.FileName);
                var originalFileName = Path.GetFileNameWithoutExtension(file.FileName);
                var uniqueFileName = $"{originalFileName}_{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}{extension}";
                var physicalPath = Path.Combine(directoryPath, uniqueFileName);

                // Save file to disk
                try
                {
                    using (var stream = new FileStream(physicalPath, FileMode.Create, FileAccess.Write))
                    {
                        await file.CopyToAsync(stream);
                        await stream.FlushAsync();
                    }

                    // Verify file was actually written
                    if (!File.Exists(physicalPath))
                    {
                        RollbackPhysicalFiles(savedPhysicalFiles);
                        return (false, $"Error: El archivo no se guardó correctamente en '{physicalPath}'");
                    }

                    savedPhysicalFiles.Add(physicalPath);
                }
                catch (Exception ex)
                {
                    RollbackPhysicalFiles(savedPhysicalFiles);
                    return (false, $"Error guardando archivo físico '{file.FileName}': {ex.Message}");
                }

                // Create relative path for database
                // En Docker: /reportes/{clientId}/{year}/{month}/{reportType}/{filename}
                // En local: /uploads/reports/{clientId}/{year}/{month}/{reportType}/{filename}
                string relativePath;
                if (_useDockerVolume)
                {
                    relativePath = $"/reportes/{clientId}/{year}/{month:D2}/{reportType}/{uniqueFileName}";
                }
                else
                {
                    relativePath = $"/uploads/reports/{clientId}/{year}/{month:D2}/{reportType}/{uniqueFileName}";
                }

                // Create database record
                var reportFile = new ReportFile
                {
                    ReportId = reportId,
                    FileName = file.FileName,
                    Extension = extension,
                    FilePath = relativePath,
                    UploadedAt = DateTime.UtcNow
                };

                savedFiles.Add(reportFile);
            }

            // Save all files to database
            try
            {
                _db.Set<ReportFile>().AddRange(savedFiles);
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                // Rollback physical files if database save fails
                RollbackPhysicalFiles(savedPhysicalFiles);
                return (false, $"Error guardando registros en base de datos: {ex.Message}");
            }

            return (true, null);
        }
        catch (Exception ex)
        {
            RollbackPhysicalFiles(savedPhysicalFiles);
            return (false, $"Error inesperado: {ex.Message} | StackTrace: {ex.StackTrace}");
        }
    }

    private void RollbackPhysicalFiles(List<string> filePaths)
    {
        foreach (var path in filePaths)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch
            {
                // Ignore rollback errors
            }
        }
    }

    public async Task<(bool success, string? error)> DeleteFilesByReportIdAsync(int reportId)
    {
        try
        {
            var files = await _db.Set<ReportFile>()
                .Where(f => f.ReportId == reportId)
                .ToListAsync();

            foreach (var file in files)
            {
                // Delete physical file
                DeletePhysicalFile(file.FilePath);
            }

            // Database records will be deleted by CASCADE when report is deleted
            // But if called independently, delete them explicitly
            _db.Set<ReportFile>().RemoveRange(files);
            await _db.SaveChangesAsync();

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Error deleting files: {ex.Message}");
        }
    }

    public async Task<(bool success, string? error)> DeleteFileAsync(int fileId)
    {
        try
        {
            var file = await _db.Set<ReportFile>().FindAsync(fileId);
            if (file == null)
                return (false, "File not found");

            // Delete physical file
            DeletePhysicalFile(file.FilePath);

            // Delete database record
            _db.Set<ReportFile>().Remove(file);
            await _db.SaveChangesAsync();

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"Error deleting file: {ex.Message}");
        }
    }

    public async Task<string?> GetFilePhysicalPathAsync(int fileId)
    {
        var file = await _db.Set<ReportFile>().FindAsync(fileId);
        if (file == null)
            return null;

        string physicalPath;
        
        if (_useDockerVolume)
        {
            // En Docker, el path en BD es /reportes/... y _uploadsPath es /data/clientes/reportes
            // Remover el prefijo /reportes/ y usar _uploadsPath directamente
            var relativePart = file.FilePath.TrimStart('/').Replace("reportes/", "");
            physicalPath = Path.Combine(_uploadsPath, relativePart.Replace('/', Path.DirectorySeparatorChar));
        }
        else
        {
            // En local, usar wwwroot como base
            physicalPath = Path.Combine(_webRootPath, file.FilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        }
        
        return File.Exists(physicalPath) ? physicalPath : null;
    }

    private string? ValidateFile(IFormFile file)
    {
        if (file.Length == 0)
            return "El archivo está vacío";

        if (file.Length > MaxFileSize)
            return $"El archivo '{file.FileName}' excede el tamaño máximo permitido de 10 MB";

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
            return $"La extensión del archivo '{file.FileName}' no está permitida. Extensiones permitidas: {string.Join(", ", AllowedExtensions)}";

        return null;
    }

    private void DeletePhysicalFile(string relativePath)
    {
        try
        {
            string physicalPath;
            
            if (_useDockerVolume)
            {
                // En Docker
                var relativePart = relativePath.TrimStart('/').Replace("reportes/", "");
                physicalPath = Path.Combine(_uploadsPath, relativePart.Replace('/', Path.DirectorySeparatorChar));
            }
            else
            {
                // En local
                physicalPath = Path.Combine(_webRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            }
            
            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
            }
        }
        catch
        {
            // Log error but don't throw - database cleanup should continue
        }
    }
}
