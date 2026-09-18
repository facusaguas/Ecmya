using EMCYA.Application.Abstractions;
using Docnet.Core;
using Docnet.Core.Models;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Xobject;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using System.Drawing;
using System.Drawing.Imaging;

namespace EMCYA.Application.Services;

/// <summary>
/// Servicio para extraer imágenes de archivos PDF usando iText7
/// </summary>
public class PdfImageExtractorService : IPdfImageExtractorService
{
    private readonly ILogger<PdfImageExtractorService> _logger;

    public PdfImageExtractorService(ILogger<PdfImageExtractorService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Extrae todas las páginas de un PDF como imágenes
    /// </summary>
    public async Task<List<string>> ExtractImagesFromPdfAsync(
        string pdfPath, 
        string outputDirectory, 
        string baseFileName)
    {
        if (!File.Exists(pdfPath))
            throw new FileNotFoundException($"PDF file not found: {pdfPath}");

        if (!Directory.Exists(outputDirectory))
            Directory.CreateDirectory(outputDirectory);

        var extractedImages = new List<string>();

        try
        {
            _logger.LogInformation("Extracting images from PDF: {PdfPath}", pdfPath);

            // Estrategia 1: Intentar extraer imágenes embebidas del PDF
            var embeddedImages = await ExtractEmbeddedImagesAsync(pdfPath, outputDirectory, baseFileName);
            
            if (embeddedImages.Count > 0)
            {
                _logger.LogInformation("Extracted {Count} embedded images from PDF", embeddedImages.Count);
                return embeddedImages;
            }

            // Estrategia 2: Si no hay imágenes embebidas, renderizar cada página como imagen
            _logger.LogInformation("No embedded images found, will render PDF pages as images");
            var renderedImages = await RenderPdfPagesAsImagesAsync(pdfPath, outputDirectory, baseFileName);
            
            _logger.LogInformation("Rendered {Count} pages from PDF as images", renderedImages.Count);
            return renderedImages;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting images from PDF: {PdfPath}", pdfPath);
            throw;
        }
    }

    /// <summary>
    /// Extrae imágenes embebidas en el PDF
    /// </summary>
    private async Task<List<string>> ExtractEmbeddedImagesAsync(
        string pdfPath, 
        string outputDirectory, 
        string baseFileName)
    {
        var extractedImages = new List<string>();

        await Task.Run(() =>
        {
            using var pdfReader = new PdfReader(pdfPath);
            using var pdfDocument = new PdfDocument(pdfReader);

            var imageCounter = 1;

            for (int pageNum = 1; pageNum <= pdfDocument.GetNumberOfPages(); pageNum++)
            {
                var page = pdfDocument.GetPage(pageNum);
                var resources = page.GetResources();
                var xObjectNames = resources.GetResourceNames();

                foreach (var name in xObjectNames)
                {
                    var xObject = resources.GetResource(name);

                    if (xObject is PdfStream stream)
                    {
                        var subtype = stream.GetAsName(PdfName.Subtype);

                        if (PdfName.Image.Equals(subtype))
                        {
                            try
                            {
                                var imageXObject = new PdfImageXObject(stream);
                                var imageBytes = imageXObject.GetImageBytes();

                                // Determinar extensión basada en el filtro
                                var extension = DetermineImageExtension(stream);
                                var outputPath = Path.Combine(
                                    outputDirectory,
                                    $"{baseFileName}_page{pageNum}_img{imageCounter}{extension}"
                                );

                                File.WriteAllBytes(outputPath, imageBytes);
                                extractedImages.Add(outputPath);

                                _logger.LogDebug("Extracted embedded image: {Path}", outputPath);
                                imageCounter++;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Could not extract image from page {PageNum}", pageNum);
                            }
                        }
                    }
                }
            }
        });

        return extractedImages;
    }

    /// <summary>
    /// Renderiza cada página del PDF como una imagen PNG usando Docnet.Core
    /// </summary>
    private async Task<List<string>> RenderPdfPagesAsImagesAsync(
        string pdfPath, 
        string outputDirectory, 
        string baseFileName)
    {
        var renderedImages = new List<string>();

        await Task.Run(() =>
        {
            try
            {
                _logger.LogInformation("Attempting to render PDF using Docnet.Core: {PdfPath}", pdfPath);
                
                // Crear la biblioteca de Docnet
                using var library = DocLib.Instance;
                
                _logger.LogDebug("Docnet library initialized successfully");
                
                // Cargar el PDF
                using var docReader = library.GetDocReader(pdfPath, new PageDimensions(1024 * 3, 1024 * 4));
                var pageCount = docReader.GetPageCount();

                if (pageCount == 0)
                {
                    _logger.LogWarning("PDF has 0 pages: {PdfPath}", pdfPath);
                    throw new InvalidOperationException($"El PDF '{Path.GetFileName(pdfPath)}' no contiene páginas.");
                }

                _logger.LogInformation("Successfully loaded PDF with {PageCount} pages: {PdfPath}", 
                    pageCount, pdfPath);

                for (int pageIndex = 0; pageIndex < pageCount; pageIndex++)
                {
                    try
                    {
                        _logger.LogDebug("Rendering page {PageNum} of {TotalPages}", 
                            pageIndex + 1, pageCount);
                        
                        using var pageReader = docReader.GetPageReader(pageIndex);
                        
                        var outputPath = Path.Combine(
                            outputDirectory,
                            $"{baseFileName}_page{pageIndex + 1}.png"
                        );

                        // Obtener dimensiones de la página
                        var width = pageReader.GetPageWidth();
                        var height = pageReader.GetPageHeight();

                        _logger.LogDebug("Page dimensions: {Width}x{Height}", width, height);

                        if (width <= 0 || height <= 0)
                        {
                            _logger.LogWarning("Invalid page dimensions for page {PageNum}: {Width}x{Height}", 
                                pageIndex + 1, width, height);
                            continue;
                        }

                        // Renderizar la página como bytes RGBA
                        var rawBytes = pageReader.GetImage();
                        
                        if (rawBytes == null || rawBytes.Length == 0)
                        {
                            _logger.LogWarning("No image data returned for page {PageNum}", pageIndex + 1);
                            continue;
                        }

                        _logger.LogDebug("Retrieved {ByteCount} bytes of image data for page {PageNum}", 
                            rawBytes.Length, pageIndex + 1);

                        var imageInfo = new SKImageInfo(width, height, SKColorType.Bgra8888);

                        // Crear imagen SkiaSharp desde bytes
                        using var surface = SKSurface.Create(imageInfo);
                        
                        if (surface == null)
                        {
                            _logger.LogWarning("Failed to create SkiaSharp surface for page {PageNum}", pageIndex + 1);
                            continue;
                        }

                        var canvas = surface.Canvas;
                        
                        // Copiar datos de píxeles
                        using var pixmap = surface.PeekPixels();
                        System.Runtime.InteropServices.Marshal.Copy(rawBytes, 0, pixmap.GetPixels(), rawBytes.Length);

                        // Guardar como PNG
                        using var image = surface.Snapshot();
                        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
                        using var stream = File.OpenWrite(outputPath);
                        data.SaveTo(stream);

                        renderedImages.Add(outputPath);
                        
                        _logger.LogDebug("Successfully rendered PDF page {PageNum} to: {Path}", 
                            pageIndex + 1, outputPath);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error rendering page {PageNum} from PDF: {PdfPath}", 
                            pageIndex + 1, pdfPath);
                        // Continuar con la siguiente página en lugar de fallar completamente
                    }
                }

                if (renderedImages.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"No se pudo renderizar ninguna página del PDF '{Path.GetFileName(pdfPath)}'. " +
                        "El PDF podría estar corrupto o protegido.");
                }

                _logger.LogInformation("Successfully rendered {Count}/{Total} pages from PDF", 
                    renderedImages.Count, pageCount);
            }
            catch (DllNotFoundException dllEx)
            {
                _logger.LogError(dllEx, 
                    "Docnet.Core library not found. PDFium native library may be missing. " +
                    "Install 'Docnet.Core' NuGet package or ensure PDFium DLL is available.");
                
                throw new InvalidOperationException(
                    "Falta la librería nativa de PDFium. Contacte al administrador del sistema.", 
                    dllEx);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading or rendering PDF with Docnet: {PdfPath}. " +
                    "Error: {Message}", pdfPath, ex.Message);
                throw;
            }
        });

        return renderedImages;
    }

    /// <summary>
    /// Convierte una página específica del PDF a imagen usando Docnet.Core
    /// </summary>
    public async Task<string> ConvertPdfPageToImageAsync(string pdfPath, int pageNumber, string outputPath)
    {
        if (!File.Exists(pdfPath))
            throw new FileNotFoundException($"PDF file not found: {pdfPath}");

        await Task.Run(() =>
        {
            using var library = DocLib.Instance;
            using var docReader = library.GetDocReader(pdfPath, new PageDimensions(1024 * 3, 1024 * 4));

            if (pageNumber < 1 || pageNumber > docReader.GetPageCount())
                throw new ArgumentException($"Invalid page number: {pageNumber}. PDF has {docReader.GetPageCount()} pages.");

            using var pageReader = docReader.GetPageReader(pageNumber - 1); // 0-indexed

            var width = pageReader.GetPageWidth();
            var height = pageReader.GetPageHeight();
            var rawBytes = pageReader.GetImage();
            var imageInfo = new SKImageInfo(width, height, SKColorType.Bgra8888);

            using var surface = SKSurface.Create(imageInfo);
            var canvas = surface.Canvas;
            
            using var pixmap = surface.PeekPixels();
            System.Runtime.InteropServices.Marshal.Copy(rawBytes, 0, pixmap.GetPixels(), rawBytes.Length);

            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            using var stream = File.OpenWrite(outputPath);
            data.SaveTo(stream);

            _logger.LogDebug("Converted PDF page {PageNum} to image: {Path}", pageNumber, outputPath);
        });

        return outputPath;
    }

    /// <summary>
    /// Obtiene el número de páginas del PDF usando Docnet.Core
    /// </summary>
    public async Task<int> GetPdfPageCountAsync(string pdfPath)
    {
        if (!File.Exists(pdfPath))
            throw new FileNotFoundException($"PDF file not found: {pdfPath}");

        return await Task.Run(() =>
        {
            using var library = DocLib.Instance;
            using var docReader = library.GetDocReader(pdfPath, new PageDimensions(1024, 1024));
            return docReader.GetPageCount();
        });
    }

    /// <summary>
    /// Determina la extensión de imagen basada en el filtro del PDF
    /// </summary>
    private string DetermineImageExtension(PdfStream stream)
    {
        var filter = stream.Get(PdfName.Filter);

        if (filter != null)
        {
            if (PdfName.DCTDecode.Equals(filter))
                return ".jpg";
            if (PdfName.JPXDecode.Equals(filter))
                return ".jp2";
            if (PdfName.CCITTFaxDecode.Equals(filter))
                return ".tiff";
        }

        return ".png"; // Default
    }
}
