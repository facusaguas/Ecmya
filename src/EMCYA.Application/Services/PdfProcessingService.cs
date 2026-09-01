using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace EMCYA.Application.Services;

/// <summary>
/// Service for processing PDF files and extracting monthly report data
/// </summary>
public class PdfProcessingService : IPdfProcessingService
{
    private readonly ILogger<PdfProcessingService> _logger;

    public PdfProcessingService(ILogger<PdfProcessingService> logger)
    {
        _logger = logger;
    }

    public async Task<decimal?> ExtractF931TotalAsync(string filePath)
    {
        try
        {
            _logger.LogInformation("Extracting F931 data from: {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("F931 PDF file not found: {FilePath}", filePath);
                return null;
            }

            var text = await ExtractTextFromPdfAsync(filePath);
            if (string.IsNullOrEmpty(text))
            {
                _logger.LogWarning("No text extracted from F931 PDF");
                return null;
            }

            // Find section "VIII - MONTOS QUE SE INGRESAN"
            var sectionPattern = @"VIII\s*-\s*MONTOS\s*QUE\s*SE\s*INGRESAN([\s\S]*?)(?=Forma\s*de\s*Pago|$)";
            var match = Regex.Match(text, sectionPattern, RegexOptions.IgnoreCase);

            if (!match.Success)
            {
                _logger.LogWarning("Section 'VIII - MONTOS QUE SE INGRESAN' not found in F931 PDF");
                return null;
            }

            var sectionText = match.Groups[1].Value;
            _logger.LogDebug("Found section VIII in F931: {Section}", sectionText);

            // Extract all monetary values from the section
            // Pattern matches numbers with format: 1.234.567,89 or 1234567,89
            var valuePattern = @"(\d{1,3}(?:\.\d{3})*,\d{2})";
            var valueMatches = Regex.Matches(sectionText, valuePattern);

            decimal total = 0;
            var extractedValues = new List<decimal>();

            foreach (Match valueMatch in valueMatches)
            {
                var valueStr = valueMatch.Groups[1].Value;
                // Convert Spanish format to decimal: 1.234.567,89 -> 1234567.89
                var normalizedValue = valueStr.Replace(".", "").Replace(",", ".");
                
                if (decimal.TryParse(normalizedValue, System.Globalization.NumberStyles.Any, 
                    System.Globalization.CultureInfo.InvariantCulture, out var value))
                {
                    extractedValues.Add(value);
                    total += value;
                }
            }

            _logger.LogInformation(
                "Extracted {Count} values from F931 PDF. Total: {Total}. Values: {Values}",
                extractedValues.Count, total, string.Join(", ", extractedValues));

            return await Task.FromResult(total);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting data from F931 PDF: {FilePath}", filePath);
            return null;
        }
    }

    public async Task<decimal?> ExtractSPTotalAsync(string filePath)
    {
        try
        {
            _logger.LogInformation("Extracting SP data from: {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("SP PDF file not found: {FilePath}", filePath);
                return null;
            }

            var text = await ExtractTextFromPdfAsync(filePath);
            if (string.IsNullOrEmpty(text))
            {
                _logger.LogWarning("No text extracted from SP PDF");
                return null;
            }

            _logger.LogDebug("Extracted text from SP PDF (length: {Length} chars)", text.Length);

            // SP (Sindicato de Pasteleros) - Formulario F621
            // El valor está en una línea que contiene solo "X [VALOR]"
            // Ejemplo: "X 677.400,08"
            
            var patterns = new[]
            {
                // Patrón principal: "X" seguido de espacios y el valor
                @"^\s*X\s+(\d{1,3}(?:\.\d{3})*,\d{2})\s*$",
                // Patrón alternativo: "X" seguido del valor en cualquier parte de la línea
                @"\bX\s+(\d{1,3}(?:\.\d{3})*,\d{2})",
                // Patrón con saltos de línea
                @"X[\s\r\n]+(\d{1,3}(?:\.\d{3})*,\d{2})",
                // Patrón buscando después de múltiples ceros (aparecen antes en el documento)
                @"0,00\s+X\s+(\d{1,3}(?:\.\d{3})*,\d{2})",
            };

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);
                if (match.Success)
                {
                    var valueStr = match.Groups[1].Value;
                    var normalizedValue = valueStr.Replace(".", "").Replace(",", ".");
                    
                    if (decimal.TryParse(normalizedValue, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var value))
                    {
                        _logger.LogInformation("Extracted SP total (F621) using pattern: {Pattern}. Value: {Value}", pattern, value);
                        return await Task.FromResult(value);
                    }
                }
            }

            // Patrón de respaldo: buscar el último valor numérico grande antes de "IMPORTE EN LETRAS"
            // que aparezca junto a una "X"
            var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = lines.Length - 1; i >= 0; i--)
            {
                var line = lines[i].Trim();
                
                // Si encontramos "IMPORTE EN LETRAS", el valor debe estar en las líneas anteriores
                if (line.Contains("IMPORTE EN LETRAS", StringComparison.OrdinalIgnoreCase))
                {
                    // Buscar hacia atrás las últimas 10 líneas
                    for (int j = i - 1; j >= Math.Max(0, i - 10); j--)
                    {
                        var prevLine = lines[j].Trim();
                        if (prevLine.StartsWith("X", StringComparison.OrdinalIgnoreCase))
                        {
                            var valueMatch = Regex.Match(prevLine, @"X\s+(\d{1,3}(?:\.\d{3})*,\d{2})");
                            if (valueMatch.Success)
                            {
                                var valueStr = valueMatch.Groups[1].Value;
                                var normalizedValue = valueStr.Replace(".", "").Replace(",", ".");
                                
                                if (decimal.TryParse(normalizedValue, System.Globalization.NumberStyles.Any,
                                    System.Globalization.CultureInfo.InvariantCulture, out var value))
                                {
                                    _logger.LogInformation("Extracted SP total (F621) using backup method. Value: {Value}", value);
                                    return await Task.FromResult(value);
                                }
                            }
                        }
                    }
                    break;
                }
            }

            _logger.LogWarning("Could not extract SP total from F621 PDF using any pattern");
            _logger.LogDebug("SP PDF Text (last 500 chars): {Text}", 
                text.Length > 500 ? text.Substring(text.Length - 500) : text);
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting data from SP PDF: {FilePath}", filePath);
            return null;
        }
    }

    public async Task<decimal?> ExtractSOIPATotalAsync(string filePath)
    {
        try
        {
            _logger.LogInformation("Extracting SOIPA data from: {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("SOIPA PDF file not found: {FilePath}", filePath);
                return null;
            }

            var text = await ExtractTextFromPdfAsync(filePath);
            if (string.IsNullOrEmpty(text))
            {
                _logger.LogWarning("No text extracted from SOIPA PDF");
                return null;
            }

            // TODO: Implement SOIPA-specific extraction logic
            return await ExtractTotalFromGenericPdfAsync(text, "SOIPA");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting data from SOIPA PDF: {FilePath}", filePath);
            return null;
        }
    }

    public async Task<decimal?> ExtractUTHGRATotalAsync(string filePath)
    {
        try
        {
            _logger.LogInformation("Extracting UTHGRA data from: {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("UTHGRA PDF file not found: {FilePath}", filePath);
                return null;
            }

            var text = await ExtractTextFromPdfAsync(filePath);
            if (string.IsNullOrEmpty(text))
            {
                _logger.LogWarning("No text extracted from UTHGRA PDF");
                return null;
            }

            _logger.LogDebug("Extracted text from UTHGRA PDF (length: {Length} chars)", text.Length);

            // UTHGRA - Buscar "TOTAL DEPOSITADO"
            // El texto aparece como:
            // RECARGOS TOTAL DEPOSITADO
            // 0,00     133.033,94
            // o también podría ser:
            // RECARGOS TOTAL DEPOSITADO
            // 1.500,00 134.533,94
            // Siempre necesitamos el SEGUNDO valor de la línea (columna TOTAL DEPOSITADO)
            
            // Primero, intentar capturar específicamente el segundo valor
            var patterns = new[]
            {
                // Patrón 1: Captura explícitamente el segundo valor (columna TOTAL DEPOSITADO)
                // Ignora el primer valor con (?:...) grupo no capturador
                @"TOTAL\s+DEPOSITADO[\s\r\n]+[\d,\.]+\s+(\d{1,3}(?:\.\d{3})*,\d{2})",
                
                // Patrón 2: Con RECARGOS en el encabezado
                @"RECARGOS\s+TOTAL\s+DEPOSITADO[\s\r\n]+[\d,\.]+\s+(\d{1,3}(?:\.\d{3})*,\d{2})",
                
                // Patrón 3: Más flexible, acepta cualquier formato de primer valor
                @"TOTAL\s+DEPOSITADO[\s\r\n]+\d+(?:[,\.]\d+)*\s+(\d{1,3}(?:\.\d{3})*,\d{2})",
            };

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);
                if (match.Success)
                {
                    var valueStr = match.Groups[1].Value;
                    var normalizedValue = valueStr.Replace(".", "").Replace(",", ".");
                    
                    if (decimal.TryParse(normalizedValue, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var value))
                    {
                        _logger.LogInformation("Extracted UTHGRA 'TOTAL DEPOSITADO' (second column) using pattern: {Pattern}. Value: {Value}", pattern, value);
                        return await Task.FromResult(value);
                    }
                }
            }

            // Si ningún patrón funcionó, método de respaldo más inteligente
            // Buscar "TOTAL DEPOSITADO" y tomar el SEGUNDO valor numérico después
            _logger.LogDebug("Trying fallback method: searching for second value after TOTAL DEPOSITADO");
            
            var depositadoIndex = text.IndexOf("TOTAL DEPOSITADO", StringComparison.OrdinalIgnoreCase);
            
            if (depositadoIndex >= 0)
            {
                // Tomar el texto después de "TOTAL DEPOSITADO"
                var textAfterDepositado = text.Substring(depositadoIndex + "TOTAL DEPOSITADO".Length);
                
                // Buscar todos los valores numéricos (con o sin puntos de miles)
                var allValuesPattern = @"(\d{1,3}(?:\.\d{3})*,\d{2})";
                var matches = Regex.Matches(textAfterDepositado, allValuesPattern);
                
                if (matches.Count >= 2)
                {
                    // Tomar el SEGUNDO valor (índice 1)
                    var valueStr = matches[1].Groups[1].Value;
                    var normalizedValue = valueStr.Replace(".", "").Replace(",", ".");
                    
                    if (decimal.TryParse(normalizedValue, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var value))
                    {
                        _logger.LogInformation("Extracted UTHGRA 'TOTAL DEPOSITADO' using fallback method (second value). Value: {Value}", value);
                        return await Task.FromResult(value);
                    }
                }
                else if (matches.Count == 1)
                {
                    // Si solo hay un valor, es probablemente el total (sin recargos)
                    var valueStr = matches[0].Groups[1].Value;
                    var normalizedValue = valueStr.Replace(".", "").Replace(",", ".");
                    
                    if (decimal.TryParse(normalizedValue, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var value))
                    {
                        _logger.LogInformation("Extracted UTHGRA 'TOTAL DEPOSITADO' using fallback method (single value). Value: {Value}", value);
                        return await Task.FromResult(value);
                    }
                }
            }

            _logger.LogWarning("Could not extract UTHGRA 'TOTAL DEPOSITADO' from PDF using any pattern");
            _logger.LogDebug("UTHGRA PDF Text: {Text}", text);
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting data from UTHGRA PDF: {FilePath}", filePath);
            return null;
        }
    }

    /// <summary>
    /// Extracts UTHGRA total from multiple PDF files and sums them
    /// UTHGRA requires processing 3 separate PDF files and summing their "TOTAL DEPOSITADO" values
    /// </summary>
    public async Task<decimal?> ExtractUTHGRATotalFromMultipleFilesAsync(List<string> filePaths)
    {
        try
        {
            if (filePaths == null || filePaths.Count == 0)
            {
                _logger.LogWarning("No UTHGRA files provided");
                return null;
            }

            _logger.LogInformation("Extracting UTHGRA data from {Count} files", filePaths.Count);

            decimal total = 0;
            var extractedValues = new List<decimal>();

            foreach (var filePath in filePaths)
            {
                var value = await ExtractUTHGRATotalAsync(filePath);
                if (value.HasValue)
                {
                    extractedValues.Add(value.Value);
                    total += value.Value;
                    _logger.LogInformation("File {File}: TOTAL DEPOSITADO = {Value}", Path.GetFileName(filePath), value.Value);
                }
                else
                {
                    _logger.LogWarning("Could not extract value from UTHGRA file: {File}", Path.GetFileName(filePath));
                }
            }

            if (extractedValues.Count == 0)
            {
                _logger.LogWarning("No values extracted from any UTHGRA files");
                return null;
            }

            _logger.LogInformation(
                "UTHGRA Total: {Total} (sum of {Count} files: {Values})", 
                total, 
                extractedValues.Count, 
                string.Join(" + ", extractedValues.Select(v => v.ToString("N2"))));

            return total;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting UTHGRA data from multiple files");
            return null;
        }
    }

    public async Task<decimal?> ExtractAutonomosTotalAsync(string filePath)
    {
        try
        {
            _logger.LogInformation("Extracting AUTONOMOS data from: {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("AUTONOMOS PDF file not found: {FilePath}", filePath);
                return null;
            }

            var text = await ExtractTextFromPdfAsync(filePath);
            if (string.IsNullOrEmpty(text))
            {
                _logger.LogWarning("No text extracted from AUTONOMOS PDF");
                return null;
            }

            _logger.LogDebug("Extracted text from AUTONOMOS PDF (length: {Length} chars)", text.Length);

            // AUTONOMOS - VEP (Volante Electrónico de Pago) de ARCA
            // El valor está al lado de "Importe total a pagar"
            // Ejemplo: "Importe total a pagar $103.661,07"
            
            var patterns = new[]
            {
                // Patrón principal: "Importe total a pagar" seguido del valor
                @"Importe\s+total\s+a\s+pagar\s+\$?\s*(\d{1,3}(?:\.\d{3})*,\d{2})",
                // Patrón con saltos de línea
                @"Importe\s+total\s+a\s+pagar[\s\r\n]+\$?\s*(\d{1,3}(?:\.\d{3})*,\d{2})",
                // Patrón más flexible (por si hay variaciones)
                @"total\s+a\s+pagar[:\s]+\$?\s*(\d{1,3}(?:\.\d{3})*,\d{2})",
                // Patrón buscando solo después de "pagar"
                @"pagar\s+\$?(\d{1,3}(?:\.\d{3})*,\d{2})",
            };

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);
                if (match.Success)
                {
                    var valueStr = match.Groups[1].Value;
                    var normalizedValue = valueStr.Replace(".", "").Replace(",", ".");
                    
                    if (decimal.TryParse(normalizedValue, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var value))
                    {
                        _logger.LogInformation("Extracted AUTONOMOS total (VEP) using pattern: {Pattern}. Value: {Value}", pattern, value);
                        return await Task.FromResult(value);
                    }
                }
            }

            // Método de respaldo: buscar el último valor numérico grande antes del final
            // En el VEP, el importe total suele ser el último valor importante
            var valuePattern = @"\$?(\d{1,3}(?:\.\d{3})*,\d{2})";
            var allMatches = Regex.Matches(text, valuePattern);
            
            // Buscar entre los últimos 5 valores (el total suele estar cerca del final)
            if (allMatches.Count > 0)
            {
                // Revisar los últimos valores encontrados
                for (int i = allMatches.Count - 1; i >= Math.Max(0, allMatches.Count - 5); i--)
                {
                    var valueStr = allMatches[i].Groups[1].Value;
                    var normalizedValue = valueStr.Replace(".", "").Replace(",", ".");
                    
                    if (decimal.TryParse(normalizedValue, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out var value))
                    {
                        // Verificar que el valor sea significativo (mayor a 1000)
                        if (value > 1000)
                        {
                            _logger.LogInformation("Extracted AUTONOMOS total using backup method (last significant value). Value: {Value}", value);
                            return await Task.FromResult(value);
                        }
                    }
                }
            }

            _logger.LogWarning("Could not extract AUTONOMOS total from VEP PDF using any pattern");
            _logger.LogDebug("AUTONOMOS PDF Text: {Text}", text);
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting data from AUTONOMOS PDF: {FilePath}", filePath);
            return null;
        }
    }

    public async Task<MonthlyReportPdfDataDto> ExtractMonthlyReportPdfDataAsync(
        string? f931Path,
        string? spPath,
        string? soipaPath,
        string? uthgraPath,
        string? autonomosPath)
    {
        var result = new MonthlyReportPdfDataDto();

        if (!string.IsNullOrEmpty(f931Path))
            result.F931Total = await ExtractF931TotalAsync(f931Path);

        if (!string.IsNullOrEmpty(spPath))
            result.SPTotal = await ExtractSPTotalAsync(spPath);

        if (!string.IsNullOrEmpty(soipaPath))
            result.SOIPATotal = await ExtractSOIPATotalAsync(soipaPath);

        if (!string.IsNullOrEmpty(uthgraPath))
            result.UTHGRATotal = await ExtractUTHGRATotalAsync(uthgraPath);

        if (!string.IsNullOrEmpty(autonomosPath))
            result.AutonomosTotal = await ExtractAutonomosTotalAsync(autonomosPath);

        return result;
    }

    public async Task<string?> ExtractCuilFromPdfAsync(string filePath)
    {
        try
        {
            _logger.LogInformation("Extracting CUIL from PDF: {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("PDF file not found: {FilePath}", filePath);
                return null;
            }

            var text = await ExtractTextFromPdfAsync(filePath);
            if (string.IsNullOrEmpty(text))
            {
                _logger.LogWarning("No text extracted from PDF for CUIL extraction");
                return null;
            }

            // Common CUIL patterns in Argentina: XX-XXXXXXXX-X
            var cuilPatterns = new[]
            {
                // Standard format: 20-12345678-9 or 27-12345678-9
                @"\b(\d{2}-\d{8}-\d{1})\b",
                // Without dashes: 20123456789
                @"\b(\d{11})\b",
                // After labels like "CUIL:", "C.U.I.L.:", "CUIT:", etc.
                @"(?:CUIL|C\.U\.I\.L\.|CUIT|C\.U\.I\.T\.)[:\s]*(\d{2}[-\s]?\d{8}[-\s]?\d{1})",
                // In forms after "Nro:" or similar
                @"(?:Nro|N°|Número)[:\s]*(\d{2}[-\s]?\d{8}[-\s]?\d{1})"
            };

            foreach (var pattern in cuilPatterns)
            {
                var matches = Regex.Matches(text, pattern, RegexOptions.IgnoreCase);
                
                foreach (Match match in matches)
                {
                    var cuil = match.Groups[1].Value;
                    
                    // Normalize: remove spaces and ensure it has dashes
                    cuil = cuil.Replace(" ", "");
                    
                    // If it's 11 digits without dashes, add them
                    if (cuil.Length == 11 && !cuil.Contains("-"))
                    {
                        cuil = $"{cuil.Substring(0, 2)}-{cuil.Substring(2, 8)}-{cuil.Substring(10, 1)}";
                    }
                    
                    // Validate CUIL format: XX-XXXXXXXX-X
                    if (Regex.IsMatch(cuil, @"^\d{2}-\d{8}-\d{1}$"))
                    {
                        // Basic validation: CUIL should start with valid prefix (20-27, 30-34, 23, 24)
                        var prefix = cuil.Substring(0, 2);
                        var validPrefixes = new[] { "20", "23", "24", "27", "30", "31", "32", "33", "34" };
                        
                        if (validPrefixes.Contains(prefix))
                        {
                            _logger.LogInformation("Extracted CUIL from PDF: {Cuil} using pattern: {Pattern}", 
                                cuil, pattern);
                            return cuil;
                        }
                    }
                }
            }

            _logger.LogWarning("Could not extract valid CUIL from PDF: {FilePath}", Path.GetFileName(filePath));
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting CUIL from PDF: {FilePath}", filePath);
            return null;
        }
    }

    /// <summary>
    /// Extracts all text from a PDF file using multiple extraction strategies
    /// </summary>
    private async Task<string> ExtractTextFromPdfAsync(string filePath)
    {
        return await Task.Run(() =>
        {
            try
            {
                using var pdfReader = new PdfReader(filePath);
                using var pdfDocument = new PdfDocument(pdfReader);
                
                var totalPages = pdfDocument.GetNumberOfPages();
                _logger.LogDebug("PDF has {PageCount} pages. Starting text extraction.", totalPages);
                
                var text = new System.Text.StringBuilder();
                var extractedCharsCount = 0;
                
                for (int page = 1; page <= totalPages; page++)
                {
                    try
                    {
                        var pdfPage = pdfDocument.GetPage(page);
                        
                        // Try primary strategy: LocationTextExtractionStrategy (better for structured documents)
                        string pageText = string.Empty;
                        try
                        {
                            var locationStrategy = new LocationTextExtractionStrategy();
                            pageText = PdfTextExtractor.GetTextFromPage(pdfPage, locationStrategy);
                            
                            if (!string.IsNullOrWhiteSpace(pageText))
                            {
                                _logger.LogDebug("Page {Page}: Extracted {Chars} chars using LocationTextExtractionStrategy", 
                                    page, pageText.Length);
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "LocationTextExtractionStrategy failed on page {Page}, trying SimpleTextExtractionStrategy", page);
                        }
                        
                        // Fallback to SimpleTextExtractionStrategy if LocationTextExtractionStrategy didn't work
                        if (string.IsNullOrWhiteSpace(pageText))
                        {
                            try
                            {
                                var simpleStrategy = new SimpleTextExtractionStrategy();
                                pageText = PdfTextExtractor.GetTextFromPage(pdfPage, simpleStrategy);
                                
                                if (!string.IsNullOrWhiteSpace(pageText))
                                {
                                    _logger.LogDebug("Page {Page}: Extracted {Chars} chars using SimpleTextExtractionStrategy", 
                                        page, pageText.Length);
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "SimpleTextExtractionStrategy also failed on page {Page}", page);
                            }
                        }
                        
                        // Final attempt: try without any strategy (default extraction)
                        if (string.IsNullOrWhiteSpace(pageText))
                        {
                            try
                            {
                                pageText = PdfTextExtractor.GetTextFromPage(pdfPage);
                                
                                if (!string.IsNullOrWhiteSpace(pageText))
                                {
                                    _logger.LogDebug("Page {Page}: Extracted {Chars} chars using default extraction", 
                                        page, pageText.Length);
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Default extraction also failed on page {Page}", page);
                            }
                        }
                        
                        if (string.IsNullOrWhiteSpace(pageText))
                        {
                            _logger.LogWarning("Page {Page}: No text could be extracted. This might be a scanned image or encrypted PDF.", page);
                        }
                        else
                        {
                            text.AppendLine(pageText);
                            extractedCharsCount += pageText.Length;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error extracting text from page {Page} of PDF: {FilePath}", page, filePath);
                    }
                }
                
                var finalText = text.ToString();
                
                if (string.IsNullOrWhiteSpace(finalText))
                {
                    _logger.LogWarning(
                        "No text extracted from PDF: {FilePath}. This could mean: " +
                        "1) PDF is a scanned image (requires OCR), " +
                        "2) PDF is encrypted/protected, " +
                        "3) PDF uses non-standard encoding, " +
                        "4) PDF is corrupted.", 
                        filePath);
                }
                else
                {
                    _logger.LogInformation(
                        "Successfully extracted {CharCount} characters from {PageCount} pages of PDF: {FilePath}", 
                        extractedCharsCount, 
                        totalPages, 
                        Path.GetFileName(filePath));
                    
                    // Log first 500 characters for debugging
                    var preview = finalText.Length > 500 ? finalText.Substring(0, 500) + "..." : finalText;
                    _logger.LogDebug("Extracted text preview: {Preview}", preview);
                }
                
                return finalText;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Critical error opening or reading PDF: {FilePath}. The file might be corrupted or in an unsupported format.", filePath);
                return string.Empty;
            }
        });
    }

    /// <summary>
    /// Generic extraction for PDFs that don't have specific logic yet
    /// </summary>
    private async Task<decimal?> ExtractTotalFromGenericPdfAsync(string text, string docType)
    {
        _logger.LogWarning("Using generic extraction for {DocType} - implement specific logic", docType);
        
        // Look for common patterns like "Total:", "Total a pagar:", etc.
        var patterns = new[]
        {
            @"Total\s*a\s*pagar[:\s]+(\d{1,3}(?:\.\d{3})*,\d{2})",
            @"Total[:\s]+(\d{1,3}(?:\.\d{3})*,\d{2})",
            @"Importe\s*Total[:\s]+(\d{1,3}(?:\.\d{3})*,\d{2})"
        };

        foreach (var pattern in patterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                var valueStr = match.Groups[1].Value;
                var normalizedValue = valueStr.Replace(".", "").Replace(",", ".");
                
                if (decimal.TryParse(normalizedValue, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var value))
                {
                    _logger.LogInformation("Extracted total from {DocType} using pattern: {Value}", docType, value);
                    return await Task.FromResult(value);
                }
            }
        }

        _logger.LogWarning("Could not extract total from {DocType} PDF using generic patterns", docType);
        return null;
    }
}
