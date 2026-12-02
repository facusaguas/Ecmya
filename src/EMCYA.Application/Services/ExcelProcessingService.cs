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
        if (indices.PeriodoCol > 0 || indices.F931Col > 0 || indices.SPCol > 0 || 
            indices.SOIPACol > 0 || indices.UTHGRACol > 0 || indices.AutonomosCol > 0)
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
    /// Extracts tax report data from "Proyeccion" Excel file
    /// Expected structure:
    /// - Sheet name: "Resumen"
    /// - Columns: Periodo | IVA | Ingresos Brutos | TEM
    /// - Finds the row that matches the report month/year
    /// </summary>
    public async Task<TaxReportExcelDataDto?> ExtractTaxReportDataAsync(string filePath, int month, int year)
    {
        try
        {
            _logger.LogInformation("Starting Tax Excel extraction from {FilePath} for {Month}/{Year}", filePath, month, year);

            if (!File.Exists(filePath))
            {
                _logger.LogWarning("Excel file not found: {FilePath}", filePath);
                return null;
            }

            var fileInfo = new FileInfo(filePath);
            
            using var package = new ExcelPackage(fileInfo);
            
            // Find the "Resumen" sheet
            var worksheet = package.Workbook.Worksheets.FirstOrDefault(ws => 
                ws.Name.Equals("RESUMEN", StringComparison.OrdinalIgnoreCase));

            if (worksheet == null)
            {
                _logger.LogWarning("Sheet 'RESUMEN' not found in Excel file: {FilePath}", filePath);
                return null;
            }

            _logger.LogInformation("Found 'RESUMEN' sheet with {Rows} rows and {Cols} columns", 
                worksheet.Dimension?.Rows ?? 0, worksheet.Dimension?.Columns ?? 0);

            // Find the header row and column indices
            var headerRowIndex = FindHeaderRow(worksheet);
            if (headerRowIndex == -1)
            {
                _logger.LogWarning("Could not find header row in Excel file");
                return null;
            }

            var columnIndices = GetTaxColumnIndices(worksheet, headerRowIndex);
            if (columnIndices == null)
            {
                _logger.LogWarning("Could not find required tax columns in Excel file");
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
            var result = new TaxReportExcelDataDto
            {
                IvaValue = GetDecimalValue(worksheet, dataRow, columnIndices.IvaCol),
                IibbValue = GetDecimalValue(worksheet, dataRow, columnIndices.IibbCol),
                TemValue = GetDecimalValue(worksheet, dataRow, columnIndices.TemCol)
            };

            _logger.LogInformation(
                "Successfully extracted tax data - IVA: {Iva}, IIBB: {Iibb}, TEM: {Tem}",
                result.IvaValue, result.IibbValue, result.TemValue);

            return await Task.FromResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error extracting tax data from Excel file: {FilePath}", filePath);
            return null;
        }
    }

    /// <summary>
    /// Gets the column indices for required tax columns
    /// </summary>
    private TaxColumnIndices? GetTaxColumnIndices(ExcelWorksheet worksheet, int headerRow)
    {
        var indices = new TaxColumnIndices();

        for (int col = 1; col <= worksheet.Dimension.Columns; col++)
        {
            var headerValue = worksheet.Cells[headerRow, col].Text?.Trim();
            if (string.IsNullOrEmpty(headerValue)) continue;

            if (headerValue.Equals("Periodo", StringComparison.OrdinalIgnoreCase) || 
                headerValue.Equals("Período", StringComparison.OrdinalIgnoreCase))
                indices.PeriodoCol = col;
            else if (headerValue.Equals("IVA", StringComparison.OrdinalIgnoreCase))
                indices.IvaCol = col;
            else if (headerValue.Contains("Ingresos Brutos", StringComparison.OrdinalIgnoreCase) ||
                     headerValue.Equals("IIBB", StringComparison.OrdinalIgnoreCase))
                indices.IibbCol = col;
            else if (headerValue.Equals("TEM", StringComparison.OrdinalIgnoreCase))
                indices.TemCol = col;
        }

        // Validate that we found all required columns
        if (indices.PeriodoCol > 0 && indices.IvaCol > 0 && 
            indices.IibbCol > 0 && indices.TemCol > 0)
        {
            _logger.LogInformation(
                "Found all tax columns - Periodo: {P}, IVA: {I}, IIBB: {II}, TEM: {T}",
                indices.PeriodoCol, indices.IvaCol, indices.IibbCol, indices.TemCol);
            return indices;
        }

        _logger.LogWarning(
            "Missing tax columns - Periodo: {P}, IVA: {I}, IIBB: {II}, TEM: {T}",
            indices.PeriodoCol, indices.IvaCol, indices.IibbCol, indices.TemCol);

        return null;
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

    public async Task<(int? month, int? year)?> ExtractPeriodFromExcelAsync(string filePath)
    {
        return await Task.Run(() =>
        {
            try
            {
                _logger.LogInformation("Extracting period from Excel file: {FilePath}", filePath);

                if (!File.Exists(filePath))
                {
                    _logger.LogWarning("Excel file not found: {FilePath}", filePath);
                    return null;
                }

                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                using var package = new ExcelPackage(new FileInfo(filePath));

                // Try to find period in all worksheets
                foreach (var worksheet in package.Workbook.Worksheets)
                {
                    _logger.LogDebug("Searching for period in worksheet: {WorksheetName}", worksheet.Name);

                    var maxRow = Math.Min(worksheet.Dimension?.End.Row ?? 50, 50); // Check first 50 rows
                    var maxCol = Math.Min(worksheet.Dimension?.End.Column ?? 20, 20); // Check first 20 columns

                    for (int row = 1; row <= maxRow; row++)
                    {
                        for (int col = 1; col <= maxCol; col++)
                        {
                            var cell = worksheet.Cells[row, col];
                            var cellValue = cell.Text?.Trim();

                            if (string.IsNullOrEmpty(cellValue))
                                continue;

                            // Look for period labels
                            if (Regex.IsMatch(cellValue, @"Per[ií]odo|Periodo|Period|Fecha|Date|Mes|Month", RegexOptions.IgnoreCase))
                            {
                                // Check adjacent cells (right, below, two cells right)
                                var adjacentCells = new[]
                                {
                                    worksheet.Cells[row, col + 1].Text?.Trim(),
                                    worksheet.Cells[row + 1, col].Text?.Trim(),
                                    worksheet.Cells[row, col + 2].Text?.Trim()
                                };

                                foreach (var adjacentValue in adjacentCells)
                                {
                                    if (string.IsNullOrEmpty(adjacentValue))
                                        continue;

                                    var period = ExtractAndValidatePeriod(adjacentValue);
                                    if (period.HasValue)
                                    {
                                        _logger.LogInformation(
                                            "Found period in Excel: {Month}/{Year} at row {Row}, col {Col}", 
                                            period.Value.month, period.Value.year, row, col);
                                        return period;
                                    }
                                }
                            }

                            // Check if the cell itself contains a period
                            var periodInCell = ExtractAndValidatePeriod(cellValue);
                            if (periodInCell.HasValue)
                            {
                                _logger.LogInformation(
                                    "Found period in Excel: {Month}/{Year} at row {Row}, col {Col}", 
                                    periodInCell.Value.month, periodInCell.Value.year, row, col);
                                return periodInCell;
                            }

                            // Check if cell contains a DateTime value
                            if (cell.Value is DateTime dateValue)
                            {
                                _logger.LogInformation(
                                    "Found period from DateTime in Excel: {Month}/{Year} at row {Row}, col {Col}", 
                                    dateValue.Month, dateValue.Year, row, col);
                                return (dateValue.Month, dateValue.Year);
                            }
                        }
                    }
                }

                _logger.LogWarning("Could not extract period from Excel file: {FilePath}", Path.GetFileName(filePath));
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error extracting period from Excel file: {FilePath}", filePath);
                return null;
            }
        });
    }

    /// <summary>
    /// Extracts and validates a period from a string
    /// </summary>
    private (int month, int year)? ExtractAndValidatePeriod(string text)
    {
        if (string.IsNullOrEmpty(text))
            return null;

        // PRIORITY 1: Check for F621 format FIRST
        // Strategy: In F621 files, the correct period appears in the first 500 characters (header section)
        // Look for pattern: standalone "M YYYY" or "MM YYYY" (e.g., "7 2026" or "07 2026")
        
        // Extract first 500 chars to focus on header section only
        var headerText = text.Length > 500 ? text.Substring(0, 500) : text;
        
        // Pattern: Single or double digit month followed by 4-digit year (standalone)
        var f621Pattern = @"(?:^|\s)(\d{1,2})[\s\r\n]+(\d{4})(?:\s|$)";
        var f621Matches = Regex.Matches(headerText, f621Pattern, RegexOptions.Multiline);
        
        foreach (Match f621Match in f621Matches)
        {
            if (int.TryParse(f621Match.Groups[1].Value, out var f621Month) && 
                int.TryParse(f621Match.Groups[2].Value, out var f621Year) &&
                f621Month >= 1 && f621Month <= 12 && 
                f621Year >= 2000 && f621Year <= 2100)
            {
                _logger.LogInformation(
                    "✓ Extracted period from Excel using F621 header pattern: {Month}/{Year} (in first 500 chars)", 
                    f621Month, f621Year);
                return (f621Month, f621Year);
            }
        }

        // PRIORITY 2: SOIPA specific format - Table structure with headers and values in cells below
        // Structure: Table with headers "Mes Liquidado" | "Año" | other columns
        //            and values in next row: "JULIO" | "2026" | other values
        // The pattern needs to be flexible as Excel text extraction may concatenate cells differently
        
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
                _logger.LogInformation(
                    "✓ Extracted period from Excel using SOIPA table pattern (flexible): {Month}/{Year}. Month name: '{MonthName}'", 
                    soipaMonth.Value, soipaYear, monthName);
                return (soipaMonth.Value, soipaYear);
            }
        }
        
        // Try pattern 2: Simpler - just look for month name near "Mes Liquidado" and year near "Año"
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
                        "✓ Extracted period from Excel using SOIPA positional search: {Month}/{Year}. Month name: '{MonthName}'", 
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
            // UTHGRA specific format: "Mes: Julio / Año: 2026"
            @"Mes:\s*(Enero|Febrero|Marzo|Abril|Mayo|Junio|Julio|Agosto|Septiembre|Octubre|Noviembre|Diciembre|January|February|March|April|May|June|July|August|September|October|November|December)\s*/\s*A[ñn]o:\s*(\d{4})",
            // MM/YYYY or MM-YYYY
            @"(\d{1,2})[-/](\d{4})",
            // YYYY/MM or YYYY-MM
            @"(\d{4})[-/](\d{1,2})",
            // YYYYMM compact (standalone, no label)
            @"\b(20\d{2})(0[1-9]|1[0-2])\b",
            // Month name + Year (mixed case)
            @"(Enero|Febrero|Marzo|Abril|Mayo|Junio|Julio|Agosto|Septiembre|Octubre|Noviembre|Diciembre|January|February|March|April|May|June|July|August|September|October|November|December)\s+(\d{4})"
        };

        foreach (var pattern in periodPatterns)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success)
            {
                int? month = null;
                int? year = null;

                // Handle month name patterns
                if (!int.TryParse(match.Groups[1].Value, out _))
                {
                    var monthName = match.Groups[1].Value;
                    month = ConvertMonthNameToNumber(monthName);
                    if (int.TryParse(match.Groups[2].Value, out var y))
                    {
                        year = y;
                    }
                }
                // Handle numeric patterns
                else
                {
                    var group1 = match.Groups[1].Value;
                    var group2 = match.Groups[2].Value;

                    // F621-ACUSE format: "Período 202607" - Year and Month captured separately
                    if (group1.Length == 4 && group2.Length == 2)
                    {
                        if (int.TryParse(group1, out var y) && int.TryParse(group2, out var m) &&
                            y >= 2000 && y <= 2100 && m >= 1 && m <= 12)
                        {
                            year = y;
                            month = m;
                        }
                    }
                    else if (group1.Length == 4) // YYYY/MM or YYYYMM
                    {
                        if (int.TryParse(group1, out var y) && int.TryParse(group2, out var m))
                        {
                            year = y;
                            month = m;
                        }
                    }
                    else // MM/YYYY
                    {
                        if (int.TryParse(group1, out var m) && int.TryParse(group2, out var y))
                        {
                            month = m;
                            year = y;
                        }
                    }
                }

                // Validate month and year
                if (month.HasValue && year.HasValue && 
                    month.Value >= 1 && month.Value <= 12 && 
                    year.Value >= 2000 && year.Value <= 2100)
                {
                    return (month.Value, year.Value);
                }
            }
        }

        return null;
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
}

/// <summary>
/// Helper class to store column indices for monthly reports
/// </summary>
internal class ColumnIndices
{
    public int PeriodoCol { get; set; }
    public int F931Col { get; set; }
    public int SPCol { get; set; }
    public int SOIPACol { get; set; }
    public int UTHGRACol { get; set; }
    public int AutonomosCol { get; set; }
}

/// <summary>
/// Helper class to store column indices for tax reports
/// </summary>
internal class TaxColumnIndices
{
    public int PeriodoCol { get; set; }
    public int IvaCol { get; set; }
    public int IibbCol { get; set; }
    public int TemCol { get; set; }
}
