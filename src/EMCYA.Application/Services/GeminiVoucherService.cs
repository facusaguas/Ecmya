using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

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

Estructura JSON requerida:
{
    ""tipo_comprobante"": ""string (Factura A, Factura B, Factura C, Ticket, Recibo, Nota de Crédito, etc.)"",
    ""numero_comprobante"": ""string (número completo incluyendo punto de venta)"",
    ""fecha"": ""string (dd/MM/yyyy)"",
    ""proveedor"": ""string (nombre o razón social del emisor)"",
    ""cuit_proveedor"": ""string (CUIT del emisor, formato XX-XXXXXXXX-X)"",
    ""direccion_proveedor"": ""string"",
    ""condicion_iva_proveedor"": ""string (Responsable Inscripto, Monotributista, etc.)"",
    ""subtotal"": ""decimal (neto gravado, sin IVA)"",
    ""iva"": ""decimal (monto del IVA)"",
    ""porcentaje_iva"": ""decimal (10.5, 21, 27, etc.)"",
    ""otros_impuestos"": ""decimal (percepciones, impuestos internos, etc.)"",
    ""total"": ""decimal (monto total)"",
    ""descripcion"": ""string (concepto principal o descripción breve de los items)"",
    ""forma_pago"": ""string (Efectivo, Tarjeta, Transferencia, Cuenta Corriente, etc.)"",
    ""cae"": ""string (Código de Autorización Electrónica)"",
    ""vencimiento_cae"": ""string (dd/MM/yyyy)"",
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
        var results = new List<VoucherProcessingResultDto>();
        var processed = 0;
        var total = imagePaths.Count;

        _logger.LogInformation("Starting batch processing of {Count} images", total);

        foreach (var (imageId, filePath, fileName) in imagePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                _logger.LogDebug("Processing image {ImageId}: {FileName}", imageId, fileName);

                var extractedData = await ProcessImageAsync(filePath, cancellationToken);

                results.Add(new VoucherProcessingResultDto
                {
                    ImageId = imageId,
                    FileName = fileName,
                    ExtractedData = extractedData,
                    Success = extractedData.ProcesadoCorrectamente,
                    Error = extractedData.MensajeError
                });

                _logger.LogInformation("Processed image {ImageId}: Success={Success}, Total={Total}",
                    imageId, extractedData.ProcesadoCorrectamente, extractedData.Total);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing image {ImageId}: {FileName}", imageId, fileName);

                results.Add(new VoucherProcessingResultDto
                {
                    ImageId = imageId,
                    FileName = fileName,
                    ExtractedData = null,
                    Success = false,
                    Error = ex.Message
                });
            }

            processed++;
            onProgress?.Invoke(processed, total);

            // Pequeña pausa entre requests para no saturar la API
            if (processed < total)
            {
                await Task.Delay(500, cancellationToken);
            }
        }

        _logger.LogInformation("Batch processing completed. Total: {Total}, Success: {Success}, Failed: {Failed}",
            total, results.Count(r => r.Success), results.Count(r => !r.Success));

        return results;
    }

    private async Task<GeminiVoucherResponseDto> ProcessImageInternalAsync(string imagePath, CancellationToken cancellationToken)
    {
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
