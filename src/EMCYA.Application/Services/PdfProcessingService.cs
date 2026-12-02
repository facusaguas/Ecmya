using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using Microsoft.Extensions.Logging;
using System.Globalization;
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

            // Extract "Total Aportes y Retenciones" from SOIPA PDF
            // Looking for pattern: "Total Aportes y Retenciones" followed by the amount
            var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                
                // Look for the line containing "Total Aportes y Retenciones"
                if (line.Contains("Total Aportes y Retenciones", StringComparison.OrdinalIgnoreCase) ||
                    line.Contains("Total Aportes", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogInformation("Found 'Total Aportes y Retenciones' line: {Line}", line);
                    
                    // Try to extract value from the same line first
                    var match = Regex.Match(line, @"[\d\.,]+\,\d{2}$");
                    if (match.Success)
                    {
                        var valueStr = match.Value.Replace(".", "").Replace(",", ".");
                        if (decimal.TryParse(valueStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var total))
                        {
                            _logger.LogInformation("Successfully extracted SOIPA total from same line: {Total}", total);
                            return total;
                        }
                    }
                    
                    // If not in same line, check next line
                    if (i + 1 < lines.Length)
                    {
                        var nextLine = lines[i + 1].Trim();
                        match = Regex.Match(nextLine, @"[\d\.,]+\,\d{2}");
                        if (match.Success)
                        {
                            var valueStr = match.Value.Replace(".", "").Replace(",", ".");
                            if (decimal.TryParse(valueStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var total))
                            {
                                _logger.LogInformation("Successfully extracted SOIPA total from next line: {Total}", total);
                                return total;
                            }
                        }
                    }
                    
                    // Try extracting any number from the same line (last number)
                    var numbers = Regex.Matches(line, @"[\d\.,]+\,\d{2}");
                    if (numbers.Count > 0)
                    {
                        var lastNumber = numbers[numbers.Count - 1].Value;
                        var valueStr = lastNumber.Replace(".", "").Replace(",", ".");
                        if (decimal.TryParse(valueStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var total))
                        {
                            _logger.LogInformation("Successfully extracted SOIPA total (last number in line): {Total}", total);
                            return total;
                        }
                    }
                }
            }
            
            _logger.LogWarning("Could not find 'Total Aportes y Retenciones' in SOIPA PDF text");
            
            // Fallback to generic extraction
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

    public async Task<(int? month, int? year)?> ExtractPeriodFromPdfAsync(string filePath)
    {
        try
        {
            _logger.LogInformation("Extracting period from PDF: {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("PDF file not found: {FilePath}", filePath);
                return null;
            }

            var text = await ExtractTextFromPdfAsync(filePath);
            if (string.IsNullOrEmpty(text))
            {
                _logger.LogWarning("No text extracted from PDF for period extraction");
                return null;
            }

            // PRIORITY 1: Check for F621 format FIRST
            // Strategy: In F621 PDFs, the correct period appears in the first 500 characters (header section)
            // Look for pattern: standalone "M YYYY" or "MM YYYY" (e.g., "7 2026" or "07 2026")
            // This appears BEFORE the body sections that contain "6 2026" from previous period references
            
            // Extract first 500 chars to focus on header section only
            var headerText = text.Length > 500 ? text.Substring(0, 500) : text;
            
            // Pattern: Single or double digit month followed by 4-digit year (standalone, not part of longer number)
            // Must be separated by spaces/newlines to avoid matching dates like "07/08/2026"
            var f621Pattern = @"(?:^|\s)(\d{1,2})[\s\r\n]+(\d{4})(?:\s|$)";
            var f621Matches = Regex.Matches(headerText, f621Pattern, RegexOptions.Multiline);
            
            foreach (Match f621Match in f621Matches)
            {
                if (int.TryParse(f621Match.Groups[1].Value, out var f621Month) && 
                    int.TryParse(f621Match.Groups[2].Value, out var f621Year) &&
                    f621Month >= 1 && f621Month <= 12 && 
                    f621Year >= 2000 && f621Year <= 2100)
                {
                    var matchedText = f621Match.Value.Trim().Replace("\r", "\\r").Replace("\n", "\\n");
                    _logger.LogInformation(
                        "✓ Extracted period from PDF using F621 header pattern: {Month}/{Year}. Matched text: '{MatchedText}' (in first 500 chars)", 
                        f621Month, f621Year, matchedText);
                    return (f621Month, f621Year);
                }
            }

            // PRIORITY 2: SOIPA specific format - Table structure with headers and values in cells below
            // Structure: Table with headers "Mes Liquidado" | "Año" | other columns
            //            and values in next row/line: "JULIO" | "2026" | other values
            
            // Try pattern 1: Headers and values with flexible spacing/separators
            var soipaPattern1 = @"Mes\s+Liquidado[\s\|\r\n]+(?:[^\r\n]*?)[\s\|\r\n]*A[ñn]o[\s\|\r\n]+([A-Za-zÁÉÍÓÚáéíóú]+)[\s\|\r\n\|]+(?:[^\r\n]*?)[\s\|\r\n]*(\d{4})";
            var soipaMatch1 = Regex.Match(text, soipaPattern1, RegexOptions.IgnoreCase);
            
            if (soipaMatch1.Success)
            {
                var monthName = soipaMatch1.Groups[1].Value;
                var soipaMonth = ConvertMonthNameToNumber(monthName);
                
                if (soipaMonth.HasValue && int.TryParse(soipaMatch1.Groups[2].Value, out var soipaYear) &&
                    soipaYear >= 2000 && soipaYear <= 2100)
                {
                    var matchedText = soipaMatch1.Value.Replace("\r", "\\r").Replace("\n", "\\n");
                    _logger.LogInformation(
                        "✓ Extracted period from PDF using SOIPA table pattern (flexible): {Month}/{Year}. Month name: '{MonthName}'. Matched text: '{MatchedText}'", 
                        soipaMonth.Value, soipaYear, monthName, matchedText);
                    return (soipaMonth.Value, soipaYear);
                }
            }
            
            // Try pattern 2: Positional search - look for month name near "Mes Liquidado" and year near "Año"
            var mesLiquidadoIndex = text.IndexOf("Mes Liquidado", StringComparison.OrdinalIgnoreCase);
            var anioIndex = text.IndexOf("Año", StringComparison.OrdinalIgnoreCase);
            
            if (mesLiquidadoIndex >= 0 && anioIndex >= 0)
            {
                // Extract text after "Mes Liquidado" (next 100 chars)
                var textAfterMes = text.Substring(mesLiquidadoIndex + 13, Math.Min(100, text.Length - mesLiquidadoIndex - 13));
                var monthPattern = @"\b(Enero|Febrero|Marzo|Abril|Mayo|Junio|Julio|Agosto|Septiembre|Octubre|Noviembre|Diciembre|ENERO|FEBRERO|MARZO|ABRIL|MAYO|JUNIO|JULIO|AGOSTO|SEPTIEMBRE|OCTUBRE|NOVIEMBRE|DICIEMBRE)\b";
                var monthMatch = Regex.Match(textAfterMes, monthPattern);
                
                // Extract text after "Año" (next 50 chars)
                var textAfterAnio = text.Substring(anioIndex + 3, Math.Min(50, text.Length - anioIndex - 3));
                var yearPattern = @"\b(\d{4})\b";
                var yearMatch = Regex.Match(textAfterAnio, yearPattern);
                
                if (monthMatch.Success && yearMatch.Success)
                {
                    var monthName = monthMatch.Groups[1].Value;
                    var soipaMonth = ConvertMonthNameToNumber(monthName);
                    
                    if (soipaMonth.HasValue && int.TryParse(yearMatch.Groups[1].Value, out var soipaYear) &&
                        soipaYear >= 2000 && soipaYear <= 2100)
                    {
                        _logger.LogInformation(
                            "✓ Extracted period from PDF using SOIPA positional search: {Month}/{Year}. Month name: '{MonthName}'", 
                            soipaMonth.Value, soipaYear, monthName);
                        return (soipaMonth.Value, soipaYear);
                    }
                }
            }

            // PRIORITY 3: Other format-specific patterns
            var periodPatterns = new[]
            {
                // F621-ACUSE specific format: "Período 202607" (YYYYMM compact with label)
                @"Per[ií]odo[\s:]+(\d{4})(\d{2})",
                // UTHGRA specific format: "Mes: Julio / Año: 2026" or "Mes: July / Año: 2026"
                @"Mes:\s*(Enero|Febrero|Marzo|Abril|Mayo|Junio|Julio|Agosto|Septiembre|Octubre|Noviembre|Diciembre|January|February|March|April|May|June|July|August|September|October|November|December)\s*/\s*A[ñn]o:\s*(\d{4})",
                // Format: MM/YYYY or MM-YYYY with label
                @"(?:Período|Periodo|Period|Fecha|Date)[:\s]*(\d{2})[-/](\d{4})",
                // Format: YYYY/MM or YYYY-MM with label
                @"(?:Período|Periodo|Period|Fecha|Date)[:\s]*(\d{4})[-/](\d{2})",
                // Format: Mes Año (e.g., "Enero 2024", "January 2024")
                @"(?:Período|Periodo|Period)[:\s]*(Enero|Febrero|Marzo|Abril|Mayo|Junio|Julio|Agosto|Septiembre|Octubre|Noviembre|Diciembre|January|February|March|April|May|June|July|August|September|October|November|December)\s+(\d{4})",
                // Standalone date patterns MM/YYYY (lower priority)
                @"\b(\d{2})[/-](\d{4})\b",
                // Standalone date patterns YYYY/MM (lower priority)
                @"\b(\d{4})[/-](\d{2})\b",
                // Format in filename if present in document: YYYYMM (standalone, no label) - LOWEST PRIORITY
                @"\b(20\d{2})(0[1-9]|1[0-2])\b"
            };

            foreach (var pattern in periodPatterns)
            {
                var matches = Regex.Matches(text, pattern, RegexOptions.IgnoreCase);
                
                foreach (Match match in matches)
                {
                    int? month = null;
                    int? year = null;

                    // Log pattern being tested for debugging - SHOW MATCHED TEXT
                    var matchedText = match.Value.Replace("\r", "\\r").Replace("\n", "\\n");
                    _logger.LogDebug("Testing pattern: {Pattern} - Found {Count} matches. Current match text: '{MatchedText}'", 
                        pattern, matches.Count, matchedText);

                    // Handle month name patterns (includes UTHGRA format: "Mes: Julio / Año: 2026")
                    if (match.Groups.Count > 2 && !int.TryParse(match.Groups[1].Value, out _))
                    {
                        var monthName = match.Groups[1].Value;
                        month = ConvertMonthNameToNumber(monthName);
                        if (int.TryParse(match.Groups[2].Value, out var y))
                        {
                            year = y;
                        }
                        
                        _logger.LogDebug("Month name pattern matched: {MonthName} -> Month: {Month}, Year: {Year}", 
                            monthName, month, year);
                    }
                    // Handle numeric patterns (includes F621-DJ format: Anticipo 7 / Año 2026)
                    else if (match.Groups.Count > 2)
                    {
                        var group1 = match.Groups[1].Value;
                        var group2 = match.Groups[2].Value;

                        // F621-ACUSE format: "Período 202607" - Year and Month captured separately
                        if (group1.Length == 4 && group2.Length == 2 && 
                            int.TryParse(group1, out var year1) && int.TryParse(group2, out var month1) &&
                            year1 >= 2000 && year1 <= 2100 && month1 >= 1 && month1 <= 12)
                        {
                            year = year1;
                            month = month1;
                            _logger.LogDebug("YYYYMM compact pattern (F621-ACUSE): Year: {Year}, Month: {Month}", year, month);
                        }
                        // Determine if it's YYYY/MM or MM/YYYY
                        else if (group1.Length == 4) // YYYY/MM
                        {
                            if (int.TryParse(group1, out var y) && int.TryParse(group2, out var m))
                            {
                                year = y;
                                month = m;
                                _logger.LogDebug("YYYY/MM pattern: Year: {Year}, Month: {Month}", year, month);
                            }
                        }
                        else if (group1.Length <= 2 && group2.Length == 4) // MM/YYYY (includes F621-DJ: 7 / 2026)
                        {
                            if (int.TryParse(group1, out var m) && int.TryParse(group2, out var y))
                            {
                                month = m;
                                year = y;
                                _logger.LogDebug("MM/YYYY pattern (F621-DJ/Boleta format): Month: {Month}, Year: {Year}", month, year);
                            }
                        }
                        else if (group1.Length == 2 && group2.Length == 2) // Might be YYYYMM compact split or MM/YY
                        {
                            // This is an edge case, try to parse as MM/YY and expand year
                            if (int.TryParse(group1, out var m) && int.TryParse(group2, out var yy))
                            {
                                month = m;
                                year = 2000 + yy; // Assume 20xx
                                _logger.LogDebug("MM/YY pattern expanded: Month: {Month}, Year: {Year}", month, year);
                            }
                        }
                    }
                    // Handle YYYYMM compact format
                    else if (match.Groups.Count == 3)
                    {
                        if (int.TryParse(match.Groups[1].Value, out var y) && 
                            int.TryParse(match.Groups[2].Value, out var m))
                        {
                            year = y;
                            month = m;
                        }
                    }

                    // Validate month and year
                    if (month.HasValue && year.HasValue && 
                        month.Value >= 1 && month.Value <= 12 && 
                        year.Value >= 2000 && year.Value <= 2100)
                    {
                        _logger.LogInformation(
                            "✓ Extracted period from PDF: {Month}/{Year} using pattern: {Pattern}. Matched text: '{MatchedText}'", 
                            month.Value, year.Value, pattern, matchedText);
                        return (month.Value, year.Value);
                    }
                    else
                    {
                        _logger.LogDebug("Pattern matched but validation failed - Month: {Month}, Year: {Year}", month, year);
                    }
                }
            }

            _logger.LogWarning("Could not extract valid period from PDF: {FilePath}", Path.GetFileName(filePath));
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting period from PDF: {FilePath}", filePath);
            return null;
        }
    }

    /// <summary>
    /// Converts month name (Spanish or English) to month number
    /// </summary>
    private int? ConvertMonthNameToNumber(string monthName)
    {
        var monthMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "Enero", 1 }, { "January", 1 },
            { "Febrero", 2 }, { "February", 2 },
            { "Marzo", 3 }, { "March", 3 },
            { "Abril", 4 }, { "April", 4 },
            { "Mayo", 5 }, { "May", 5 },
            { "Junio", 6 }, { "June", 6 },
            { "Julio", 7 }, { "July", 7 },
            { "Agosto", 8 }, { "August", 8 },
            { "Septiembre", 9 }, { "September", 9 }, { "Setiembre", 9 },
            { "Octubre", 10 }, { "October", 10 },
            { "Noviembre", 11 }, { "November", 11 },
            { "Diciembre", 12 }, { "December", 12 }
        };

        return monthMap.TryGetValue(monthName, out var month) ? month : null;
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
