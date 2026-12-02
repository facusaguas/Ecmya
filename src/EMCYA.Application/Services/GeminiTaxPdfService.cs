using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;

namespace EMCYA.Application.Services;

/// <summary>
/// Service for processing tax declaration PDFs using Google Gemini AI
/// </summary>
public class GeminiTaxPdfService : IGeminiTaxPdfService
{
    private readonly HttpClient _httpClient;
    private readonly GeminiConfiguration _config;
    private readonly ILogger<GeminiTaxPdfService> _logger;

    private const string GeminiApiBaseUrl = "https://generativelanguage.googleapis.com/v1beta/models";

    // Prompts específicos para cada tipo de declaración jurada
    private const string IvaExtractionPrompt = @"Analiza este documento PDF de Declaración Jurada de IVA (DJ-IVA) argentina y extrae el monto a pagar.

IMPORTANTE:
- Busca el texto 'Saldo de impuesto a favor de ARCA' seguido del monto
- El formato del monto es argentino: usa punto (.) para miles y coma (,) para decimales
- Ejemplo: $ 11.220.021,74 significa 11220021.74
- Devuelve SOLO un JSON simple sin markdown ni texto adicional

Estructura JSON requerida:
{
    ""monto_a_pagar"": decimal (el monto encontrado después de 'Saldo de impuesto a favor de ARCA'),
    ""encontrado"": boolean (true si encontraste el monto),
    ""mensaje"": ""string (descripción de lo encontrado o error)""
}

Analiza el documento y devuelve el JSON:";

    private const string IibbExtractionPrompt = @"Analiza este documento PDF de Declaración Jurada de Ingresos Brutos (DJ-IIBB) argentina y extrae el monto a pagar.

CONTEXTO DEL DOCUMENTO:
Este es un formulario de declaración jurada que contiene:
- Datos del contribuyente (nombre, CUIT)
- Lista de actividades económicas con códigos
- Montos de ventas por actividad
- Alícuotas aplicadas
- Cálculos de impuesto
- AL FINAL: El monto final a pagar está marcado con una 'X' seguido del número

PATRÓN A BUSCAR:
El monto a pagar aparece al final del documento, generalmente:
1. Con una X antes del número: 'X 425.787,58'
2. Seguido del monto en letras en mayúsculas
3. Ejemplo completo: 'X 425.787,58\nCUATROCIENTOS VEINTICINCO MIL...'

IMPORTANTE:
- El formato del monto es argentino: punto (.) para miles, coma (,) para decimals
- NO confundas los montos de ventas o subtotales con el monto final a pagar
- El monto a pagar es el ÚLTIMO número relevante antes del texto en letras
- Busca específicamente el patrón 'X [número]' cerca del final del documento

Estructura JSON requerida:
{
    ""monto_a_pagar"": decimal (el monto total a pagar, sin puntos ni comas, ejemplo: 425787.58),
    ""encontrado"": boolean (true si encontraste el monto),
    ""mensaje"": ""string (descripción: 'Encontrado X 425.787,58' o error si no lo encontraste)""
}

Analiza el documento y devuelve el JSON:";

    private const string TemExtractionPrompt = @"Analiza este documento PDF de Boleta de TEM (Tasa Económica Municipal) argentina y extrae el monto a pagar.

IMPORTANTE:
- Busca campos como 'TOTAL A PAGAR', 'IMPORTE', 'MONTO TOTAL' o similar
- El formato del monto es argentino: usa punto (.) para miles y coma (,) para decimales
- Devuelve SOLO un JSON simple sin markdown ni texto adicional

Estructura JSON requerida:
{
    ""monto_a_pagar"": decimal (el monto total a pagar encontrado),
    ""encontrado"": boolean (true si encontraste el monto),
    ""mensaje"": ""string (descripción de lo encontrado o error)""
}

Analiza el documento y devuelve el JSON:";

    public GeminiTaxPdfService(
        IHttpClientFactory httpClientFactory,
        IOptions<GeminiConfiguration> config,
        ILogger<GeminiTaxPdfService> logger)
    {
        _httpClient = httpClientFactory.CreateClient("Gemini");
        _config = config.Value;
        _logger = logger;

        _httpClient.Timeout = TimeSpan.FromSeconds(_config.TimeoutSeconds);
    }

    public async Task<decimal?> ExtractIvaFromPdfAsync(string pdfPath, CancellationToken cancellationToken = default)
    {
        return await ExtractAmountFromPdfAsync(pdfPath, IvaExtractionPrompt, "IVA", cancellationToken);
    }

    public async Task<decimal?> ExtractIibbFromPdfAsync(string pdfPath, CancellationToken cancellationToken = default)
    {
        return await ExtractAmountFromPdfAsync(pdfPath, IibbExtractionPrompt, "IIBB", cancellationToken);
    }

    public async Task<decimal?> ExtractTemFromPdfAsync(string pdfPath, CancellationToken cancellationToken = default)
    {
        return await ExtractAmountFromPdfAsync(pdfPath, TemExtractionPrompt, "TEM", cancellationToken);
    }

    private async Task<decimal?> ExtractAmountFromPdfAsync(
        string pdfPath,
        string prompt,
        string taxType,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(pdfPath))
        {
            _logger.LogWarning("PDF path is null or empty for {TaxType}", taxType);
            return null;
        }

        if (!File.Exists(pdfPath))
        {
            _logger.LogWarning("PDF file not found: {Path}", pdfPath);
            return null;
        }

        try
        {
            _logger.LogInformation("Extracting {TaxType} amount from PDF using Gemini: {Path}", taxType, pdfPath);

            // Extraer texto del PDF
            var pdfText = ExtractTextFromPdf(pdfPath);

            if (string.IsNullOrWhiteSpace(pdfText))
            {
                _logger.LogWarning("Could not extract text from PDF: {Path}", pdfPath);
                return null;
            }

            // Llamar a Gemini con el texto del PDF
            var result = await CallGeminiWithTextAsync(pdfText, prompt, taxType, cancellationToken);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting {TaxType} amount from PDF: {Path}", taxType, pdfPath);
            return null;
        }
    }

    private string ExtractTextFromPdf(string pdfPath)
    {
        try
        {
            using var pdfReader = new PdfReader(pdfPath);
            using var pdfDoc = new PdfDocument(pdfReader);

            var textBuilder = new StringBuilder();

            for (int i = 1; i <= pdfDoc.GetNumberOfPages(); i++)
            {
                var page = pdfDoc.GetPage(i);
                var strategy = new LocationTextExtractionStrategy();
                var pageText = PdfTextExtractor.GetTextFromPage(page, strategy);
                textBuilder.AppendLine(pageText);
            }

            return textBuilder.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting text from PDF: {Path}", pdfPath);
            return string.Empty;
        }
    }

    private async Task<decimal?> CallGeminiWithTextAsync(
        string pdfText,
        string prompt,
        string taxType,
        CancellationToken cancellationToken)
    {
        try
        {
            // Limitar el texto a los primeros 10000 caracteres para no exceder límites de tokens
            var truncatedText = pdfText.Length > 10000 ? pdfText.Substring(0, 10000) : pdfText;

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new
                            {
                                text = $"{prompt}\n\nTexto del documento:\n{truncatedText}"
                            }
                        }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.1,
                    topK = 32,
                    topP = 1,
                    maxOutputTokens = 1024
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var url = $"{GeminiApiBaseUrl}/{_config.Model}:generateContent?key={_config.ApiKey}";

            _logger.LogDebug("Calling Gemini API for {TaxType}: {Model}", taxType, _config.Model);

            var response = await _httpClient.PostAsync(url, content, cancellationToken);
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Gemini API error for {TaxType}: {StatusCode} - {Response}",
                    taxType, response.StatusCode, responseContent);
                return null;
            }

            return ParseGeminiResponse(responseContent, taxType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling Gemini API for {TaxType}", taxType);
            return null;
        }
    }

    private decimal? ParseGeminiResponse(string responseJson, string taxType)
    {
        try
        {
            using var doc = JsonDocument.Parse(responseJson);

            var candidates = doc.RootElement.GetProperty("candidates");
            if (candidates.GetArrayLength() == 0)
            {
                _logger.LogWarning("Gemini returned no candidates for {TaxType}", taxType);
                return null;
            }

            var content = candidates[0].GetProperty("content");
            var parts = content.GetProperty("parts");

            if (parts.GetArrayLength() == 0)
            {
                _logger.LogWarning("Empty response from Gemini for {TaxType}", taxType);
                return null;
            }

            var textPart = parts[0].GetProperty("text").GetString();

            if (string.IsNullOrWhiteSpace(textPart))
            {
                _logger.LogWarning("Empty text in Gemini response for {TaxType}", taxType);
                return null;
            }

            // Limpiar el JSON (remover markdown si existe)
            var cleanJson = CleanJsonResponse(textPart);

            _logger.LogDebug("Gemini response for {TaxType}: {Json}", taxType, cleanJson);

            // Parsear el JSON
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
            };

            using var resultDoc = JsonDocument.Parse(cleanJson);
            var root = resultDoc.RootElement;

            if (!root.TryGetProperty("encontrado", out var encontradoProp) || !encontradoProp.GetBoolean())
            {
                var mensaje = root.TryGetProperty("mensaje", out var mensajeProp) 
                    ? mensajeProp.GetString() 
                    : "No se encontró el monto";
                
                _logger.LogWarning("Gemini could not find amount for {TaxType}: {Message}", taxType, mensaje);
                return null;
            }

            if (!root.TryGetProperty("monto_a_pagar", out var montoProp))
            {
                _logger.LogWarning("Missing 'monto_a_pagar' in Gemini response for {TaxType}", taxType);
                return null;
            }

            decimal monto;
            if (montoProp.ValueKind == JsonValueKind.Number)
            {
                monto = montoProp.GetDecimal();
            }
            else if (montoProp.ValueKind == JsonValueKind.String)
            {
                var montoStr = montoProp.GetString();
                if (string.IsNullOrWhiteSpace(montoStr) || 
                    !decimal.TryParse(montoStr, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out monto))
                {
                    _logger.LogWarning("Could not parse amount for {TaxType}: {Value}", taxType, montoStr);
                    return null;
                }
            }
            else
            {
                _logger.LogWarning("Invalid amount type in Gemini response for {TaxType}", taxType);
                return null;
            }

            _logger.LogInformation("Successfully extracted {TaxType} amount using Gemini: {Amount}", taxType, monto);
            return monto;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error parsing Gemini response for {TaxType}: {Json}", taxType, responseJson);
            return null;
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
}
