using System.Text;
using System.Text.Json;
using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OfficeOpenXml;

namespace EMCYA.Application.Services;

/// <summary>
/// Servicio para generar archivos TXT en formato ARCA usando Gemini AI
/// </summary>
public class ArcaTxtService : IArcaTxtService
{
    private readonly IVoucherReportService _voucherReportService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ArcaTxtService> _logger;
    private readonly HttpClient _httpClient;

    public ArcaTxtService(
        IVoucherReportService voucherReportService,
        IConfiguration configuration,
        ILogger<ArcaTxtService> logger,
        HttpClient httpClient)
    {
        _voucherReportService = voucherReportService;
        _configuration = configuration;
        _logger = logger;
        _httpClient = httpClient;
    }

    public async Task<(string comprasTxt, string alicuotasTxt)> GenerateArcaTxtFilesAsync(int reportId)
    {
        _logger.LogInformation("Generating ARCA TXT files for report {ReportId}", reportId);

        // Obtener el reporte con las imágenes procesadas
        var report = await _voucherReportService.GetReportByIdAsync(reportId);
        if (report == null)
        {
            throw new InvalidOperationException($"Reporte {reportId} no encontrado");
        }

        // Filtrar imágenes con ProcessData
        var processedImages = report.Images
            .Where(img => !string.IsNullOrWhiteSpace(img.ProcessData))
            .ToList();

        if (!processedImages.Any())
        {
            throw new InvalidOperationException($"El reporte {reportId} no tiene imágenes procesadas");
        }

        _logger.LogInformation("Found {Count} processed images for ARCA TXT generation", processedImages.Count);

        // Deserializar los datos
        var vouchersData = new List<GeminiVoucherResponseDto>();
        foreach (var image in processedImages)
        {
            try
            {
                var data = JsonSerializer.Deserialize<GeminiVoucherResponseDto>(
                    image.ProcessData!,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                if (data != null)
                {
                    vouchersData.Add(data);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deserializing ProcessData for image {ImageId}", image.Id);
            }
        }

        if (!vouchersData.Any())
        {
            throw new InvalidOperationException("No se pudieron cargar los datos de los comprobantes");
        }

        // Procesar en lotes de 10 comprobantes para evitar límites de tokens
        const int batchSize = 10;
        var comprasLines = new List<string>();
        var alicuotasLines = new List<string>();

        for (int i = 0; i < vouchersData.Count; i += batchSize)
        {
            var batch = vouchersData.Skip(i).Take(batchSize).ToList();
            _logger.LogInformation("Processing batch {Current}/{Total} with {Count} vouchers", 
                (i / batchSize) + 1, (vouchersData.Count + batchSize - 1) / batchSize, batch.Count);

            var batchCompras = await GenerateComprasTxtWithGeminiAsync(batch, report);
            var batchAlicuotas = await GenerateAlicuotasTxtWithGeminiAsync(batch, report);

            comprasLines.Add(batchCompras);
            alicuotasLines.Add(batchAlicuotas);

            // Pequeña pausa entre lotes para no saturar la API
            if (i + batchSize < vouchersData.Count)
            {
                await Task.Delay(500);
            }
        }

        var comprasTxt = string.Join("\n", comprasLines).Trim();
        var alicuotasTxt = string.Join("\n", alicuotasLines).Trim();

        _logger.LogInformation("Successfully generated ARCA TXT files for report {ReportId}", reportId);

        return (comprasTxt, alicuotasTxt);
    }

    private async Task<string> GenerateComprasTxtWithGeminiAsync(
        List<GeminiVoucherResponseDto> vouchersData, 
        VoucherReportDetailDto report)
    {
        var apiKey = _configuration["Gemini:ApiKey"];
        var model = _configuration["Gemini:Model"] ?? "gemini-3.8-flash";
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        var prompt = BuildComprasPrompt(vouchersData, report);

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                maxOutputTokens = 16000
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation("Calling Gemini for LIBRO_IVA_DIGITAL_COMPRAS generation");

        var response = await _httpClient.PostAsync(url, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Gemini API error: {Status} - {Content}", response.StatusCode, responseContent);
            throw new Exception($"Error al generar TXT de compras: {response.StatusCode}");
        }

        var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
        var txtContent = result
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        return CleanTxtOutput(txtContent);
    }

    private async Task<string> GenerateAlicuotasTxtWithGeminiAsync(
        List<GeminiVoucherResponseDto> vouchersData,
        VoucherReportDetailDto report)
    {
        var apiKey = _configuration["Gemini:ApiKey"];
        var model = _configuration["Gemini:Model"] ?? "gemini-3.8-flash";
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        var prompt = BuildAlicuotasPrompt(vouchersData, report);

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                maxOutputTokens = 16000
            }
        };

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation("Calling Gemini for LIBRO_IVA_DIGITAL_COMPRAS_ALICUOTAS generation");

        var response = await _httpClient.PostAsync(url, content);
        var responseContent = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Gemini API error: {Status} - {Content}", response.StatusCode, responseContent);
            throw new Exception($"Error al generar TXT de alícuotas: {response.StatusCode}");
        }

        var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
        var txtContent = result
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        return CleanTxtOutput(txtContent);
    }

    private string BuildComprasPrompt(List<GeminiVoucherResponseDto> vouchersData, VoucherReportDetailDto report)
    {
        var vouchersJson = JsonSerializer.Serialize(vouchersData, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        return $@"Eres un experto en el formato de archivos para ARCA (Agencia de Recaudación y Control Aduanero de Argentina).

Necesito que generes el archivo LIBRO_IVA_DIGITAL_COMPRAS en formato TXT de ANCHO FIJO (fixed-width) requerido por ARCA.

DATOS DEL PERIODO:
- Mes: {report.Month:D2}
- Año: {report.Year}
- Cliente: {report.ClientName}

FORMATO DE ANCHO FIJO - POSICIONES Y LONGITUDES:

Pos 1-8   (8):  Fecha formato AAAAMMDD (ej: 20260701)
Pos 9-11  (3):  Tipo Comprobante (ej: 001, 006, 011)
Pos 12-16 (5):  Punto Venta con ceros a la izquierda (ej: 00001)
Pos 17-36 (20): Número comprobante con ceros a la izquierda
Pos 37-38 (2):  Código Doc Cliente (80=CUIT)
Pos 39-58 (20): Número Doc Cliente con ceros a la izquierda
Pos 59-88 (30): Razón Social Cliente (rellenar con espacios a la derecha)
Pos 89-103(15): Importe Total (sin decimales, rellenar con ceros a izquierda, ej: 000000006837946 para 68379.46)
Pos 104-118(15): Importe No Gravado (formato igual)
Pos 119-133(15): Importe Exento
Pos 134-148(15): Percepción IVA
Pos 149-163(15): Percepción INAC
Pos 164-178(15): Percepción IIBB
Pos 179-193(15): Percepción Municipales
Pos 194-208(15): Impuestos Internos
Pos 209-211(3):  Código Moneda (PES)
Pos 212-221(10): Tipo Cambio (0001000000 para 1.000000)
Pos 222-222(1):  Cantidad Alícuotas IVA (ej: 1, 2)
Pos 223-223(1):  Espacio
Pos 224-224(1):  Código Operación (0=común)
Pos 225-239(15): Importe CF
Pos 240-249(10): Otros
Pos 250-299(50): Espacios en blanco

EJEMPLO REAL:
202607010010000100000000000000056908                8000000000030715470078MAPA SRL                      000000006837946000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000PES00010000001 00000000118675100000000000000000000000000                              000000000000000

REGLAS CRÍTICAS:
1. Cada línea debe tener EXACTAMENTE 300 caracteres
2. Fecha: AAAAMMDD (ej: 20260701 para 01/07/2026)
3. Importes SIN PUNTO DECIMAL, multiplicar por 100 (ej: 68379.46 → 000000006837946)
4. Números rellenar con CEROS a la izquierda
5. Textos rellenar con ESPACIOS a la derecha
6. Tipo Cambio: 0001000000 significa 1.000000
7. NO usar separadores, todo es ancho fijo

DATOS DE COMPROBANTES A PROCESAR:
{vouchersJson}

GENERA EL ARCHIVO TXT:
- Una línea por cada comprobante
- EXACTAMENTE 300 caracteres por línea
- NO incluyas encabezados ni comentarios
- NO incluyas markdown ni formato adicional
- SOLO el contenido del archivo TXT en formato de ancho fijo
- Usa los datos reales de los comprobantes
- Si falta algún dato, usa valores apropiados por defecto (ceros o espacios)";
    }

    private string BuildAlicuotasPrompt(List<GeminiVoucherResponseDto> vouchersData, VoucherReportDetailDto report)
    {
        var vouchersJson = JsonSerializer.Serialize(vouchersData, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        return $@"Eres un experto en el formato de archivos para ARCA (Agencia de Recaudación y Control Aduanero de Argentina).

Necesito que generes el archivo LIBRO_IVA_DIGITAL_COMPRAS_ALICUOTAS en formato TXT de ANCHO FIJO requerido por ARCA.

DATOS DEL PERIODO:
- Mes: {report.Month:D2}
- Año: {report.Year}
- Cliente: {report.ClientName}

FORMATO DE ANCHO FIJO - POSICIONES Y LONGITUDES:

Pos 1-3   (3):  Tipo Comprobante (ej: 001, 006, 011)
Pos 4-8   (5):  Punto Venta con ceros a la izquierda (ej: 00001)
Pos 9-28  (20): Número comprobante con ceros a la izquierda
Pos 29-30 (2):  Código Doc Cliente (80=CUIT)
Pos 31-50 (20): Número Doc Cliente con ceros a la izquierda
Pos 51-65 (15): Importe Neto Gravado (sin decimales, con ceros a izquierda)
Pos 66-69 (4):  Alícuota IVA (3=0%, 4=10.5%, 5=21%, 6=27%, 8=5%, 9=2.5%) con espacios
Pos 70-84 (15): Importe IVA (sin decimales, con ceros a izquierda)

TOTAL: 84 caracteres por línea

EJEMPLO:
Si un comprobante tiene múltiples alícuotas, genera UNA LÍNEA por cada una.

REGLAS CRÍTICAS:
1. Cada línea debe tener EXACTAMENTE 84 caracteres
2. Importes SIN PUNTO DECIMAL, multiplicar por 100
3. Números rellenar con CEROS a la izquierda
4. Código de alícuota: 4 caracteres alineado a la derecha con espacios
5. Si un comprobante tiene IVA 21% y 10.5%, generar 2 líneas separadas

CÓDIGOS DE ALÍCUOTA:
- 3 = 0%
- 4 = 10.5%
- 5 = 21%
- 6 = 27%
- 8 = 5%
- 9 = 2.5%

DATOS DE COMPROBANTES A PROCESAR:
{vouchersJson}

GENERA EL ARCHIVO TXT:
- Una línea por cada combinación comprobante-alícuota
- EXACTAMENTE 84 caracteres por línea
- NO incluyas encabezados ni comentarios
- NO incluyas markdown ni formato adicional
- SOLO el contenido del archivo TXT en formato de ancho fijo
- Usa los datos reales de las alícuotas extraídas";
    }

    private string? CleanTxtOutput(string? txtContent)
    {
        if (string.IsNullOrWhiteSpace(txtContent))
            return txtContent;

        // Remover bloques de código markdown si existen
        txtContent = txtContent.Replace("```txt", "").Replace("```", "");

        // Remover líneas de comentarios
        var lines = txtContent.Split('\n')
            .Where(line => !line.TrimStart().StartsWith("#"))
            .Where(line => !line.TrimStart().StartsWith("//"))
            .Where(line => !string.IsNullOrWhiteSpace(line));

        return string.Join("\n", lines).Trim();
    }

    public async Task<(string? comprasTxt, string? alicuotasTxt)> GenerateArcaTxtFromExcelAsync(
        Stream excelStream,
        int reportId,
        bool generateCompras = true,
        bool generateAlicuotas = true)
    {
        var startTime = DateTime.UtcNow;
        _logger.LogInformation("[PERF] Starting ARCA TXT generation from Excel for report {ReportId} at {Time}",
            reportId, startTime.ToString("yyyy-MM-dd HH:mm:ss.fff"));

        // Obtener info del reporte
        var reportStartTime = DateTime.UtcNow;
        var report = await _voucherReportService.GetReportByIdAsync(reportId);
        var reportElapsed = (DateTime.UtcNow - reportStartTime).TotalMilliseconds;
        _logger.LogInformation("[PERF] GetReportByIdAsync took {Ms}ms", reportElapsed);

        if (report == null)
        {
            throw new InvalidOperationException($"Reporte {reportId} no encontrado");
        }

        // Leer datos del Excel
        var parseStartTime = DateTime.UtcNow;
        var excelData = await ParseExcelDataAsync(excelStream);
        var parseElapsed = (DateTime.UtcNow - parseStartTime).TotalMilliseconds;
        _logger.LogInformation("[PERF] ParseExcelDataAsync took {Ms}ms, parsed {Count} rows",
            parseElapsed, excelData.Count);
        
        if (!excelData.Any())
        {
            throw new InvalidOperationException("El archivo Excel no contiene datos válidos");
        }

        string? comprasTxt = null;
        string? alicuotasTxt = null;

        // Procesar en lotes de 50 comprobantes para reducir llamadas a Gemini
        const int batchSize = 50;
        var comprasLines = new List<string>();
        var alicuotasLines = new List<string>();

        var batchProcessingStartTime = DateTime.UtcNow;

        for (int i = 0; i < excelData.Count; i += batchSize)
        {
            var batchStartTime = DateTime.UtcNow;
            var batch = excelData.Skip(i).Take(batchSize).ToList();
            var batchNumber = (i / batchSize) + 1;
            var totalBatches = (excelData.Count + batchSize - 1) / batchSize;

            _logger.LogInformation("[PERF] Processing batch {Current}/{Total} with {Count} vouchers at {Time}",
                batchNumber, totalBatches, batch.Count, batchStartTime.ToString("HH:mm:ss.fff"));

            if (generateCompras)
            {
                var comprasStart = DateTime.UtcNow;
                var batchCompras = await GenerateComprasTxtFromExcelDataAsync(batch, report);
                var comprasElapsed = (DateTime.UtcNow - comprasStart).TotalMilliseconds;
                _logger.LogInformation("[PERF] Batch {Batch} COMPRAS generation took {Ms}ms",
                    batchNumber, comprasElapsed);
                comprasLines.Add(batchCompras);
            }

            if (generateAlicuotas)
            {
                var alicuotasStart = DateTime.UtcNow;
                var batchAlicuotas = await GenerateAlicuotasTxtFromExcelDataAsync(batch, report);
                var alicuotasElapsed = (DateTime.UtcNow - alicuotasStart).TotalMilliseconds;
                _logger.LogInformation("[PERF] Batch {Batch} ALICUOTAS generation took {Ms}ms",
                    batchNumber, alicuotasElapsed);
                alicuotasLines.Add(batchAlicuotas);
            }

            var batchElapsed = (DateTime.UtcNow - batchStartTime).TotalMilliseconds;
            _logger.LogInformation("[PERF] Batch {Batch} total processing took {Ms}ms",
                batchNumber, batchElapsed);
        }

        var batchProcessingElapsed = (DateTime.UtcNow - batchProcessingStartTime).TotalMilliseconds;
        _logger.LogInformation("[PERF] All batch processing took {Ms}ms ({Seconds}s)",
            batchProcessingElapsed, batchProcessingElapsed / 1000);

        if (generateCompras)
        {
            var joinStart = DateTime.UtcNow;
            comprasTxt = string.Join("\n", comprasLines).Trim();
            var joinElapsed = (DateTime.UtcNow - joinStart).TotalMilliseconds;
            _logger.LogInformation("[PERF] Joining COMPRAS lines took {Ms}ms, total length: {Length}",
                joinElapsed, comprasTxt?.Length ?? 0);
        }

        if (generateAlicuotas)
        {
            var joinStart = DateTime.UtcNow;
            alicuotasTxt = string.Join("\n", alicuotasLines).Trim();
            var joinElapsed = (DateTime.UtcNow - joinStart).TotalMilliseconds;
            _logger.LogInformation("[PERF] Joining ALICUOTAS lines took {Ms}ms, total length: {Length}",
                joinElapsed, alicuotasTxt?.Length ?? 0);
        }

        var totalElapsed = (DateTime.UtcNow - startTime).TotalMilliseconds;
        _logger.LogInformation("[PERF] ✅ TOTAL generation time: {Ms}ms ({Seconds}s) for {Count} vouchers",
            totalElapsed, totalElapsed / 1000, excelData.Count);

        return (comprasTxt, alicuotasTxt);
    }

    private async Task<List<Dictionary<string, object?>>> ParseExcelDataAsync(Stream excelStream)
    {
        var result = new List<Dictionary<string, object?>>();

        using var package = new ExcelPackage(excelStream);
        var worksheet = package.Workbook.Worksheets[0]; // Primera hoja

        if (worksheet.Dimension == null)
        {
            return result;
        }

        // Leer encabezados
        var headers = new Dictionary<int, string>();
        for (int col = 1; col <= worksheet.Dimension.End.Column; col++)
        {
            var header = worksheet.Cells[1, col].Text?.Trim();
            if (!string.IsNullOrEmpty(header))
            {
                headers[col] = header;
            }
        }

        // Leer datos
        for (int row = 2; row <= worksheet.Dimension.End.Row; row++)
        {
            var rowData = new Dictionary<string, object?>();
            bool hasData = false;

            foreach (var (col, header) in headers)
            {
                var cellValue = worksheet.Cells[row, col].Text?.Trim();
                if (!string.IsNullOrEmpty(cellValue))
                {
                    rowData[header] = cellValue;
                    hasData = true;
                }
                else
                {
                    rowData[header] = null;
                }
            }

            if (hasData)
            {
                result.Add(rowData);
            }
        }

        return result;
    }

    private async Task<string> GenerateComprasTxtFromExcelDataAsync(
        List<Dictionary<string, object?>> excelData,
        VoucherReportDetailDto report)
    {
        var apiKey = _configuration["Gemini:ApiKey"];
        var model = _configuration["Gemini:Model"] ?? "gemini-3.8-flash";
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        var promptStart = DateTime.UtcNow;
        var prompt = BuildComprasPromptFromExcel(excelData, report);
        var promptElapsed = (DateTime.UtcNow - promptStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] BuildComprasPromptFromExcel took {Ms}ms, prompt length: {Length}",
            promptElapsed, prompt.Length);

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                maxOutputTokens = 16000
            }
        };

        var serializeStart = DateTime.UtcNow;
        var json = JsonSerializer.Serialize(requestBody);
        var serializeElapsed = (DateTime.UtcNow - serializeStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] Serializing request took {Ms}ms, payload size: {Size} bytes",
            serializeElapsed, json.Length);

        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation("[PERF] 🚀 Calling Gemini API for COMPRAS at {Time}",
            DateTime.UtcNow.ToString("HH:mm:ss.fff"));

        var apiCallStart = DateTime.UtcNow;
        var response = await _httpClient.PostAsync(url, content);
        var apiCallElapsed = (DateTime.UtcNow - apiCallStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] ⏱️ Gemini API call took {Ms}ms ({Seconds}s)",
            apiCallElapsed, apiCallElapsed / 1000);

        var readStart = DateTime.UtcNow;
        var responseContent = await response.Content.ReadAsStringAsync();
        var readElapsed = (DateTime.UtcNow - readStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] Reading response took {Ms}ms, response size: {Size} bytes",
            readElapsed, responseContent.Length);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Gemini API error: {Status} - {Content}", response.StatusCode, responseContent);
            throw new Exception($"Error al generar TXT de compras: {response.StatusCode}");
        }

        var deserializeStart = DateTime.UtcNow;
        var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
        var txtContent = result
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();
        var deserializeElapsed = (DateTime.UtcNow - deserializeStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] Deserializing response took {Ms}ms",
            deserializeElapsed);

        var cleanStart = DateTime.UtcNow;
        var cleaned = CleanTxtOutput(txtContent) ?? string.Empty;
        var cleanElapsed = (DateTime.UtcNow - cleanStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] CleanTxtOutput took {Ms}ms, output lines: {Lines}",
            cleanElapsed, cleaned.Split('\n').Length);

        return cleaned;
    }

    private async Task<string> GenerateAlicuotasTxtFromExcelDataAsync(
        List<Dictionary<string, object?>> excelData,
        VoucherReportDetailDto report)
    {
        var apiKey = _configuration["Gemini:ApiKey"];
        var model = _configuration["Gemini:Model"] ?? "gemini-3.8-flash";
        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent?key={apiKey}";

        var promptStart = DateTime.UtcNow;
        var prompt = BuildAlicuotasPromptFromExcel(excelData, report);
        var promptElapsed = (DateTime.UtcNow - promptStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] BuildAlicuotasPromptFromExcel took {Ms}ms, prompt length: {Length}",
            promptElapsed, prompt.Length);

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.1,
                maxOutputTokens = 16000
            }
        };

        var serializeStart = DateTime.UtcNow;
        var json = JsonSerializer.Serialize(requestBody);
        var serializeElapsed = (DateTime.UtcNow - serializeStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] Serializing request took {Ms}ms, payload size: {Size} bytes",
            serializeElapsed, json.Length);

        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation("[PERF] 🚀 Calling Gemini API for ALICUOTAS at {Time}",
            DateTime.UtcNow.ToString("HH:mm:ss.fff"));

        var apiCallStart = DateTime.UtcNow;
        var response = await _httpClient.PostAsync(url, content);
        var apiCallElapsed = (DateTime.UtcNow - apiCallStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] ⏱️ Gemini API call took {Ms}ms ({Seconds}s)",
            apiCallElapsed, apiCallElapsed / 1000);

        var readStart = DateTime.UtcNow;
        var responseContent = await response.Content.ReadAsStringAsync();
        var readElapsed = (DateTime.UtcNow - readStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] Reading response took {Ms}ms, response size: {Size} bytes",
            readElapsed, responseContent.Length);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("Gemini API error: {Status} - {Content}", response.StatusCode, responseContent);
            throw new Exception($"Error al generar TXT de alícuotas: {response.StatusCode}");
        }

        var deserializeStart = DateTime.UtcNow;
        var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
        var txtContent = result
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();
        var deserializeElapsed = (DateTime.UtcNow - deserializeStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] Deserializing response took {Ms}ms",
            deserializeElapsed);

        var cleanStart = DateTime.UtcNow;
        var cleaned = CleanTxtOutput(txtContent) ?? string.Empty;
        var cleanElapsed = (DateTime.UtcNow - cleanStart).TotalMilliseconds;
        _logger.LogInformation("[PERF] CleanTxtOutput took {Ms}ms, output lines: {Lines}",
            cleanElapsed, cleaned.Split('\n').Length);

        return cleaned;
    }

    private string BuildComprasPromptFromExcel(List<Dictionary<string, object?>> excelData, VoucherReportDetailDto report)
    {
        var dataJson = JsonSerializer.Serialize(excelData, new JsonSerializerOptions { WriteIndented = false });

        return $@"Genera LIBRO_IVA_DIGITAL_COMPRAS formato ARCA (ancho fijo, 300 caracteres por línea).

ESTRUCTURA (posiciones):
1-8: Fecha AAAAMMDD | 9-11: Tipo (001/006/011) | 12-16: PtoVenta 5dig | 17-36: Número 20dig | 37-38: CodDoc (80) | 39-58: CUIT 20dig | 59-88: RazónSocial 30car | 89-103: Total 15dig | 104-118: NoGrav 15dig | 119-133: Exento 15dig | 134-148: PercIVA 15dig | 149-163: PercINAC 15dig | 164-178: PercIIBB 15dig | 179-193: PercMun 15dig | 194-208: ImpInt 15dig | 209-211: PES | 212-221: 0001000000 | 222: CantAliq | 223: espacio | 224: 0 | 225-239: CF 15dig | 240-249: 10 espacios | 250-299: 50 espacios

DATOS: {dataJson}

REGLAS:
- Importes sin decimales (x100)
- Números: ceros izquierda
- Textos: espacios derecha
- Fecha DD/MM/YYYY → AAAAMMDD
- Tipo A=001 B=006 C=011

GENERA SOLO LAS LÍNEAS (300 car c/u, sin comentarios):";
    }

    private string BuildAlicuotasPromptFromExcel(List<Dictionary<string, object?>> excelData, VoucherReportDetailDto report)
    {
        var dataJson = JsonSerializer.Serialize(excelData, new JsonSerializerOptions { WriteIndented = false });

        return $@"Genera LIBRO_IVA_DIGITAL_COMPRAS_ALICUOTAS formato ARCA (ancho fijo, 84 caracteres por línea).

ESTRUCTURA (posiciones):
1-3: Tipo | 4-8: PtoVenta | 9-28: Número | 29-30: 80 | 31-50: CUIT | 51-65: NetoGrav | 66-69: Aliq (   5=21%,   4=10.5%,   6=27%) | 70-84: IVA

DATOS: {dataJson}

REGLAS:
- Importes sin decimales (x100)
- Si fila tiene NETO 21 e IVA 21 → línea con aliq=   5
- Si fila tiene NETO 10.5 e IVA 10.5 → línea con aliq=   4  
- Si fila tiene NETO 27 e IVA 27 → línea con aliq=   6
- Múltiples alícuotas → múltiples líneas

GENERA SOLO LAS LÍNEAS (84 car c/u, sin comentarios):";
    }

    #region Generación Directa (Sin Gemini)

    /// <summary>
    /// Genera archivos ARCA TXT desde Excel usando mapeo directo (sin IA)
    /// Más rápido y confiable, pero requiere formato Excel exacto
    /// </summary>
    public async Task<(string? comprasTxt, string? alicuotasTxt)> GenerateArcaTxtFromExcelDirectAsync(
        Stream excelStream,
        int reportId,
        bool generateCompras = true,
        bool generateAlicuotas = true)
    {
        var startTime = DateTime.UtcNow;
        _logger.LogInformation("[DIRECT] Starting ARCA TXT generation (direct mapping) for report {ReportId}",
            reportId);

        // Obtener info del reporte
        var report = await _voucherReportService.GetReportByIdAsync(reportId);
        if (report == null)
        {
            throw new InvalidOperationException($"Reporte {reportId} no encontrado");
        }

        // Leer datos del Excel
        var parseStart = DateTime.UtcNow;
        var excelData = await ParseExcelDataAsync(excelStream);
        var parseElapsed = (DateTime.UtcNow - parseStart).TotalMilliseconds;
        _logger.LogInformation("[DIRECT] ParseExcelDataAsync took {Ms}ms, parsed {Count} rows",
            parseElapsed, excelData.Count);

        if (!excelData.Any())
        {
            throw new InvalidOperationException("El archivo Excel no contiene datos válidos");
        }

        string? comprasTxt = null;
        string? alicuotasTxt = null;

        if (generateCompras)
        {
            var comprasStart = DateTime.UtcNow;
            comprasTxt = GenerateComprasTxtDirect(excelData, report);
            var comprasElapsed = (DateTime.UtcNow - comprasStart).TotalMilliseconds;
            _logger.LogInformation("[DIRECT] COMPRAS generation took {Ms}ms, {Lines} lines",
                comprasElapsed, comprasTxt.Split('\n').Length);
        }

        if (generateAlicuotas)
        {
            var alicuotasStart = DateTime.UtcNow;
            alicuotasTxt = GenerateAlicuotasTxtDirect(excelData, report);
            var alicuotasElapsed = (DateTime.UtcNow - alicuotasStart).TotalMilliseconds;
            _logger.LogInformation("[DIRECT] ALICUOTAS generation took {Ms}ms, {Lines} lines",
                alicuotasElapsed, alicuotasTxt?.Split('\n').Length ?? 0);
        }

        var totalElapsed = (DateTime.UtcNow - startTime).TotalMilliseconds;
        _logger.LogInformation("[DIRECT] ✅ TOTAL generation time: {Ms}ms for {Count} vouchers",
            totalElapsed, excelData.Count);

        return (comprasTxt, alicuotasTxt);
    }

    private string GenerateComprasTxtDirect(
        List<Dictionary<string, object?>> excelData,
        VoucherReportDetailDto report)
    {
        var lines = new List<string>();

        _logger.LogInformation("[DIRECT] Generando archivo COMPRAS para {Count} registros", excelData.Count);

        int rowNumber = 0;
        foreach (var row in excelData)
        {
            rowNumber++;
            try
            {
                var line = BuildComprasLine(row);
                lines.Add(line);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[DIRECT] Error building COMPRAS line #{RowNumber}: {Row}",
                    rowNumber, System.Text.Json.JsonSerializer.Serialize(row));
                throw;
            }
        }

        _logger.LogInformation("[DIRECT] COMPRAS generado exitosamente con {Count} líneas", lines.Count);
        return string.Join("\r\n", lines);
    }

    private string GenerateAlicuotasTxtDirect(
        List<Dictionary<string, object?>> excelData,
        VoucherReportDetailDto report)
    {
        var lines = new List<string>();

        _logger.LogInformation("[DIRECT] Generando archivo ALICUOTAS para {Count} registros", excelData.Count);

        int rowNumber = 0;
        foreach (var row in excelData)
        {
            rowNumber++;
            try
            {
                var alicuotaLines = BuildAlicuotasLines(row);
                lines.AddRange(alicuotaLines);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[DIRECT] Error building ALICUOTAS lines #{RowNumber}: {Row}",
                    rowNumber, System.Text.Json.JsonSerializer.Serialize(row));
                throw;
            }
        }

        _logger.LogInformation("[DIRECT] ALICUOTAS generado exitosamente con {Count} líneas", lines.Count);
        return string.Join("\r\n", lines);
    }

    /// <summary>
    /// Construye una línea de 325 caracteres para el archivo de COMPRAS
    /// según especificaciones AFIP/ARCA
    /// </summary>
    private string BuildComprasLine(Dictionary<string, object?> row)
    {
        var sb = new StringBuilder();

        // 1-8: Fecha de emisión (AAAAMMDD)
        var fecha = ParseFecha(GetValue(row, "Fecha de Emisión"));
        sb.Append(FormatFecha(fecha));

        // 9-11: Tipo de comprobante (3 dígitos)
        var tipoComprobanteStr = GetValue(row, "Tipo de Comprobante");
        var tipoComprobante = ParseTipoComprobante(tipoComprobanteStr);
        
        _logger.LogDebug(
            "Procesando comprobante: Tipo original='{TipoOriginal}', Tipo convertido={TipoConvertido}",
            tipoComprobanteStr, tipoComprobante);
        
        sb.Append(FormatNumeric(tipoComprobante, 3));

        // 12-16: Punto de venta (5 dígitos)
        var puntoVenta = ParseInt(GetValue(row, "Punto de Venta"));
        sb.Append(FormatNumeric(puntoVenta, 5));

        // 17-36: Número de comprobante (20 dígitos)
        var numero = ParseLong(GetValue(row, "Número"));
        sb.Append(FormatNumeric(numero, 20));

        // 37-52: Despacho de importación (16 espacios)
        sb.Append(new string(' ', 16));

        // 53-54: Código documento del vendedor (80 para CUIT)
        sb.Append("80");

        // 55-74: Número de documento del vendedor (20 dígitos)
        var cuitStr = GetValue(row, "Número de Documento del Cliente");
        var cuit = ParseCuit(cuitStr);
        
        _logger.LogDebug(
            "Procesando CUIT: CUIT original='{CuitOriginal}', CUIT convertido={CuitConvertido}",
            cuitStr, cuit);
        
        sb.Append(FormatNumeric(cuit, 20));

        // 75-104: Razón social del vendedor (30 caracteres)
        var razonSocial = GetValue(row, "Razon Social de Cliente") ?? "";
        
        _logger.LogDebug(
            "Procesando Razón Social: '{RazonSocial}'",
            razonSocial);
        
        sb.Append(FormatText(razonSocial, 30));

        // 105-119: Importe total (15 dígitos en centavos)
        var importeTotal = ParseDecimal(GetValue(row, "Importe Total del Comprobante"));
        sb.Append(FormatImporte(importeTotal, 15));

        // 120-134: Importe no gravado (15 dígitos)
        var noGravado = ParseDecimal(GetValue(row, "Impuestos Internos / No Gravado"));
        sb.Append(FormatImporte(noGravado, 15));

        // 135-149: Importe exento (15 dígitos)
        var exento = ParseDecimal(GetValue(row, "Importe Exento"));
        sb.Append(FormatImporte(exento, 15));

        // 150-164: Percepciones IVA (15 dígitos)
        var percIva = ParseDecimal(GetValue(row, "IVA"));
        sb.Append(FormatImporte(percIva, 15));

        // 165-179: Percepciones Impuestos Nacionales (15 dígitos)
        var percImpNac = ParseDecimal(GetValue(row, "IMP NAC"));
        sb.Append(FormatImporte(percImpNac, 15));

        // 180-194: Percepciones IIBB (15 dígitos)
        var percIibb = ParseDecimal(GetValue(row, "IBB"));
        sb.Append(FormatImporte(percIibb, 15));

        // 195-209: Percepciones Municipales (15 dígitos)
        sb.Append(FormatImporte(0, 15));

        // 210-224: Impuestos Internos (15 dígitos)
        var impInt = ParseDecimal(GetValue(row, "Impuestos Internos / No Gravado"));
        sb.Append(FormatImporte(impInt, 15));

        // 225-227: Código de moneda (PES)
        sb.Append("PES");

        // 228-237: Tipo de cambio (0001000000 = 1,000000)
        sb.Append("0001000000");

        // 238: Cantidad de alícuotas de IVA
        var cantAlicuotas = CalculateCantidadAlicuotas(row);
        sb.Append(cantAlicuotas.ToString());

        // 239: Código de operación (0 = común)
        sb.Append("0");

        // 240-254: Crédito fiscal computable (15 dígitos)
        var creditoFiscal = CalculateCreditoFiscal(row);
        sb.Append(FormatImporte(creditoFiscal, 15));

        // 255-269: Importe otros tributos (15 dígitos)
        sb.Append(FormatImporte(0, 15));

        // 270-280: CUIT Emisor/Corredor (11 ceros)
        sb.Append(new string('0', 11));

        // 281-310: Denominación del Corredor (30 espacios)
        sb.Append(new string(' ', 30));

        // 311-325: IVA Comisión (15 ceros)
        sb.Append(new string('0', 15));

        var result = sb.ToString();

        // Validar longitud
        if (result.Length != 325)
        {
            throw new InvalidOperationException(
                $"La línea de COMPRAS debe tener 325 caracteres, generó {result.Length}");
        }

        return result;
    }

    /// <summary>
    /// Construye líneas de 84 caracteres para el archivo de ALICUOTAS
    /// Una línea por cada alícuota presente en el comprobante
    /// </summary>
    private List<string> BuildAlicuotasLines(Dictionary<string, object?> row)
    {
        var lines = new List<string>();

        // Obtener datos comunes del comprobante
        var tipoComprobanteStr = GetValue(row, "Tipo de Comprobante");
        var tipoComprobante = ParseTipoComprobante(tipoComprobanteStr);
        var puntoVenta = ParseInt(GetValue(row, "Punto de Venta"));
        var numero = ParseLong(GetValue(row, "Número"));
        var cuitStr = GetValue(row, "Número de Documento del Cliente");
        var cuit = ParseCuit(cuitStr);

        _logger.LogDebug(
            "BuildAlicuotasLines: Tipo='{TipoOriginal}'→{TipoConvertido}, CUIT='{CuitOriginal}'→{CuitConvertido}, PV={PV}, Num={Num}",
            tipoComprobanteStr, tipoComprobante, cuitStr, cuit, puntoVenta, numero);

        // Procesar cada alícuota presente
        var alicuotas = new[]
        {
            new { Neto = "NETO 21", Iva = "IVA 21", Codigo = "0005" },      // 21%
            new { Neto = "NETO 10,5", Iva = "IVA 10,5", Codigo = "0004" },  // 10.5%
            new { Neto = "NETO 27", Iva = "IVA 27", Codigo = "0006" },      // 27%
            new { Neto = "Neto 0", Iva = "IVA", Codigo = "0003" }           // 0%
        };

        foreach (var alicuota in alicuotas)
        {
            var neto = ParseDecimal(GetValue(row, alicuota.Neto));
            var iva = ParseDecimal(GetValue(row, alicuota.Iva));

            // Solo generar línea si hay neto o iva para esta alícuota
            if (neto > 0 || iva > 0)
            {
                var line = BuildAlicuotaLine(
                    tipoComprobante,
                    puntoVenta,
                    numero,
                    cuit,
                    neto,
                    alicuota.Codigo,
                    iva
                );
                lines.Add(line);
                
                _logger.LogDebug(
                    "Generada línea alícuota: Código={Codigo}, Neto={Neto}, IVA={Iva}",
                    alicuota.Codigo, neto, iva);
            }
        }

        return lines;
    }

    private string BuildAlicuotaLine(
        int tipoComprobante,
        int puntoVenta,
        long numero,
        long cuit,
        decimal netoGravado,
        string codigoAlicuota,
        decimal importeIva)
    {
        var sb = new StringBuilder();

        // 1-3: Tipo de comprobante (3 dígitos)
        sb.Append(FormatNumeric(tipoComprobante, 3));

        // 4-8: Punto de venta (5 dígitos)
        sb.Append(FormatNumeric(puntoVenta, 5));

        // 9-28: Número de comprobante (20 dígitos)
        sb.Append(FormatNumeric(numero, 20));

        // 29-30: Código documento (80 para CUIT)
        sb.Append("80");

        // 31-50: Número de documento (20 dígitos)
        sb.Append(FormatNumeric(cuit, 20));

        // 51-65: Importe Neto Gravado (15 dígitos en centavos)
        sb.Append(FormatImporte(netoGravado, 15));

        // 66-69: Código de Alícuota (4 dígitos)
        sb.Append(codigoAlicuota);

        // 70-84: Impuesto Liquidado (15 dígitos en centavos)
        sb.Append(FormatImporte(importeIva, 15));

        var result = sb.ToString();

        // Validar longitud
        if (result.Length != 84)
        {
            throw new InvalidOperationException(
                $"La línea de ALICUOTAS debe tener 84 caracteres, generó {result.Length}");
        }

        return result;
    }

    #region Funciones de Formateo

    private string? GetValue(Dictionary<string, object?> row, string key)
    {
        if (row.TryGetValue(key, out var value))
        {
            return value?.ToString()?.Trim();
        }
        return null;
    }

    private DateTime ParseFecha(string? fechaStr)
    {
        if (string.IsNullOrWhiteSpace(fechaStr))
            return DateTime.Now;

        // Intentar varios formatos: DD/MM/YYYY, DD-MM-YYYY, YYYY-MM-DD
        var formats = new[] { "dd/MM/yyyy", "dd-MM-yyyy", "yyyy-MM-dd", "d/M/yyyy" };
        
        if (DateTime.TryParseExact(fechaStr, formats, null, 
            System.Globalization.DateTimeStyles.None, out var fecha))
        {
            return fecha;
        }

        if (DateTime.TryParse(fechaStr, out fecha))
        {
            return fecha;
        }

        _logger.LogWarning("[DIRECT] Could not parse fecha: {Fecha}, using current date", fechaStr);
        return DateTime.Now;
    }

    private string FormatFecha(DateTime fecha)
    {
        return fecha.ToString("yyyyMMdd");
    }

    private int ParseTipoComprobante(string? tipo)
    {
        if (string.IsNullOrWhiteSpace(tipo))
            return 1;

        tipo = tipo.ToUpper().Trim();

        // Mapeo de tipos de comprobantes según AFIP/ARCA
        // Referencia: https://www.afip.gob.ar/fe/documentos/TABLADETIPODECOMPROBANTE.xls
        return tipo switch
        {
            // Facturas A
            "FACTURA A" or "A" or "FA" or "001" or "1" => 1,
            
            // Notas de Débito A
            "NOTA DE DEBITO A" or "NOTA DE DÉBITO A" or "NDA" or "ND A" or "002" or "2" => 2,
            
            // Notas de Crédito A
            "NOTA DE CREDITO A" or "NOTA DE CRÉDITO A" or "NCA" or "NC A" or "003" or "3" => 3,
            
            // Facturas B
            "FACTURA B" or "B" or "FB" or "006" or "6" => 6,
            
            // Notas de Débito B
            "NOTA DE DEBITO B" or "NOTA DE DÉBITO B" or "NDB" or "ND B" or "007" or "7" => 7,
            
            // Notas de Crédito B
            "NOTA DE CREDITO B" or "NOTA DE CRÉDITO B" or "NCB" or "NC B" or "008" or "8" => 8,
            
            // Facturas C
            "FACTURA C" or "C" or "FC" or "011" or "11" => 11,
            
            // Notas de Débito C
            "NOTA DE DEBITO C" or "NOTA DE DÉBITO C" or "NDC" or "ND C" or "012" or "12" => 12,
            
            // Notas de Crédito C
            "NOTA DE CREDITO C" or "NOTA DE CRÉDITO C" or "NCC" or "NC C" or "013" or "13" => 13,
            
            // Tickets
            "TICKET" or "TICKETS" or "TICKET FACTURA A" or "083" or "83" => 83,
            
            // Ticket Factura B
            "TICKET FACTURA B" or "TFB" or "111" => 111,
            
            // Si no coincide con ninguno, intentar parsear como número
            _ => int.TryParse(tipo, out var num) ? num : 1
        };
    }

    private int ParseInt(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        // Remover caracteres no numéricos excepto el signo negativo
        value = new string(value.Where(c => char.IsDigit(c) || c == '-').ToArray());

        return int.TryParse(value, out var result) ? result : 0;
    }

    private long ParseLong(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        // Remover caracteres no numéricos excepto el signo negativo
        value = new string(value.Where(c => char.IsDigit(c) || c == '-').ToArray());

        return long.TryParse(value, out var result) ? result : 0;
    }

    private long ParseCuit(string? cuit)
    {
        if (string.IsNullOrWhiteSpace(cuit))
            return 0;

        // Remover guiones y espacios
        cuit = cuit.Replace("-", "").Replace(" ", "").Trim();

        return long.TryParse(cuit, out var result) ? result : 0;
    }

    private decimal ParseDecimal(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return 0;

        // Normalizar: reemplazar coma por punto para decimales
        value = value.Replace(",", ".");

        // Remover separadores de miles
        value = System.Text.RegularExpressions.Regex.Replace(value, @"(?<=\d)\.(?=\d{3}(\D|$))", "");

        return decimal.TryParse(value, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var result) ? result : 0;
    }

    private string FormatNumeric(long value, int length)
    {
        return value.ToString().PadLeft(length, '0');
    }

    private string FormatNumeric(int value, int length)
    {
        return value.ToString().PadLeft(length, '0');
    }

    private string FormatText(string text, int length)
    {
        if (string.IsNullOrEmpty(text))
            return new string(' ', length);

        // Remover caracteres especiales y normalizar
        text = text.Trim();
        
        if (text.Length > length)
            return text.Substring(0, length);

        return text.PadRight(length, ' ');
    }

    private string FormatImporte(decimal importe, int length)
    {
        // Convertir a centavos (multiplicar por 100)
        var centavos = (long)Math.Round(importe * 100, 0, MidpointRounding.AwayFromZero);
        
        return centavos.ToString().PadLeft(length, '0');
    }

    private int CalculateCantidadAlicuotas(Dictionary<string, object?> row)
    {
        var count = 0;

        if (ParseDecimal(GetValue(row, "NETO 21")) > 0) count++;
        if (ParseDecimal(GetValue(row, "NETO 10,5")) > 0) count++;
        if (ParseDecimal(GetValue(row, "NETO 27")) > 0) count++;
        if (ParseDecimal(GetValue(row, "Neto 0")) > 0) count++;

        return count;
    }

    private decimal CalculateCreditoFiscal(Dictionary<string, object?> row)
    {
        // Sumar todos los IVAs
        var iva21 = ParseDecimal(GetValue(row, "IVA 21"));
        var iva105 = ParseDecimal(GetValue(row, "IVA 10,5"));
        var iva27 = ParseDecimal(GetValue(row, "IVA 27"));

        return iva21 + iva105 + iva27;
    }

    #endregion

    #endregion
}
