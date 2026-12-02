using System.Text;
using System.Text.Json;
using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SkiaSharp;
using Docnet.Core;
using Docnet.Core.Models;

namespace EMCYA.Application.Services;

/// <summary>
/// Service for processing monthly salary report PDFs using Google Gemini AI
/// Validates CUIT and period (month/year) by sending PDF images to Gemini
/// </summary>
public class GeminiMonthlyPdfService : IGeminiMonthlyPdfService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiConfiguration _config;
    private readonly ILogger<GeminiMonthlyPdfService> _logger;

    private const string GeminiApiBaseUrl = "https://generativelanguage.googleapis.com/v1beta/models";

    // Prompt unificado para validar CUIT y período en una sola llamada
    private static string GetValidationPrompt(string expectedCuit, int expectedMonth, int expectedYear) => $@"Analiza esta imagen de un documento PDF argentino de declaración jurada o comprobante y extrae tanto el CUIT del cliente/contribuyente como el período (mes y año) al que corresponde el documento.

INFORMACIÓN DE CONTEXTO:
- CUIT esperado del cliente: {expectedCuit}
- Período esperado: {expectedMonth}/{expectedYear} (mes {expectedMonth}, año {expectedYear})

INSTRUCCIONES PARA CUIT:
1. Busca el CUIT del CLIENTE/CONTRIBUYENTE (no confundir con CUIT de ARCA u otras entidades)
2. Formato argentino: XX-XXXXXXXX-X (ej: 20-12345678-9 o 30-71234567-8)
3. Ubicación según tipo de documento:
   - F931-DJ: Campo ""CUIT"" o ""C.U.I.T."" en datos del contribuyente
   - F621-DJ/SP: Campo ""CUIT"" en encabezado o datos del empleador
   - UTHGRA: ""CUIT del Empleador"" o ""CUIT Empresa""
4. Valida que coincida EXACTAMENTE con: {expectedCuit}

INSTRUCCIONES PARA PERÍODO:
1. Busca el mes y año al que corresponde el documento
2. Ubicación según tipo de documento:
   - F931-DJ: Campo ""Período"", ""Mes"", ""Año"" en la parte superior
   - F621-DJ/SP: IMPORTANTE - Busca en el ENCABEZADO, formato ""M YYYY"" o ""MM YYYY"" (ej: ""7 2026"")
   - UTHGRA: ""Mes"", ""Período"", ""Mes de Liquidación""
3. El mes puede estar en formato numérico (1-12) o nombre en español (enero, febrero, etc.)
4. Valida que coincida EXACTAMENTE con: {expectedMonth}/{expectedYear}

IMPORTANTE:
- NO confundas referencias a períodos anteriores con el período actual del documento
- Busca en el ENCABEZADO o sección de datos principales
- Si un valor no se encuentra, indica ""no encontrado""

Estructura JSON requerida (devuelve SOLO el JSON, sin markdown):
{{{{
    ""cuit_encontrado"": ""string (CUIT extraído en formato XX-XXXXXXXX-X)"",
    ""cuit_coincide"": boolean (true si el CUIT es exactamente {expectedCuit}),
    ""cuit_mensaje"": ""string (dónde encontraste el CUIT)"",
    ""cuit_confianza"": decimal (0-100),
    
    ""mes_encontrado"": integer (mes encontrado, 1-12),
    ""anio_encontrado"": integer (año encontrado, formato YYYY),
    ""periodo_coincide"": boolean (true si el período es exactamente {expectedMonth}/{expectedYear}),
    ""periodo_mensaje"": ""string (dónde encontraste el período)"",
    ""periodo_confianza"": decimal (0-100),
    
    ""observaciones"": ""string (cualquier observación adicional)""
}}}}

Analiza la imagen del documento y devuelve el JSON:";

    public GeminiMonthlyPdfService(
        IHttpClientFactory httpClientFactory,
        IOptions<GeminiConfiguration> config,
        ILogger<GeminiMonthlyPdfService> logger)
    {
        _httpClient = httpClientFactory.CreateClient("Gemini");
        _config = config.Value;
        _logger = logger;

        _httpClient.Timeout = TimeSpan.FromSeconds(_config.TimeoutSeconds);
    }

    public async Task<PdfValidationResultDto> ValidatePdfDocumentAsync(
        string pdfPath,
        string expectedCuit,
        int expectedMonth,
        int expectedYear,
        CancellationToken cancellationToken = default)
    {
        var fileName = Path.GetFileName(pdfPath);
        var result = new PdfValidationResultDto
        {
            FileName = fileName,
            CuitValidation = new CuitExtractionResultDto
            {
                ExpectedCuit = expectedCuit,
                Found = false,
                Matches = false
            },
            PeriodValidation = new PeriodExtractionResultDto
            {
                ExpectedMonth = expectedMonth,
                ExpectedYear = expectedYear,
                Found = false,
                Matches = false
            }
        };

        if (string.IsNullOrEmpty(pdfPath) || !File.Exists(pdfPath))
        {
            result.ErrorMessage = $"Archivo no encontrado: {pdfPath}";
            _logger.LogWarning("PDF file not found: {Path}", pdfPath);
            return result;
        }

        try
        {
            _logger.LogInformation(
                "Validating PDF document using Gemini: {FileName}, Expected CUIT: {Cuit}, Period: {Month}/{Year}",
                fileName, expectedCuit, expectedMonth, expectedYear);

            // Convertir PDF a imagen
            _logger.LogDebug("Step 1: Converting PDF to image...");
            var imageBytes = ConvertPdfToImage(pdfPath);
            
            if (imageBytes == null || imageBytes.Length == 0)
            {
                result.ErrorMessage = "No se pudo convertir el PDF a imagen";
                _logger.LogError("Failed to convert PDF to image: {Path}", pdfPath);
                return result;
            }

            _logger.LogInformation("PDF converted successfully, image size: {Size} KB", imageBytes.Length / 1024);

            var base64Image = Convert.ToBase64String(imageBytes);
            _logger.LogDebug("Image encoded to base64, length: {Length} chars", base64Image.Length);

            // Generar prompt con parámetros
            _logger.LogDebug("Step 2: Generating validation prompt...");
            var prompt = GetValidationPrompt(expectedCuit, expectedMonth, expectedYear);
            _logger.LogDebug("Prompt generated, length: {Length} chars", prompt.Length);

            // Llamar a Gemini con la imagen
            _logger.LogDebug("Step 3: Calling Gemini API...");
            var geminiResult = await CallGeminiWithImageAsync(base64Image, prompt, cancellationToken);

            if (geminiResult != null)
            {
                _logger.LogInformation("Gemini API returned a response, parsing results...");
                // Parsear resultado y llenar el DTO
                ParseGeminiResult(geminiResult, result, expectedCuit, expectedMonth, expectedYear);
            }
            else
            {
                result.ErrorMessage = "No se pudo obtener respuesta de Gemini";
                _logger.LogError("Gemini API returned null response for {FileName}", fileName);
            }

            return result;
        }
        catch (Exception ex)
        {
            result.ErrorMessage = $"Error al validar documento: {ex.Message}";
            _logger.LogError(ex, "Error validating PDF document: {Path}", pdfPath);
            return result;
        }
    }

    private byte[]? ConvertPdfToImage(string pdfPath)
    {
        try
        {
            _logger.LogDebug("Converting PDF to image: {Path}", pdfPath);

            // PageDimensions(width, height) - pero ancho típicamente > alto en PDFs
            // Usar dimensiones generosas para capturar todo el contenido
            using var docReader = DocLib.Instance.GetDocReader(pdfPath, new PageDimensions(2480, 3508)); // A4 a 300 DPI

            if (docReader.GetPageCount() == 0)
            {
                _logger.LogWarning("PDF has no pages: {Path}", pdfPath);
                return null;
            }

            // Renderizar solo la primera página (suficiente para CUIT y período)
            using var pageReader = docReader.GetPageReader(0);

            var width = pageReader.GetPageWidth();
            var height = pageReader.GetPageHeight();

            _logger.LogDebug("Page dimensions: {Width}x{Height}", width, height);

            // Obtener raw bytes from Docnet
            var rawBytes = pageReader.GetImage();

            // Crear SKBitmap desde raw bytes (BGRA)
            var imageInfo = new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);

            using var bitmap = new SKBitmap();
            var gcHandle = System.Runtime.InteropServices.GCHandle.Alloc(rawBytes, System.Runtime.InteropServices.GCHandleType.Pinned);

            try
            {
                var ptr = gcHandle.AddrOfPinnedObject();
                bitmap.InstallPixels(imageInfo, ptr, imageInfo.RowBytes);

                // Convertir a JPEG
                using var image = SKImage.FromBitmap(bitmap);
                using var data = image.Encode(SKEncodedImageFormat.Jpeg, 85); // JPEG con 85% calidad

                var imageBytes = data.ToArray();

                _logger.LogInformation(
                    "PDF converted to image: {FileName}, Size: {Size} KB, Dimensions: {Width}x{Height}",
                    Path.GetFileName(pdfPath),
                    imageBytes.Length / 1024,
                    width,
                    height);

                return imageBytes;
            }
            finally
            {
                gcHandle.Free();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error converting PDF to image: {Path}", pdfPath);
            return null;
        }
    }

    private async Task<JsonDocument?> CallGeminiWithImageAsync(
        string base64Image,
        string prompt,
        CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Preparing Gemini API call, image size: {Size} bytes", base64Image.Length);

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
                                    mime_type = "image/jpeg",
                                    data = base64Image
                                }
                            },
                            new
                            {
                                text = prompt
                            }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.1,
                    topK = 32,
                    topP = 1,
                    maxOutputTokens = 2048
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            _logger.LogDebug("Request body size: {Size} bytes", json.Length);
            
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var url = $"{GeminiApiBaseUrl}/{_config.Model}:generateContent?key={_config.ApiKey}";

            _logger.LogInformation("Calling Gemini API: {Model}", _config.Model);

            var response = await _httpClient.PostAsync(url, content, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            _logger.LogInformation("Gemini API response status: {StatusCode}", response.StatusCode);
            _logger.LogDebug("Gemini API response content: {Content}", responseContent);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Gemini API error: {StatusCode} - {Response}",
                    response.StatusCode, responseContent);
                return null;
            }

            return JsonDocument.Parse(responseContent);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Gemini API");
            return null;
        }
    }

    private void ParseGeminiResult(
        JsonDocument geminiResponse,
        PdfValidationResultDto result,
        string expectedCuit,
        int expectedMonth,
        int expectedYear)
    {
        try
        {
            var candidates = geminiResponse.RootElement.GetProperty("candidates");
            if (candidates.GetArrayLength() == 0)
            {
                _logger.LogWarning("Gemini returned no candidates");
                return;
            }

            var content = candidates[0].GetProperty("content");
            var parts = content.GetProperty("parts");

            if (parts.GetArrayLength() == 0)
            {
                _logger.LogWarning("Empty response from Gemini");
                return;
            }

            var textPart = parts[0].GetProperty("text").GetString();
            if (string.IsNullOrWhiteSpace(textPart))
            {
                _logger.LogWarning("Empty text in Gemini response");
                return;
            }

            // Limpiar JSON (remover markdown si existe)
            var cleanJson = CleanJsonResponse(textPart);

            _logger.LogDebug("Gemini validation response: {Json}", cleanJson);

            // Parsear el JSON de validación
            using var validationDoc = JsonDocument.Parse(cleanJson);
            var root = validationDoc.RootElement;

            // Parsear CUIT
            if (root.TryGetProperty("cuit_encontrado", out var cuitProp))
            {
                result.CuitValidation.ExtractedCuit = cuitProp.GetString();
                result.CuitValidation.Found = !string.IsNullOrEmpty(result.CuitValidation.ExtractedCuit);
            }

            if (root.TryGetProperty("cuit_coincide", out var cuitCoincideProp))
            {
                result.CuitValidation.Matches = cuitCoincideProp.GetBoolean();
            }

            if (root.TryGetProperty("cuit_mensaje", out var cuitMensajeProp))
            {
                result.CuitValidation.Message = cuitMensajeProp.GetString();
            }

            if (root.TryGetProperty("cuit_confianza", out var cuitConfianzaProp))
            {
                result.CuitValidation.Confidence = GetDecimalValue(cuitConfianzaProp);
            }

            // Parsear Período
            if (root.TryGetProperty("mes_encontrado", out var mesProp))
            {
                result.PeriodValidation.ExtractedMonth = GetIntValue(mesProp);
                result.PeriodValidation.Found = result.PeriodValidation.ExtractedMonth.HasValue;
            }

            if (root.TryGetProperty("anio_encontrado", out var anioProp))
            {
                result.PeriodValidation.ExtractedYear = GetIntValue(anioProp);
            }

            if (root.TryGetProperty("periodo_coincide", out var periodoCoincideProp))
            {
                result.PeriodValidation.Matches = periodoCoincideProp.GetBoolean();
            }

            if (root.TryGetProperty("periodo_mensaje", out var periodoMensajeProp))
            {
                result.PeriodValidation.Message = periodoMensajeProp.GetString();
            }

            if (root.TryGetProperty("periodo_confianza", out var periodoConfianzaProp))
            {
                result.PeriodValidation.Confidence = GetDecimalValue(periodoConfianzaProp);
            }

            _logger.LogInformation(
                "Validation result for {FileName}: CUIT Match={CuitMatch} ({CuitFound}), Period Match={PeriodMatch} ({PeriodFound})",
                result.FileName,
                result.CuitValidation.Matches,
                result.CuitValidation.ExtractedCuit ?? "not found",
                result.PeriodValidation.Matches,
                result.PeriodValidation.ExtractedMonth.HasValue && result.PeriodValidation.ExtractedYear.HasValue
                    ? $"{result.PeriodValidation.ExtractedMonth}/{result.PeriodValidation.ExtractedYear}"
                    : "not found");
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error parsing Gemini validation response");
            result.ErrorMessage = $"Error al parsear respuesta de Gemini: {ex.Message}";
        }
    }

    private static string CleanJsonResponse(string text)
    {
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

    private static int? GetIntValue(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number)
        {
            return element.GetInt32();
        }
        else if (element.ValueKind == JsonValueKind.String)
        {
            var str = element.GetString();
            if (int.TryParse(str, out var value))
            {
                return value;
            }
        }
        return null;
    }

    private static decimal? GetDecimalValue(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number)
        {
            return element.GetDecimal();
        }
        else if (element.ValueKind == JsonValueKind.String)
        {
            var str = element.GetString();
            if (decimal.TryParse(str, out var value))
            {
                return value;
            }
        }
        return null;
    }
}
