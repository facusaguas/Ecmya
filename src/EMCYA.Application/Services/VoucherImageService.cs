using EMCYA.Application.Interfaces;
using EMCYA.Domain.Entities;
using EMCYA.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EMCYA.Application.Services;

public class VoucherImageService : IVoucherImageService
{
    private readonly AppDbContext _db;
    private readonly string _uploadsPath;
    private readonly string _webRootPath;
    private readonly bool _useDockerVolume;
    private readonly ILogger<VoucherImageService> _logger;
    
    // Extensiones permitidas (solo imágenes)
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tiff", ".tif", ".webp"
    };
    
    // Tamaño máximo: 20 MB por imagen
    private const long MaxFileSize = 20 * 1024 * 1024;

    public VoucherImageService(
        AppDbContext db, 
        string webRootPath, 
        IConfiguration configuration,
        ILogger<VoucherImageService> logger)
    {
        _db = db;
        _webRootPath = webRootPath;
        _logger = logger;
        
        // Leer configuración
        var storagePath = configuration["FileUpload:VoucherStoragePath"];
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
            _uploadsPath = Path.Combine(webRootPath, "uploads", "vouchers");
        }
        
        _logger.LogInformation("VoucherImageService initialized. Storage path: {Path}, UseDocker: {UseDocker}", 
            _uploadsPath, _useDockerVolume);
    }

    public async Task<(bool success, string? error)> SaveImagesAsync(
        int reportId, 
        int clientId, 
        int year, 
        int month, 
        List<IFormFile> files)
    {
        if (files == null || files.Count == 0)
            return (false, "Debe subir al menos una imagen de comprobante");

        var savedPhysicalFiles = new List<string>();

        try
        {
            _logger.LogInformation("Saving {Count} images for voucher report {ReportId}", 
                files.Count, reportId);

            // Validar nombres duplicados en los archivos a subir
            var duplicatesInUpload = files
                .GroupBy(f => f.FileName, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicatesInUpload.Any())
            {
                return (false, $"Imágenes duplicadas detectadas: {string.Join(", ", duplicatesInUpload)}. Por favor, elimine los duplicados.");
            }

            // Validar nombres duplicados con imágenes ya existentes
            var existingFileNames = await _db.Set<VoucherImage>()
                .Where(vi => vi.VoucherReportId == reportId)
                .Select(vi => vi.FileName)
                .ToListAsync();

            var duplicatesWithExisting = files
                .Where(f => existingFileNames.Contains(f.FileName, StringComparer.OrdinalIgnoreCase))
                .Select(f => f.FileName)
                .ToList();

            if (duplicatesWithExisting.Any())
            {
                return (false, $"Las siguientes imágenes ya existen: {string.Join(", ", duplicatesWithExisting)}. Use nombres diferentes.");
            }

            var savedImages = new List<VoucherImage>();

            // Verificar que webRootPath existe
            if (string.IsNullOrEmpty(_webRootPath) || !Directory.Exists(_webRootPath))
            {
                return (false, $"WebRootPath no válido o no existe: '{_webRootPath}'");
            }

            foreach (var file in files)
            {
                // Validar archivo
                var validationError = ValidateImage(file);
                if (validationError != null)
                {
                    RollbackPhysicalFiles(savedPhysicalFiles);
                    return (false, validationError);
                }

                // Crear estructura de directorios: uploads/vouchers/{clientId}/{year}/{month}/images
                var directoryPath = Path.Combine(
                    _uploadsPath, 
                    clientId.ToString(), 
                    year.ToString(), 
                    month.ToString("D2"),
                    "images"
                );
                
                try
                {
                    if (!Directory.Exists(directoryPath))
                    {
                        Directory.CreateDirectory(directoryPath);
                        _logger.LogInformation("Created directory: {Path}", directoryPath);
                    }
                }
                catch (Exception ex)
                {
                    RollbackPhysicalFiles(savedPhysicalFiles);
                    return (false, $"Error creando directorio '{directoryPath}': {ex.Message}");
                }

                // Generar nombre único
                var extension = Path.GetExtension(file.FileName);
                var originalFileName = Path.GetFileNameWithoutExtension(file.FileName);
                var uniqueFileName = $"{originalFileName}_{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}{extension}";
                var physicalPath = Path.Combine(directoryPath, uniqueFileName);

                // Guardar archivo en disco
                try
                {
                    using (var stream = new FileStream(physicalPath, FileMode.Create, FileAccess.Write))
                    {
                        await file.CopyToAsync(stream);
                        await stream.FlushAsync();
                    }

                    if (!File.Exists(physicalPath))
                    {
                        RollbackPhysicalFiles(savedPhysicalFiles);
                        return (false, $"Error: La imagen no se guardó correctamente en '{physicalPath}'");
                    }

                    savedPhysicalFiles.Add(physicalPath);
                    _logger.LogDebug("Saved image to disk: {Path}", physicalPath);
                }
                catch (Exception ex)
                {
                    RollbackPhysicalFiles(savedPhysicalFiles);
                    return (false, $"Error guardando imagen '{file.FileName}': {ex.Message}");
                }

                // Crear ruta relativa para BD
                string relativePath;
                if (_useDockerVolume)
                {
                    relativePath = $"/vouchers/{clientId}/{year}/{month:D2}/images/{uniqueFileName}";
                }
                else
                {
                    relativePath = $"/uploads/vouchers/{clientId}/{year}/{month:D2}/images/{uniqueFileName}";
                }

                // Crear registro en BD
                var voucherImage = new VoucherImage
                {
                    VoucherReportId = reportId,
                    FileName = file.FileName,
                    Extension = extension,
                    FilePath = relativePath,
                    UploadedAt = DateTime.UtcNow
                };

                savedImages.Add(voucherImage);
            }

            // Guardar en base de datos
            try
            {
                _db.Set<VoucherImage>().AddRange(savedImages);
                await _db.SaveChangesAsync();
                
                _logger.LogInformation("Successfully saved {Count} images to database for report {ReportId}", 
                    savedImages.Count, reportId);
            }
            catch (Exception ex)
            {
                RollbackPhysicalFiles(savedPhysicalFiles);
                _logger.LogError(ex, "Error saving images to database");
                return (false, $"Error guardando registros en base de datos: {ex.Message}");
            }

            return (true, null);
        }
        catch (Exception ex)
        {
            RollbackPhysicalFiles(savedPhysicalFiles);
            _logger.LogError(ex, "Unexpected error saving images");
            return (false, $"Error inesperado: {ex.Message}");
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
                    _logger.LogDebug("Rolled back file: {Path}", path);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to rollback file: {Path}", path);
            }
        }
    }

    public async Task<(bool success, string? error)> DeleteImagesByReportIdAsync(int reportId)
    {
        try
        {
            var images = await _db.Set<VoucherImage>()
                .Where(vi => vi.VoucherReportId == reportId)
                .ToListAsync();

            _logger.LogInformation("Deleting {Count} images for report {ReportId}", 
                images.Count, reportId);

            foreach (var image in images)
            {
                DeletePhysicalFile(image.FilePath);
            }

            _db.Set<VoucherImage>().RemoveRange(images);
            await _db.SaveChangesAsync();

            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting images for report {ReportId}", reportId);
            return (false, $"Error eliminando imágenes: {ex.Message}");
        }
    }

    public async Task<(bool success, string? error)> DeleteImageAsync(int imageId)
    {
        try
        {
            var image = await _db.Set<VoucherImage>().FindAsync(imageId);
            if (image == null)
                return (false, "Imagen no encontrada");

            DeletePhysicalFile(image.FilePath);

            _db.Set<VoucherImage>().Remove(image);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Deleted image {ImageId}", imageId);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting image {ImageId}", imageId);
            return (false, $"Error eliminando imagen: {ex.Message}");
        }
    }

    public async Task<string?> GetImagePhysicalPathAsync(int imageId)
    {
        var image = await _db.Set<VoucherImage>().FindAsync(imageId);
        if (image == null)
            return null;

        string physicalPath;
        
        if (_useDockerVolume)
        {
            var relativePart = image.FilePath.TrimStart('/').Replace("vouchers/", "");
            physicalPath = Path.Combine(_uploadsPath, relativePart.Replace('/', Path.DirectorySeparatorChar));
        }
        else
        {
            physicalPath = Path.Combine(_webRootPath, image.FilePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        }
        
        return File.Exists(physicalPath) ? physicalPath : null;
    }

    private string? ValidateImage(IFormFile file)
    {
        if (file.Length == 0)
            return "El archivo está vacío";

        if (file.Length > MaxFileSize)
            return $"La imagen '{file.FileName}' excede el tamaño máximo permitido de 20 MB";

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(extension) || !AllowedExtensions.Contains(extension))
            return $"La extensión '{extension}' no está permitida. Solo se permiten imágenes: {string.Join(", ", AllowedExtensions)}";

        // Validar que es realmente una imagen (content type)
        if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            return $"El archivo '{file.FileName}' no es una imagen válida";

        return null;
    }

    private void DeletePhysicalFile(string relativePath)
    {
        try
        {
            string physicalPath;
            
            if (_useDockerVolume)
            {
                var relativePart = relativePath.TrimStart('/').Replace("vouchers/", "");
                physicalPath = Path.Combine(_uploadsPath, relativePart.Replace('/', Path.DirectorySeparatorChar));
            }
            else
            {
                physicalPath = Path.Combine(_webRootPath, relativePath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            }
            
            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
                _logger.LogDebug("Deleted physical file: {Path}", physicalPath);
            }
            else
            {
                _logger.LogWarning("Physical file not found: {Path}", physicalPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting physical file: {Path}", relativePath);
        }
    }
}
