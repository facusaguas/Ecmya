using EMCYA.Application.Abstractions;
using EMCYA.Application.DTOs;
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
    private readonly IPdfImageExtractorService _pdfExtractor;
    
    // Extensiones permitidas (imágenes + PDF)
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tiff", ".tif", ".webp"
    };
    
    private static readonly HashSet<string> AllowedPdfExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf"
    };
    
    // Tamaño máximo: 20 MB por imagen, 50 MB por PDF
    private const long MaxImageFileSize = 20 * 1024 * 1024;
    private const long MaxPdfFileSize = 50 * 1024 * 1024;

    public VoucherImageService(
        AppDbContext db, 
        string webRootPath, 
        IConfiguration configuration,
        ILogger<VoucherImageService> logger,
        IPdfImageExtractorService pdfExtractor)
    {
        _db = db;
        _webRootPath = webRootPath;
        _logger = logger;
        _pdfExtractor = pdfExtractor;
        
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
                var validationError = ValidateFile(file);
                if (validationError != null)
                {
                    RollbackPhysicalFiles(savedPhysicalFiles);
                    return (false, validationError);
                }

                var extension = Path.GetExtension(file.FileName);
                var isPdf = AllowedPdfExtensions.Contains(extension);

                if (isPdf)
                {
                    // ===== PROCESAMIENTO DE PDF =====
                    _logger.LogInformation("Processing PDF file: {FileName}", file.FileName);

                    // Crear directorio temporal para extraer imágenes del PDF
                    var tempPdfDir = Path.Combine(
                        _uploadsPath,
                        clientId.ToString(),
                        year.ToString(),
                        month.ToString("D2"),
                        "temp_pdf_" + Guid.NewGuid().ToString("N")
                    );

                    try
                    {
                        Directory.CreateDirectory(tempPdfDir);

                        // Guardar el PDF temporalmente
                        var tempPdfPath = Path.Combine(tempPdfDir, file.FileName);
                        using (var stream = new FileStream(tempPdfPath, FileMode.Create, FileAccess.Write))
                        {
                            await file.CopyToAsync(stream);
                            await stream.FlushAsync();
                        }

                        savedPhysicalFiles.Add(tempPdfPath);

                        // Extraer imágenes del PDF
                        var baseNameWithoutExt = Path.GetFileNameWithoutExtension(file.FileName);
                        var extractedImages = await _pdfExtractor.ExtractImagesFromPdfAsync(
                            tempPdfPath,
                            tempPdfDir,
                            baseNameWithoutExt
                        );

                        if (extractedImages.Count == 0)
                        {
                            RollbackPhysicalFiles(savedPhysicalFiles);
                            return (false, $"No se pudieron extraer imágenes del PDF '{file.FileName}'. El PDF podría estar vacío o corrupto.");
                        }

                        _logger.LogInformation("Extracted {Count} images from PDF: {FileName}",
                            extractedImages.Count, file.FileName);

                        // Mover las imágenes extraídas al directorio final
                        var finalImagesDir = Path.Combine(
                            _uploadsPath,
                            clientId.ToString(),
                            year.ToString(),
                            month.ToString("D2"),
                            "images"
                        );

                        if (!Directory.Exists(finalImagesDir))
                        {
                            Directory.CreateDirectory(finalImagesDir);
                        }

                        var pageNumber = 1;
                        foreach (var extractedImagePath in extractedImages)
                        {
                            try
                            {
                                var extractedFileName = Path.GetFileName(extractedImagePath);
                                var extractedExtension = Path.GetExtension(extractedImagePath);
                                var uniqueFileName = $"{baseNameWithoutExt}_page{pageNumber}_{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}{extractedExtension}";
                                var finalImagePath = Path.Combine(finalImagesDir, uniqueFileName);

                                // Mover imagen extraída al directorio final
                                File.Move(extractedImagePath, finalImagePath);
                                savedPhysicalFiles.Add(finalImagePath);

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

                                // Crear registro en BD para cada imagen extraída
                                var voucherImage = new VoucherImage
                                {
                                    VoucherReportId = reportId,
                                    FileName = $"{file.FileName} - Página {pageNumber}",
                                    Extension = extractedExtension,
                                    FilePath = relativePath,
                                    UploadedAt = DateTime.UtcNow,
                                    IsFromPdf = true,
                                    SourcePdfFileName = file.FileName,
                                    PdfPageNumber = pageNumber
                                };

                                savedImages.Add(voucherImage);
                                pageNumber++;

                                _logger.LogDebug("Moved extracted image from PDF page {Page}: {Path}",
                                    voucherImage.PdfPageNumber, finalImagePath);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Error processing extracted image: {Path}", extractedImagePath);
                                RollbackPhysicalFiles(savedPhysicalFiles);
                                return (false, $"Error procesando imagen extraída del PDF: {ex.Message}");
                            }
                        }

                        // Limpiar directorio temporal (eliminar PDF temporal)
                        try
                        {
                            if (File.Exists(tempPdfPath))
                            {
                                File.Delete(tempPdfPath);
                            }
                            if (Directory.Exists(tempPdfDir))
                            {
                                Directory.Delete(tempPdfDir, true);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Could not clean up temporary PDF directory: {Dir}", tempPdfDir);
                        }

                        _logger.LogInformation("Successfully processed PDF '{FileName}' with {Count} pages",
                            file.FileName, extractedImages.Count);
                    }
                    catch (Exception ex)
                    {
                        RollbackPhysicalFiles(savedPhysicalFiles);
                        _logger.LogError(ex, "Error processing PDF: {FileName}", file.FileName);
                        return (false, $"Error procesando PDF '{file.FileName}': {ex.Message}");
                    }
                }
                else
                {
                    // ===== PROCESAMIENTO DE IMAGEN NORMAL =====
                    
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
                        UploadedAt = DateTime.UtcNow,
                        IsFromPdf = false
                    };

                    savedImages.Add(voucherImage);
                }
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

    public async Task<VoucherImageDto?> GetImageByIdAsync(int imageId)
    {
        var image = await _db.Set<VoucherImage>().FindAsync(imageId);
        if (image == null)
            return null;

        return new VoucherImageDto
        {
            Id = image.Id,
            VoucherReportId = image.VoucherReportId,
            FileName = image.FileName,
            Extension = image.Extension,
            FilePath = image.FilePath,
            UploadedAt = image.UploadedAt,
            IsFromPdf = image.IsFromPdf,
            SourcePdfFileName = image.SourcePdfFileName,
            PdfPageNumber = image.PdfPageNumber,
            AiExtractedTotal = image.AiExtractedTotal,
            AiExtractedDate = image.AiExtractedDate,
            AiExtractedVendor = image.AiExtractedVendor,
            AiConfidence = image.AiConfidence,
            AiProcessingError = image.AiProcessingError,
            ProcessData = image.ProcessData
        };
    }

    private string? ValidateFile(IFormFile file)
    {
        if (file.Length == 0)
            return "El archivo está vacío";

        var extension = Path.GetExtension(file.FileName);
        
        // Validar si es una imagen
        if (!string.IsNullOrEmpty(extension) && AllowedImageExtensions.Contains(extension))
        {
            if (file.Length > MaxImageFileSize)
                return $"La imagen '{file.FileName}' excede el tamaño máximo permitido de 20 MB";

            // Validar que es realmente una imagen (content type)
            if (!file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                return $"El archivo '{file.FileName}' no es una imagen válida";

            return null;
        }
        
        // Validar si es un PDF
        if (!string.IsNullOrEmpty(extension) && AllowedPdfExtensions.Contains(extension))
        {
            if (file.Length > MaxPdfFileSize)
                return $"El PDF '{file.FileName}' excede el tamaño máximo permitido de 50 MB";

            // Validar que es realmente un PDF (content type)
            if (!file.ContentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase))
                return $"El archivo '{file.FileName}' no es un PDF válido";

            return null;
        }

        // Si no es imagen ni PDF, rechazar
        var allowedExtensions = AllowedImageExtensions.Union(AllowedPdfExtensions);
        return $"La extensión '{extension}' no está permitida. Solo se permiten imágenes ({string.Join(", ", AllowedImageExtensions)}) y archivos PDF";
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
