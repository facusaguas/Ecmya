using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.Extensions.Logging;
using OfficeOpenXml;
using System.Text.RegularExpressions;

namespace EMCYA.Application.Services;

/// <summary>
/// Service for processing Excel files and extracting monthly report data
/// </summary>
public class ExcelProcessingService : IExcelProcessingService
{
    private readonly ILogger<ExcelProcessingService> _logger;

    public ExcelProcessingService(ILogger<ExcelProcessingService> logger)
    {
        _logger = logger;
        // Set EPPlus license context (required for EPPlus 5.0+)
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

    /// <summary>
    /// Extracts monthly report data from "Proyeccion" Excel file
    /// Expected structure:
    /// - Sheet name: "Informe"
    /// - Columns: Hoja | Periodo | F931 | SP | SOIPA | UTHGRA | Autonomos (carga manual)
    /// - Finds the row that matches the report month/year
    /// </summary>
    public async Task<MonthlyReportExcelDataDto?> ExtractMonthlyReportDataAsync(string filePath, int month, int year)
    {
        try
        {
            _logger.LogInformation("Starting Excel extraction from {FilePath} for {Month}/{Year}", filePath, month, year);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("Excel file not found: {FilePath}", filePath);
                return null;
            }

            var fileInfo = new FileInfo(filePath);
            
            using var package = new ExcelPackage(fileInfo);
            
            // Find the "Informe" sheet
            var worksheet = package.Workbook.Worksheets.FirstOrDefault(ws => 
                ws.Name.Equals("RESUMEN", StringComparison.OrdinalIgnoreCase));

            if (worksheet == null)
            {
                _logger.LogWarning("Sheet 'Informe' not found in Excel file: {FilePath}", filePath);
                return null;
            }

            _logger.LogInformation("Found 'Informe' sheet with {Rows} rows and {Cols} columns", 
                worksheet.Dimension?.Rows ?? 0, worksheet.Dimension?.Columns ?? 0);

            // Find the header row and column indices
            var headerRowIndex = FindHeaderRow(worksheet);
            if (headerRowIndex == -1)
            {
                _logger.LogWarning("Could not find header row in Excel file");
                return null;
            }

            var columnIndices = GetColumnIndices(worksheet, headerRowIndex);
            if (columnIndices == null)
            {
                _logger.LogWarning("Could not find required columns in Excel file");
                return null;
            }

            // Format the target period string (e.g., "012026" for January 2026)
            var targetPeriod = $"{month:D2}{year}";
            _logger.LogInformation("Looking for period: {Period}", targetPeriod);

            // Search for the row that matches the period
            var dataRow = FindDataRow(worksheet, headerRowIndex, columnIndices.PeriodoCol, targetPeriod);
            if (dataRow == -1)
            {
                _logger.LogWarning("Could not find data row for period {Period}", targetPeriod);
                return null;
            }

            // Extract the values
            var result = new MonthlyReportExcelDataDto
            {
                F931Value = GetDecimalValue(worksheet, dataRow, columnIndices.F931Col),
                SPValue = GetDecimalValue(worksheet, dataRow, columnIndices.SPCol),
                SOIPAValue = GetDecimalValue(worksheet, dataRow, columnIndices.SOIPACol),
                UTHGRAValue = GetDecimalValue(worksheet, dataRow, columnIndices.UTHGRACol),
                AutonomosValue = GetDecimalValue(worksheet, dataRow, columnIndices.AutonomosCol)
            };

            _logger.LogInformation(
                "Successfully extracted data - F931: {F931}, SP: {SP}, SOIPA: {SOIPA}, UTHGRA: {UTHGRA}, Autonomos: {Autonomos}",
                result.F931Value, result.SPValue, result.SOIPAValue, result.UTHGRAValue, result.AutonomosValue);

            return await Task.FromResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting data from Excel file: {FilePath}", filePath);
            return null;
        }
    }

    /// <summary>
    /// Finds the header row by looking for "Periodo" column
    /// </summary>
    private int FindHeaderRow(ExcelWorksheet worksheet)
    {
        if (worksheet.Dimension == null) return -1;

        for (int row = 1; row <= Math.Min(10, worksheet.Dimension.Rows); row++)
        {
            for (int col = 1; col <= worksheet.Dimension.Columns; col++)
            {
                var cellValue = worksheet.Cells[row, col].Text?.Trim();
                if (cellValue != null && (cellValue.Equals("Periodo", StringComparison.OrdinalIgnoreCase)|| cellValue.Equals("Período", StringComparison.OrdinalIgnoreCase)))
                {
                    _logger.LogInformation("Found header row at row {Row}", row);
                    return row;
                }
            }
        }

        return -1;
    }

    /// <summary>
    /// Gets the column indices for required columns
    /// </summary>
    private ColumnIndices? GetColumnIndices(ExcelWorksheet worksheet, int headerRow)
    {
        var indices = new ColumnIndices();

        for (int col = 1; col <= worksheet.Dimension.Columns; col++)
        {
            var headerValue = worksheet.Cells[headerRow, col].Text?.Trim();
            if (string.IsNullOrEmpty(headerValue)) continue;

            if (headerValue.Equals("Periodo", StringComparison.OrdinalIgnoreCase) || 
                headerValue.Equals("Período", StringComparison.OrdinalIgnoreCase))
                indices.PeriodoCol = col;
            else if (headerValue.Equals("F931", StringComparison.OrdinalIgnoreCase))
                indices.F931Col = col;
            else if (headerValue.Equals("SP", StringComparison.OrdinalIgnoreCase))
                indices.SPCol = col;
            else if (headerValue.Equals("SOIPA", StringComparison.OrdinalIgnoreCase))
                indices.SOIPACol = col;
            else if (headerValue.Equals("UTHGRA", StringComparison.OrdinalIgnoreCase))
                indices.UTHGRACol = col;
            else if (headerValue.Contains("Autonomos", StringComparison.OrdinalIgnoreCase) || 
                     headerValue.Contains("Autónomos", StringComparison.OrdinalIgnoreCase))
                indices.AutonomosCol = col;
        }

        // Validate that we found all required columns
        if (indices.PeriodoCol > 0 && indices.F931Col > 0 && indices.SPCol > 0 && 
            indices.SOIPACol > 0 && indices.UTHGRACol > 0 && indices.AutonomosCol > 0)
        {
            _logger.LogInformation(
                "Found all columns - Periodo: {P}, F931: {F}, SP: {S}, SOIPA: {SO}, UTHGRA: {U}, Autonomos: {A}",
                indices.PeriodoCol, indices.F931Col, indices.SPCol, indices.SOIPACol, 
                indices.UTHGRACol, indices.AutonomosCol);
            return indices;
        }

        _logger.LogWarning(
            "Missing columns - Periodo: {P}, F931: {F}, SP: {S}, SOIPA: {SO}, UTHGRA: {U}, Autonomos: {A}",
            indices.PeriodoCol, indices.F931Col, indices.SPCol, indices.SOIPACol, 
            indices.UTHGRACol, indices.AutonomosCol);

        return null;
    }

    /// <summary>
    /// Finds the data row that matches the target period
    /// </summary>
    private int FindDataRow(ExcelWorksheet worksheet, int headerRow, int periodoCol, string targetPeriod)
    {
        for (int row = headerRow + 1; row <= worksheet.Dimension.Rows; row++)
        {
            var cellValue = worksheet.Cells[row, periodoCol].Text?.Trim();
            
            // Try exact match first
            if (cellValue == targetPeriod)
            {
                _logger.LogInformation("Found exact match for period {Period} at row {Row}", targetPeriod, row);
                return row;
            }

            // Also try matching without leading zeros (e.g., "12026" vs "012026")
            if (!string.IsNullOrEmpty(cellValue) && cellValue.TrimStart('0') == targetPeriod.TrimStart('0'))
            {
                _logger.LogInformation("Found period match (ignoring leading zeros) at row {Row}: {Value}", row, cellValue);
                return row;
            }
        }

        return -1;
    }

    /// <summary>
    /// Gets a decimal value from a cell, handling various formats
    /// </summary>
    private decimal? GetDecimalValue(ExcelWorksheet worksheet, int row, int col)
    {
        try
        {
            var cell = worksheet.Cells[row, col];
            
            // Try to get as double first (most common for Excel numbers)
            if (cell.Value is double doubleValue)
            {
                return (decimal)doubleValue;
            }
            
            // Try direct decimal
            if (cell.Value is decimal decimalValue)
            {
                return decimalValue;
            }
            
            // Try integer
            if (cell.Value is int intValue)
            {
                return intValue;
            }
            
            // Try parsing as string
            var text = cell.Text?.Trim();
            if (!string.IsNullOrEmpty(text))
            {
                // Remove currency symbols and thousands separators
                text = text.Replace("$", "").Replace(",", "").Replace(".", ",");
                
                if (decimal.TryParse(text, out var parsedValue))
                {
                    return parsedValue;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error extracting decimal value from cell [{Row}, {Col}]", row, col);
            return null;
        }
    }

    private class ColumnIndices
    {
        public int PeriodoCol { get; set; }
        public int F931Col { get; set; }
        public int SPCol { get; set; }
        public int SOIPACol { get; set; }
        public int UTHGRACol { get; set; }
        public int AutonomosCol { get; set; }
    }

    /// <summary>
    /// Extracts TOTAL value from SOIPA Excel file
    /// The SOIPA file contains "TOTAL" labels with the value in an adjacent cell
    /// Example structure:
    /// TOTAL    899,958.68
    /// </summary>
    public async Task<decimal?> ExtractSOIPATotalAsync(string filePath)
    {
        try
        {
            _logger.LogInformation("Starting SOIPA extraction from {FilePath}", filePath);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("SOIPA Excel file not found: {FilePath}", filePath);
                return null;
            }

            var fileInfo = new FileInfo(filePath);
            
            using var package = new ExcelPackage(fileInfo);
            
            // SOIPA typically has only one sheet, take the first one
            var worksheet = package.Workbook.Worksheets.FirstOrDefault();

            if (worksheet == null)
            {
                _logger.LogWarning("No worksheets found in SOIPA Excel file: {FilePath}", filePath);
                return null;
            }

            _logger.LogInformation("Processing SOIPA sheet '{SheetName}' with {Rows} rows and {Cols} columns", 
                worksheet.Name, worksheet.Dimension?.Rows ?? 0, worksheet.Dimension?.Columns ?? 0);

            if (worksheet.Dimension == null)
            {
                _logger.LogWarning("SOIPA worksheet has no content");
                return null;
            }

            // Search for cells containing "TOTAL"
            // The value should be in the same row, adjacent column (to the right or nearby)
            for (int row = 1; row <= worksheet.Dimension.Rows; row++)
            {
                for (int col = 1; col <= worksheet.Dimension.Columns; col++)
                {
                    var cellValue = worksheet.Cells[row, col].Text?.Trim();
                    
                    if (string.IsNullOrEmpty(cellValue)) continue;
                    
                    // Check if this cell contains "TOTAL" (case-insensitive, exact match)
                    if (cellValue.Equals("TOTAL", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogDebug("Found 'TOTAL' label at cell [{Row}, {Col}]", row, col);
                        
                        // Try to find the value in adjacent cells (same row, next columns)
                        for (int offset = 1; offset <= 5; offset++)
                        {
                            int valueCol = col + offset;
                            if (valueCol > worksheet.Dimension.Columns) break;
                            
                            var value = ExtractSOIPADecimalValue(worksheet, row, valueCol);
                            if (value.HasValue && value.Value > 1000) // Ensure it's a significant value
                            {
                                _logger.LogInformation(
                                    "Successfully extracted SOIPA TOTAL from cell [{Row}, {Col}]: {Value}", 
                                    row, valueCol, value.Value);
                                return await Task.FromResult(value);
                            }
                        }
                        
                        // Also try the same column, next rows
                        for (int offset = 1; offset <= 3; offset++)
                        {
                            int valueRow = row + offset;
                            if (valueRow > worksheet.Dimension.Rows) break;
                            
                            var value = ExtractSOIPADecimalValue(worksheet, valueRow, col);
                            if (value.HasValue && value.Value > 1000)
                            {
                                _logger.LogInformation(
                                    "Successfully extracted SOIPA TOTAL from cell [{Row}, {Col}]: {Value}", 
                                    valueRow, col, value.Value);
                                return await Task.FromResult(value);
                            }
                        }
                    }
                }
            }

            _logger.LogWarning("Could not find TOTAL value in SOIPA Excel file");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting SOIPA data from Excel file: {FilePath}", filePath);
            return null;
        }
    }

    /// <summary>
    /// Extracts a decimal value from a SOIPA Excel cell, handling various formats
    /// SOIPA uses Argentine number format: 899.958,68 (thousands with dots, decimals with comma)
    /// </summary>
    private decimal? ExtractSOIPADecimalValue(ExcelWorksheet worksheet, int row, int col)
    {
        try
        {
            var cell = worksheet.Cells[row, col];
            
            // Try to get as double first
            if (cell.Value is double doubleValue)
            {
                return (decimal)doubleValue;
            }
            
            // Try direct decimal
            if (cell.Value is decimal decimalValue)
            {
                return decimalValue;
            }
            
            // Try integer
            if (cell.Value is int intValue)
            {
                return intValue;
            }
            
            // Try parsing as string (Argentine format: 899.958,68)
            var text = cell.Text?.Trim();
            if (!string.IsNullOrEmpty(text))
            {
                // Remove currency symbols and whitespace
                text = text.Replace("$", "").Replace(" ", "").Replace("\t", "");
                
                // Handle Argentine format: change . to nothing, , to .
                // 899.958,68 -> 899958.68
                var normalizedText = text.Replace(".", "").Replace(",", ".");
                
                if (decimal.TryParse(normalizedText, 
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, 
                    out var parsedValue))
                {
                    return parsedValue;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Could not extract decimal from SOIPA cell [{Row}, {Col}]", row, col);
            return null;
        }
    }

    public async Task<string?> ExtractCuilFromExcelAsync(string filePath)
    {
        return await Task.Run(() =>
        {
            try
            {
                _logger.LogInformation("Extracting CUIL from Excel file: {FilePath}", filePath);

                if (!File.Exists(filePath))
                {
                    _logger.LogWarning("Excel file not found: {FilePath}", filePath);
                    return null;
                }

                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using var package = new ExcelPackage(new FileInfo(filePath));

                // Try to find CUIL in all worksheets
                foreach (var worksheet in package.Workbook.Worksheets)
                {
                    _logger.LogDebug("Searching for CUIL in worksheet: {WorksheetName}", worksheet.Name);

                    // Search in all cells for CUIL patterns
                    var maxRow = Math.Min(worksheet.Dimension?.End.Row ?? 100, 100); // Check first 100 rows
                    var maxCol = Math.Min(worksheet.Dimension?.End.Column ?? 20, 20); // Check first 20 columns

                    for (int row = 1; row <= maxRow; row++)
                    {
                        for (int col = 1; col <= maxCol; col++)
                        {
                            var cell = worksheet.Cells[row, col];
                            var cellValue = cell.Text?.Trim();

                            if (string.IsNullOrEmpty(cellValue))
                                continue;

                            // Look for CUIL label
                            if (Regex.IsMatch(cellValue, @"CUIL|C\.U\.I\.L\.|CUIT|C\.U\.I\.T\.", RegexOptions.IgnoreCase))
                            {
                                // Check adjacent cells (right, below)
                                var adjacentCells = new[]
                                {
                                    worksheet.Cells[row, col + 1].Text?.Trim(), // Right
                                    worksheet.Cells[row + 1, col].Text?.Trim(), // Below
                                    worksheet.Cells[row, col + 2].Text?.Trim()  // Two cells right
                                };

                                foreach (var adjacentValue in adjacentCells)
                                {
                                    if (string.IsNullOrEmpty(adjacentValue))
                                        continue;

                                    var cuil = ExtractAndValidateCuil(adjacentValue);
                                    if (cuil != null)
                                    {
                                        _logger.LogInformation("Found CUIL in Excel: {Cuil} at row {Row}, col {Col}", 
                                            cuil, row, col);
                                        return cuil;
                                    }
                                }
                            }

                            // Check if the cell itself contains a CUIL
                            var cuilInCell = ExtractAndValidateCuil(cellValue);
                            if (cuilInCell != null)
                            {
                                _logger.LogInformation("Found CUIL in Excel: {Cuil} at row {Row}, col {Col}", 
                                    cuilInCell, row, col);
                                return cuilInCell;
                            }
                        }
                    }
                }

                _logger.LogWarning("Could not extract CUIL from Excel file: {FilePath}", Path.GetFileName(filePath));
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting CUIL from Excel file: {FilePath}", filePath);
                return null;
            }
        });
    }

    /// <summary>
    /// Extracts and validates a CUIL from a string
    /// </summary>
    private string? ExtractAndValidateCuil(string text)
    {
        if (string.IsNullOrEmpty(text))
            return null;

        // CUIL patterns
        var cuilPatterns = new[]
        {
            // Standard format: 20-12345678-9
            @"(\d{2}-\d{8}-\d{1})",
            // Without dashes: 20123456789
            @"(\d{11})",
            // With spaces: 20 12345678 9
            @"(\d{2}\s+\d{8}\s+\d{1})"
        };

        foreach (var pattern in cuilPatterns)
        {
            var match = Regex.Match(text, pattern);
            if (match.Success)
            {
                var cuil = match.Groups[1].Value;

                // Normalize: remove spaces
                cuil = cuil.Replace(" ", "");

                // If it's 11 digits without dashes, add them
                if (cuil.Length == 11 && !cuil.Contains("-"))
                {
                    cuil = $"{cuil.Substring(0, 2)}-{cuil.Substring(2, 8)}-{cuil.Substring(10, 1)}";
                }

                // Validate CUIL format: XX-XXXXXXXX-X
                if (Regex.IsMatch(cuil, @"^\d{2}-\d{8}-\d{1}$"))
                {
                    // Basic validation: CUIL should start with valid prefix
                    var prefix = cuil.Substring(0, 2);
                    var validPrefixes = new[] { "20", "23", "24", "27", "30", "31", "32", "33", "34" };

                    if (validPrefixes.Contains(prefix))
                    {
                        return cuil;
                    }
                }
            }
        }

        return null;
    }
}
