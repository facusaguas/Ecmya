using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace EMCYA.Application.Services;

/// <summary>
/// Servicio para procesar imágenes de vouchers/comprobantes usando Google Gemini AI
/// </summary>
public class GeminiVoucherService : IGeminiVoucherService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiConfiguration _config;
    private readonly ILogger<GeminiVoucherService> _logger;

    private const string GeminiApiBaseUrl = "https://generativelanguage.googleapis.com/v1beta/models";

    // Prompt optimizado para extracción de datos de comprobantes argentinos
    private const string ExtractionPrompt = @"Analiza esta imagen de un comprobante/factura/ticket argentino y extrae la siguiente información en formato JSON.

IMPORTANTE: 
- Devuelve SOLO el JSON, sin markdown ni texto adicional
- Si un campo no se puede leer o no existe, usa null
- Los montos deben ser números decimales (usar punto como separador decimal)
- Las fechas deben estar en formato dd/MM/yyyy
- Si hay múltiples alícuotas de IVA (10.5%, 21%, 27%), extrae cada una por separado

Estructura JSON requerida:
{
    ""tipo_comprobante"": ""string (Factura A, Factura B, Factura C, Ticket, Recibo, Nota de Crédito, etc.)"",
    ""punto_venta"": ""string (primeros dígitos del número de comprobante, ej: 0001)"",
    ""numero"": ""string (número de comprobante sin el punto de venta)"",
    ""punto_registracion"": ""string (punto de registración si aplica)"",
    ""fecha_emision"": ""string (fecha del comprobante en formato dd/MM/yyyy)"",
    
    ""numero_documento_cliente"": ""string (CUIT/CUIL del proveedor/emisor, formato XX-XXXXXXXX-X)"",
    ""razon_social_cliente"": ""string (nombre o razón social del emisor)"",
    ""situacion_iva_cliente"": ""string (Responsable Inscripto, Monotributista, Exento, etc.)"",
    
    ""codigo_concepto"": ""string (código de concepto si existe)"",
    ""tasa_iva_inscripto"": ""string (tasa de IVA general si solo hay una, ej: 21%, 10.5%)"",
    
    ""importe_exento"": ""decimal (importe exento de IVA)"",
    ""impuestos_internos_no_gravado"": ""decimal (impuestos internos o conceptos no gravados)"",
    ""importe_neto"": ""decimal (suma total de netos gravados)"",
    ""iva_inscripto"": ""decimal (IVA total)"",
    ""importe_total_comprobante"": ""decimal (monto total del comprobante)"",
    
    ""tem"": ""decimal (Tasa Municipal)"",
    ""ibb"": ""decimal (Ingresos Brutos)"",
    ""iva_percepcion"": ""decimal (Percepción de IVA)"",
    ""imp_nac"": ""decimal (Impuestos Nacionales)"",
    
    ""iva_21"": ""decimal (monto de IVA al 21% si está desglosado)"",
    ""neto_21"": ""decimal (neto gravado al 21%)"",
    ""iva_10_5"": ""decimal (monto de IVA al 10.5% si está desglosado)"",
    ""neto_10_5"": ""decimal (neto gravado al 10.5%)"",
    ""iva_27"": ""decimal (monto de IVA al 27% si está desglosado)"",
    ""neto_27"": ""decimal (neto gravado al 27%)"",
    ""neto_0"": ""decimal (neto sin IVA / 0%)"",
    
    ""cae"": ""string (Código de Autorización Electrónica)"",
    ""vencimiento_cae"": ""string (fecha de vencimiento del CAE en formato dd/MM/yyyy)"",
    
    ""procesado_correctamente"": ""boolean (true si pudiste leer los datos principales)"",
    ""mensaje_error"": ""string (si hay problemas con la imagen o no es un comprobante)"",
    ""confianza"": ""decimal (0-100, tu nivel de confianza en la extracción)""
}

Analiza la imagen y devuelve el JSON:";

    public GeminiVoucherService(
        IHttpClientFactory httpClientFactory,
        IOptions<GeminiConfiguration> config,
        ILogger<GeminiVoucherService> logger)
    {
        _httpClient = httpClientFactory.CreateClient("Gemini");
        _config = config.Value;
        _logger = logger;

        _httpClient.Timeout = TimeSpan.FromSeconds(_config.TimeoutSeconds);
    }

    public async Task<GeminiVoucherResponseDto> ProcessImageAsync(string imagePath, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrEmpty(imagePath))
            throw new ArgumentNullException(nameof(imagePath));

        if (!File.Exists(imagePath))
        {
            _logger.LogWarning("Image file not found: {Path}", imagePath);
            return new GeminiVoucherResponseDto
            {
                ProcesadoCorrectamente = false,
                MensajeError = $"Archivo no encontrado: {imagePath}"
            };
        }

        var retryCount = 0;
        Exception? lastException = null;

        while (retryCount <= _config.MaxRetries)
        {
            try
            {
                return await ProcessImageInternalAsync(imagePath, cancellationToken);
            }
            catch (Exception ex) when (retryCount < _config.MaxRetries)
            {
                lastException = ex;
                retryCount++;
                _logger.LogWarning(ex, "Error processing image {Path}, retry {Retry}/{MaxRetries}",
                    imagePath, retryCount, _config.MaxRetries);

                // Espera exponencial entre reintentos
                await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, retryCount)), cancellationToken);
            }
        }

        _logger.LogError(lastException, "Failed to process image {Path} after {Retries} retries",
            imagePath, _config.MaxRetries);

        return new GeminiVoucherResponseDto
        {
            ProcesadoCorrectamente = false,
            MensajeError = $"Error al procesar imagen después de {_config.MaxRetries} reintentos: {lastException?.Message}"
        };
    }

    public async Task<List<VoucherProcessingResultDto>> ProcessMultipleImagesAsync(
        List<(int ImageId, string FilePath, string FileName)> imagePaths,
        Action<int, int>? onProgress = null,
        CancellationToken cancellationToken = default)
    {
        var results = new ConcurrentBag<VoucherProcessingResultDto>();
        var processed = 0;
        var total = imagePaths.Count;
        var processedLock = new object();

        // Configurar límite de concurrencia
        var maxConcurrent = _config.MaxConcurrentRequests;
        using var semaphore = new SemaphoreSlim(maxConcurrent, maxConcurrent);

        _logger.LogInformation(
            "Starting parallel batch processing of {Count} images with {MaxConcurrent} concurrent requests", 
            total, maxConcurrent);

        // Crear tasks paralelos
        var tasks = imagePaths.Select(async imageInfo =>
        {
            await semaphore.WaitAsync(cancellationToken);
            
            try
            {
                _logger.LogDebug("Processing image {ImageId}: {FileName}", 
                    imageInfo.ImageId, imageInfo.FileName);

                var extractedData = await ProcessImageAsync(imageInfo.FilePath, cancellationToken);

                results.Add(new VoucherProcessingResultDto
                {
                    ImageId = imageInfo.ImageId,
                    FileName = imageInfo.FileName,
                    ExtractedData = extractedData,
                    Success = extractedData.ProcesadoCorrectamente,
                    Error = extractedData.MensajeError
                });

                // Actualizar progreso de forma thread-safe
                lock (processedLock)
                {
                    processed++;
                    onProgress?.Invoke(processed, total);
                    
                    _logger.LogInformation(
                        "Processed image {ImageId}: Success={Success}, Total={Total} ({Processed}/{TotalCount})",
                        imageInfo.ImageId, 
                        extractedData.ProcesadoCorrectamente, 
                        extractedData.ImporteTotalComprobante,
                        processed,
                        total);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing image {ImageId}: {FileName}", 
                    imageInfo.ImageId, imageInfo.FileName);

                results.Add(new VoucherProcessingResultDto
                {
                    ImageId = imageInfo.ImageId,
                    FileName = imageInfo.FileName,
                    ExtractedData = null,
                    Success = false,
                    Error = ex.Message
                });

                // Actualizar progreso incluso en error
                lock (processedLock)
                {
                    processed++;
                    onProgress?.Invoke(processed, total);
                }
            }
            finally
            {
                semaphore.Release();
            }
        });

        // Esperar a que todos terminen
        await Task.WhenAll(tasks);

        // Ordenar por ImageId para mantener consistencia
        var orderedResults = results.OrderBy(r => r.ImageId).ToList();

        _logger.LogInformation(
            "Parallel batch processing completed. Total: {Total}, Success: {Success}, Failed: {Failed}",
            total, orderedResults.Count(r => r.Success), orderedResults.Count(r => !r.Success));

        return orderedResults;
    }

    private async Task<GeminiVoucherResponseDto> ProcessImageInternalAsync(string imagePath, CancellationToken cancellationToken)
    {
        string? optimizedPath = null;
        
        try
        {
            // Optimizar imagen si está habilitado
            if (_config.ImageOptimization.Enabled)
            {
                optimizedPath = await OptimizeImageForGeminiAsync(imagePath, cancellationToken);
                imagePath = optimizedPath; // Usar la versión optimizada
            }

            // Leer y convertir imagen a base64
            var imageBytes = await File.ReadAllBytesAsync(imagePath, cancellationToken);
            var base64Image = Convert.ToBase64String(imageBytes);
            var mimeType = GetMimeType(Path.GetExtension(imagePath));

            _logger.LogDebug("Image loaded: {Path}, Size: {Size} bytes, MimeType: {MimeType}",
                imagePath, imageBytes.Length, mimeType);

            // Construir request para Gemini
            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new object[]
                        {
                            new
                            {
                                inline_data = new
                                {
                                    mime_type = mimeType,
                                    data = base64Image
                                }
                            },
                            new
                            {
                                text = ExtractionPrompt
                            }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.1,
                    topK = 32,
                    topP = 1,
                    maxOutputTokens = 4096
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // Llamar a Gemini API
            var url = $"{GeminiApiBaseUrl}/{_config.Model}:generateContent?key={_config.ApiKey}";

            _logger.LogDebug("Calling Gemini API: {Model}", _config.Model);

            var response = await _httpClient.PostAsync(url, content, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Gemini API error: {StatusCode} - {Response}",
                    response.StatusCode, responseContent);

                throw new HttpRequestException($"Gemini API error: {response.StatusCode} - {responseContent}");
            }

            // Parsear respuesta de Gemini
            return ParseGeminiResponse(responseContent);
        }
        finally
        {
            // Limpiar imagen optimizada temporal
            if (optimizedPath != null && File.Exists(optimizedPath))
            {
                try
                {
                    File.Delete(optimizedPath);
                    _logger.LogDebug("Cleaned up optimized image: {Path}", optimizedPath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete optimized image: {Path}", optimizedPath);
                }
            }
        }
    }

    /// <summary>
    /// Optimiza una imagen para enviar a Gemini (reduce tamaño y convierte a JPEG usando SkiaSharp)
    /// </summary>
    private async Task<string> OptimizeImageForGeminiAsync(string originalPath, CancellationToken cancellationToken)
    {
        return await Task.Run(() =>
        {
            var config = _config.ImageOptimization;
            var originalFileInfo = new FileInfo(originalPath);
            var originalSizeKb = originalFileInfo.Length / 1024;

            // Crear path para imagen optimizada
            var optimizedPath = Path.Combine(
                Path.GetDirectoryName(originalPath)!,
                $"optimized_{Guid.NewGuid():N}_{Path.GetFileNameWithoutExtension(originalPath)}.jpg"
            );

            try
            {
                using var inputStream = File.OpenRead(originalPath);
                using var original = SKBitmap.Decode(inputStream);

                if (original == null)
                {
                    _logger.LogWarning("Could not decode image: {Path}", originalPath);
                    return originalPath;
                }

                var originalWidth = original.Width;
                var originalHeight = original.Height;
                
                // Calcular nuevo tamaño manteniendo aspect ratio
                var needsResize = originalWidth > config.MaxWidth || originalHeight > config.MaxHeight;
                int newWidth, newHeight;

                if (needsResize)
                {
                    var ratioX = (double)config.MaxWidth / originalWidth;
                    var ratioY = (double)config.MaxHeight / originalHeight;
                    var ratio = Math.Min(ratioX, ratioY);

                    newWidth = (int)(originalWidth * ratio);
                    newHeight = (int)(originalHeight * ratio);
                }
                else
                {
                    newWidth = originalWidth;
                    newHeight = originalHeight;
                }

                // Crear imagen redimensionada
                using var resized = needsResize 
                    ? original.Resize(new SKImageInfo(newWidth, newHeight), SKFilterQuality.High)
                    : original.Copy();

                if (resized == null)
                {
                    _logger.LogWarning("Failed to resize image: {Path}", originalPath);
                    return originalPath;
                }

                // Guardar como JPEG con compresión
                using var image = SKImage.FromBitmap(resized);
                using var data = image.Encode(SKEncodedImageFormat.Jpeg, config.JpegQuality);
                using var outputStream = File.OpenWrite(optimizedPath);
                data.SaveTo(outputStream);

                var optimizedFileInfo = new FileInfo(optimizedPath);
                var optimizedSizeKb = optimizedFileInfo.Length / 1024;
                var reductionPercent = originalSizeKb > 0 
                    ? ((originalSizeKb - optimizedSizeKb) * 100.0 / originalSizeKb) 
                    : 0;

                _logger.LogInformation(
                    "Optimized image: {FileName} | {OriginalSize}KB ({OriginalDim}) -> {OptimizedSize}KB ({NewDim}) | {Reduction:F1}% reduction",
                    Path.GetFileName(originalPath),
                    originalSizeKb,
                    $"{originalWidth}x{originalHeight}",
                    optimizedSizeKb,
                    $"{newWidth}x{newHeight}",
                    reductionPercent);

                return optimizedPath;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, 
                    "Failed to optimize image {Path}, will use original", 
                    originalPath);
                
                // Si falla la optimización, devolver path original
                return originalPath;
            }
        }, cancellationToken);
    }

    private GeminiVoucherResponseDto ParseGeminiResponse(string responseJson)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseJson);

            // Navegar la estructura de respuesta de Gemini
            var candidates = doc.RootElement.GetProperty("candidates");
            if (candidates.GetArrayLength() == 0)
            {
                return new GeminiVoucherResponseDto
                {
                    ProcesadoCorrectamente = false,
                    MensajeError = "Gemini no retornó candidatos"
                };
            }

            var content = candidates[0].GetProperty("content");
            var parts = content.GetProperty("parts");

            if (parts.GetArrayLength() == 0)
            {
                return new GeminiVoucherResponseDto
                {
                    ProcesadoCorrectamente = false,
                    MensajeError = "Respuesta vacía de Gemini"
                };
            }

            var textPart = parts[0].GetProperty("text").GetString();

            if (string.IsNullOrWhiteSpace(textPart))
            {
                return new GeminiVoucherResponseDto
                {
                    ProcesadoCorrectamente = false,
                    MensajeError = "Texto vacío en respuesta de Gemini"
                };
            }

            // Limpiar el texto (remover markdown si existe)
            var cleanJson = CleanJsonResponse(textPart);

            _logger.LogDebug("Gemini response cleaned: {Json}", cleanJson);

            // Parsear el JSON del voucher
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
            };

            var result = JsonSerializer.Deserialize<GeminiVoucherResponseDto>(cleanJson, options);

            return result ?? new GeminiVoucherResponseDto
            {
                ProcesadoCorrectamente = false,
                MensajeError = "No se pudo deserializar la respuesta"
            };
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error parsing Gemini response: {Json}", responseJson);

            return new GeminiVoucherResponseDto
            {
                ProcesadoCorrectamente = false,
                MensajeError = $"Error al parsear respuesta de Gemini: {ex.Message}"
            };
        }
    }

    private static string CleanJsonResponse(string text)
    {
        // Remover bloques de código markdown si existen
        text = text.Trim();

        if (text.StartsWith("```json", StringComparison.OrdinalIgnoreCase))
        {
            text = text[7..];
        }
        else if (text.StartsWith("```"))
        {
            text = text[3..];
        }

        if (text.EndsWith("```"))
        {
            text = text[..^3];
        }

        return text.Trim();
    }

    private static string GetMimeType(string extension)
    {
        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".gif" => "image/gif",
            ".webp" => "image/webp",
            ".bmp" => "image/bmp",
            ".tiff" or ".tif" => "image/tiff",
            _ => "image/jpeg"
        };
    }
}
