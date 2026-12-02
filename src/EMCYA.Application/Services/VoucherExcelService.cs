using System.Globalization;
using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.Extensions.Logging;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;

namespace EMCYA.Application.Services;

/// <summary>
/// Servicio para generar archivos Excel con los datos de vouchers procesados
/// </summary>
public class VoucherExcelService : IVoucherExcelService
{
    private readonly ILogger<VoucherExcelService> _logger;
    private readonly IVoucherReportService _voucherReportService;

    // Colores del tema
    private static readonly Color HeaderBackgroundColor = Color.FromArgb(70, 130, 180); // Steel Blue
    private static readonly Color HeaderFontColor = Color.White;
    private static readonly Color AlternateRowColor = Color.FromArgb(240, 248, 255); // Alice Blue
    private static readonly Color TotalRowColor = Color.FromArgb(144, 238, 144); // Light Green
    private static readonly Color ErrorRowColor = Color.FromArgb(255, 200, 200); // Light Red

    public VoucherExcelService(
        ILogger<VoucherExcelService> logger,
        IVoucherReportService voucherReportService)
    {
        _logger = logger;
        _voucherReportService = voucherReportService;
        // EPPlus requiere licencia. Configurar como NonCommercial para uso no comercial
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
    }

    public byte[] GenerateExcel(
        List<VoucherProcessingResultDto> results,
        string clientName,
        int month,
        int year)
    {
        _logger.LogInformation("Generating Excel for {ClientName}, {Month}/{Year} with {Count} vouchers",
            clientName, month, year, results.Count);

        using var package = new ExcelPackage();

        // Crear hoja "Compras" según estructura de referencia
        var worksheet = package.Workbook.Worksheets.Add("Compras");

        // Definir las columnas según la estructura de referencia
        var headers = new[]
        {
            "Fecha de Emisión",
            "Tipo de Comprobante",
            "Punto de Venta",
            "Número",
            "Punto de Registración",
            "Número de Documento del Cliente",
            "Razon Social de Cliente",
            "Situación de IVA del Cliente",
            "Código de ConceptO",
            "Tasa de IVA Inscripto",
            "Importe Exento",
            "Impuestos Internos / No Gravado",
            "Importe Neto",
            "IVA Inscripto",
            "Importe Total del Comprobante",
            "TEM",
            "IBB",
            "IVA",
            "IMP NAC",
            "",  // Columna vacía
            "IVA 21",
            "IVA 10,5",
            "IVA 27",
            "NETO 21",
            "NETO 10,5",
            "NETO 27",
            "Neto 0"
        };

        // Escribir encabezados
        for (int i = 0; i < headers.Length; i++)
        {
            var cell = worksheet.Cells[1, i + 1];
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.Color.SetColor(HeaderFontColor);
            cell.Style.Fill.PatternType = ExcelFillStyle.Solid;
            cell.Style.Fill.BackgroundColor.SetColor(HeaderBackgroundColor);
            cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            cell.Style.VerticalAlignment = ExcelVerticalAlignment.Center;
            cell.Style.Border.BorderAround(ExcelBorderStyle.Thin);
        }

        // Altura del header
        worksheet.Row(1).Height = 25;

        // Escribir datos
        int currentRow = 2;
        var totalGeneral = 0m;
        var processedCount = 0;

        foreach (var result in results)
        {
            if (!result.Success || result.ExtractedData == null)
            {
                _logger.LogWarning("Skipping failed voucher: {FileName}", result.FileName);
                continue;
            }

            var data = result.ExtractedData;

            // Determinar cuántas filas se necesitan según las alícuotas de IVA presentes
            var ivaRows = GetIvaRows(data);

            if (ivaRows.Count == 0)
            {
                // Si no hay IVAs desglosados, escribir una fila con los datos generales
                WriteExcelRow(worksheet, currentRow, data, null);
                currentRow++;
                processedCount++;
            }
            else
            {
                // Escribir una fila por cada alícuota de IVA
                foreach (var ivaRow in ivaRows)
                {
                    WriteExcelRow(worksheet, currentRow, data, ivaRow);
                    currentRow++;
                    processedCount++;
                }
            }

            if (data.ImporteTotalComprobante.HasValue)
            {
                totalGeneral += data.ImporteTotalComprobante.Value;
            }
        }

        // Ajustar anchos de columna
        worksheet.Column(1).Width = 15;   // Fecha de Emisión
        worksheet.Column(2).Width = 20;   // Tipo de Comprobante
        worksheet.Column(3).Width = 12;   // Punto de Venta
        worksheet.Column(4).Width = 15;   // Número
        worksheet.Column(5).Width = 18;   // Punto de Registración
        worksheet.Column(6).Width = 20;   // Número de Documento
        worksheet.Column(7).Width = 35;   // Razón Social
        worksheet.Column(8).Width = 25;   // Situación IVA
        worksheet.Column(9).Width = 15;   // Código Concepto
        worksheet.Column(10).Width = 18;  // Tasa IVA Inscripto
        worksheet.Column(11).Width = 14;  // Importe Exento
        worksheet.Column(12).Width = 22;  // Impuestos Internos
        worksheet.Column(13).Width = 14;  // Importe Neto
        worksheet.Column(14).Width = 14;  // IVA Inscripto
        worksheet.Column(15).Width = 22;  // Importe Total
        worksheet.Column(16).Width = 10;  // TEM
        worksheet.Column(17).Width = 10;  // IBB
        worksheet.Column(18).Width = 10;  // IVA
        worksheet.Column(19).Width = 10;  // IMP NAC
        worksheet.Column(20).Width = 5;   // Columna vacía
        worksheet.Column(21).Width = 12;  // IVA 21
        worksheet.Column(22).Width = 12;  // IVA 10,5
        worksheet.Column(23).Width = 12;  // IVA 27
        worksheet.Column(24).Width = 12;  // NETO 21
        worksheet.Column(25).Width = 12;  // NETO 10,5
        worksheet.Column(26).Width = 12;  // NETO 27
        worksheet.Column(27).Width = 12;  // Neto 0

        // Congelar primera fila
        worksheet.View.FreezePanes(2, 1);

        // Agregar hoja de resumen (opcional - con la estructura antigua para estadísticas)
        AddSummarySheet(package, results, clientName, month, year, totalGeneral);

        _logger.LogInformation("Excel generated successfully. Total: {Total:C}, Rows: {Rows}",
            totalGeneral, currentRow - 2);

        return package.GetAsByteArray();
    }

    /// <summary>
    /// Determina las filas de IVA que se deben generar según las alícuotas presentes
    /// </summary>
    private List<IvaRowData> GetIvaRows(GeminiVoucherResponseDto data)
    {
        var rows = new List<IvaRowData>();

        if (data.Iva21.HasValue && data.Iva21.Value > 0)
        {
            rows.Add(new IvaRowData
            {
                TasaIva = "21",
                IvaAmount = data.Iva21.Value,
                NetAmount = data.Neto21 ?? 0,
                Iva21 = data.Iva21.Value,
                Neto21 = data.Neto21 ?? 0
            });
        }

        if (data.Iva10_5.HasValue && data.Iva10_5.Value > 0)
        {
            rows.Add(new IvaRowData
            {
                TasaIva = "10.5",
                IvaAmount = data.Iva10_5.Value,
                NetAmount = data.Neto10_5 ?? 0,
                Iva10_5 = data.Iva10_5.Value,
                Neto10_5 = data.Neto10_5 ?? 0
            });
        }

        if (data.Iva27.HasValue && data.Iva27.Value > 0)
        {
            rows.Add(new IvaRowData
            {
                TasaIva = "27",
                IvaAmount = data.Iva27.Value,
                NetAmount = data.Neto27 ?? 0,
                Iva27 = data.Iva27.Value,
                Neto27 = data.Neto27 ?? 0
            });
        }

        return rows;
    }

    /// <summary>
    /// Escribe una fila de datos en el Excel según la estructura de referencia
    /// </summary>
    private void WriteExcelRow(
        ExcelWorksheet worksheet,
        int row,
        GeminiVoucherResponseDto data,
        IvaRowData? ivaRow)
    {
        int col = 1;

        // Fecha de Emisión
        worksheet.Cells[row, col++].Value = data.FechaEmision ?? "";

        // Tipo de Comprobante
        worksheet.Cells[row, col++].Value = data.TipoComprobante ?? "";

        // Punto de Venta
        worksheet.Cells[row, col++].Value = data.PuntoVenta ?? "";

        // Número
        worksheet.Cells[row, col++].Value = data.Numero ?? "";

        // Punto de Registración
        worksheet.Cells[row, col++].Value = data.PuntoRegistracion ?? "";

        // Número de Documento del Cliente
        worksheet.Cells[row, col++].Value = data.NumeroDocumentoCliente ?? "";

        // Razón Social de Cliente
        worksheet.Cells[row, col++].Value = data.RazonSocialCliente ?? "";

        // Situación de IVA del Cliente
        worksheet.Cells[row, col++].Value = data.SituacionIvaCliente ?? "";

        // Código de Concepto
        worksheet.Cells[row, col++].Value = data.CodigoConcepto ?? "";

        // Tasa de IVA Inscripto (usar la tasa de la fila si hay múltiples IVAs)
        var cell = worksheet.Cells[row, col++];
        cell.Value = ivaRow != null ? $"{ivaRow.TasaIva}%" : (data.TasaIvaInscripto ?? "");

        // Importe Exento
        cell = worksheet.Cells[row, col++];
        cell.Value = data.ImporteExento ?? 0;
        cell.Style.Numberformat.Format = "#,##0.00";

        // Impuestos Internos / No Gravado
        cell = worksheet.Cells[row, col++];
        cell.Value = data.ImpuestosInternosNoGravado ?? 0;
        cell.Style.Numberformat.Format = "#,##0.00";

        // Importe Neto (usar netAmount de la fila IVA si está presente, sino el valor general)
        cell = worksheet.Cells[row, col++];
        cell.Value = ivaRow != null ? ivaRow.NetAmount : (data.ImporteNeto ?? 0);
        cell.Style.Numberformat.Format = "#,##0.00";

        // IVA Inscripto (usar ivaAmount de la fila IVA si está presente, sino el valor general)
        cell = worksheet.Cells[row, col++];
        cell.Value = ivaRow != null ? ivaRow.IvaAmount : (data.IvaInscripto ?? 0);
        cell.Style.Numberformat.Format = "#,##0.00";

        // Importe Total del Comprobante
        cell = worksheet.Cells[row, col++];
        cell.Value = data.ImporteTotalComprobante ?? 0;
        cell.Style.Numberformat.Format = "#,##0.00";
        cell.Style.Font.Bold = true;

        // TEM
        cell = worksheet.Cells[row, col++];
        cell.Value = data.Tem ?? 0;
        cell.Style.Numberformat.Format = "#,##0.00";

        // IBB
        cell = worksheet.Cells[row, col++];
        cell.Value = data.Ibb ?? 0;
        cell.Style.Numberformat.Format = "#,##0.00";

        // IVA (Percepción)
        cell = worksheet.Cells[row, col++];
        cell.Value = data.IvaPercepcion ?? 0;
        cell.Style.Numberformat.Format = "#,##0.00";

        // IMP NAC
        cell = worksheet.Cells[row, col++];
        cell.Value = data.ImpNac ?? 0;
        cell.Style.Numberformat.Format = "#,##0.00";

        // Columna vacía
        col++;

        // IVA 21 (mostrar solo en la fila correspondiente)
        cell = worksheet.Cells[row, col++];
        cell.Value = ivaRow != null ? ivaRow.Iva21 : (data.Iva21 ?? 0);
        cell.Style.Numberformat.Format = "#,##0.00";

        // IVA 10,5 (mostrar solo en la fila correspondiente)
        cell = worksheet.Cells[row, col++];
        cell.Value = ivaRow != null ? ivaRow.Iva10_5 : (data.Iva10_5 ?? 0);
        cell.Style.Numberformat.Format = "#,##0.00";

        // IVA 27 (mostrar solo en la fila correspondiente)
        cell = worksheet.Cells[row, col++];
        cell.Value = ivaRow != null ? ivaRow.Iva27 : (data.Iva27 ?? 0);
        cell.Style.Numberformat.Format = "#,##0.00";

        // NETO 21
        cell = worksheet.Cells[row, col++];
        cell.Value = ivaRow != null ? ivaRow.Neto21 : (data.Neto21 ?? 0);
        cell.Style.Numberformat.Format = "#,##0.00";

        // NETO 10,5
        cell = worksheet.Cells[row, col++];
        cell.Value = ivaRow != null ? ivaRow.Neto10_5 : (data.Neto10_5 ?? 0);
        cell.Style.Numberformat.Format = "#,##0.00";

        // NETO 27
        cell = worksheet.Cells[row, col++];
        cell.Value = ivaRow != null ? ivaRow.Neto27 : (data.Neto27 ?? 0);
        cell.Style.Numberformat.Format = "#,##0.00";

        // Neto 0
        cell = worksheet.Cells[row, col++];
        cell.Value = data.Neto0 ?? 0;
        cell.Style.Numberformat.Format = "#,##0.00";

        // Bordes para toda la fila
        var rowRange = worksheet.Cells[row, 1, row, col - 1];
        rowRange.Style.Border.BorderAround(ExcelBorderStyle.Thin);
        foreach (var c in rowRange)
        {
            c.Style.Border.BorderAround(ExcelBorderStyle.Hair);
        }

        // Alternar colores de fila
        if ((row - 1) % 2 == 0)
        {
            rowRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
            rowRange.Style.Fill.BackgroundColor.SetColor(AlternateRowColor);
        }
    }

    /// <summary>
    /// Clase auxiliar para representar una fila de IVA con todas sus alícuotas
    /// </summary>
    private class IvaRowData
    {
        public string TasaIva { get; set; } = string.Empty;
        public decimal IvaAmount { get; set; }
        public decimal NetAmount { get; set; }
        public decimal Iva21 { get; set; }
        public decimal Neto21 { get; set; }
        public decimal Iva10_5 { get; set; }
        public decimal Neto10_5 { get; set; }
        public decimal Iva27 { get; set; }
        public decimal Neto27 { get; set; }
    }

    public async Task<string> GenerateAndSaveExcelAsync(
        List<VoucherProcessingResultDto> results,
        string clientName,
        int month,
        int year,
        string outputPath)
    {
        var excelBytes = GenerateExcel(results, clientName, month, year);

        // Asegurar que el directorio existe
        var directory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllBytesAsync(outputPath, excelBytes);

        _logger.LogInformation("Excel saved to: {Path}", outputPath);

        return outputPath;
    }

    private void AddSummarySheet(
        ExcelPackage package,
        List<VoucherProcessingResultDto> results,
        string clientName,
        int month,
        int year,
        decimal totalGeneral)
    {
        var worksheet = package.Workbook.Worksheets.Add("Resumen");

        // Título
        worksheet.Cells[1, 1].Value = "RESUMEN DE COMPROBANTES";
        worksheet.Cells[1, 1, 1, 3].Merge = true;
        worksheet.Cells[1, 1].Style.Font.Bold = true;
        worksheet.Cells[1, 1].Style.Font.Size = 16;
        worksheet.Cells[1, 1].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        // Info del reporte
        var row = 3;

        worksheet.Cells[row, 1].Value = "Cliente:";
        worksheet.Cells[row, 1].Style.Font.Bold = true;
        worksheet.Cells[row, 2].Value = clientName;
        row++;

        worksheet.Cells[row, 1].Value = "Período:";
        worksheet.Cells[row, 1].Style.Font.Bold = true;
        worksheet.Cells[row, 2].Value = $"{GetMonthName(month)} {year}";
        row++;

        worksheet.Cells[row, 1].Value = "Fecha de generación:";
        worksheet.Cells[row, 1].Style.Font.Bold = true;
        worksheet.Cells[row, 2].Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        row += 2;

        // Estadísticas
        worksheet.Cells[row, 1].Value = "ESTADÍSTICAS";
        worksheet.Cells[row, 1].Style.Font.Bold = true;
        worksheet.Cells[row, 1].Style.Font.Size = 12;
        row++;

        var successCount = results.Count(r => r.Success);
        var errorCount = results.Count(r => !r.Success);

        worksheet.Cells[row, 1].Value = "Total de comprobantes:";
        worksheet.Cells[row, 2].Value = results.Count;
        row++;

        worksheet.Cells[row, 1].Value = "Procesados correctamente:";
        worksheet.Cells[row, 2].Value = successCount;
        worksheet.Cells[row, 2].Style.Font.Color.SetColor(Color.Green);
        row++;

        worksheet.Cells[row, 1].Value = "Con errores:";
        worksheet.Cells[row, 2].Value = errorCount;
        if (errorCount > 0)
            worksheet.Cells[row, 2].Style.Font.Color.SetColor(Color.Red);
        row += 2;

        // Totales por tipo de comprobante
        worksheet.Cells[row, 1].Value = "TOTALES POR TIPO";
        worksheet.Cells[row, 1].Style.Font.Bold = true;
        worksheet.Cells[row, 1].Style.Font.Size = 12;
        row++;

        var byType = results
            .Where(r => r.Success && r.ExtractedData != null)
            .GroupBy(r => r.ExtractedData!.TipoComprobante ?? "Sin tipo")
            .Select(g => new
            {
                Tipo = g.Key,
                Cantidad = g.Count(),
                Total = g.Sum(r => r.ExtractedData?.ImporteTotalComprobante ?? 0)
            })
            .OrderByDescending(x => x.Total);

        foreach (var tipo in byType)
        {
            worksheet.Cells[row, 1].Value = tipo.Tipo;
            worksheet.Cells[row, 2].Value = tipo.Cantidad;
            worksheet.Cells[row, 3].Value = tipo.Total;
            worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
            row++;
        }

        row++;

        // Total general
        worksheet.Cells[row, 1].Value = "TOTAL GENERAL:";
        worksheet.Cells[row, 1].Style.Font.Bold = true;
        worksheet.Cells[row, 1].Style.Font.Size = 14;
        worksheet.Cells[row, 3].Value = totalGeneral;
        worksheet.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
        worksheet.Cells[row, 3].Style.Font.Bold = true;
        worksheet.Cells[row, 3].Style.Font.Size = 14;

        // Fondo destacado para total
        var totalRange = worksheet.Cells[row, 1, row, 3];
        totalRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
        totalRange.Style.Fill.BackgroundColor.SetColor(TotalRowColor);

        // Ajustar anchos
        worksheet.Column(1).Width = 25;
        worksheet.Column(2).Width = 15;
        worksheet.Column(3).Width = 15;
    }

    private static string GetMonthName(int month)
    {
        return month switch
        {
            1 => "Enero",
            2 => "Febrero",
            3 => "Marzo",
            4 => "Abril",
            5 => "Mayo",
            6 => "Junio",
            7 => "Julio",
            8 => "Agosto",
            9 => "Septiembre",
            10 => "Octubre",
            11 => "Noviembre",
            12 => "Diciembre",
            _ => month.ToString()
        };
    }

    /// <summary>
    /// Genera un archivo Excel desde los datos procesados guardados en la base de datos
    /// </summary>
    public async Task<byte[]> GenerateExcelFromReportAsync(int reportId)
    {
        _logger.LogInformation("Generating Excel from database for report {ReportId}", reportId);

        // Obtener el reporte completo con sus imágenes
        var report = await _voucherReportService.GetReportByIdAsync(reportId);
        if (report == null)
        {
            _logger.LogError("Report {ReportId} not found", reportId);
            throw new InvalidOperationException($"Reporte {reportId} no encontrado");
        }

        if (report.Images == null || !report.Images.Any())
        {
            _logger.LogWarning("Report {ReportId} has no images", reportId);
            throw new InvalidOperationException($"El reporte {reportId} no tiene imágenes");
        }

        // Filtrar solo las imágenes procesadas correctamente (con ProcessData)
        var processedImages = report.Images
            .Where(img => !string.IsNullOrWhiteSpace(img.ProcessData))
            .ToList();

        if (!processedImages.Any())
        {
            _logger.LogWarning("Report {ReportId} has no successfully processed images", reportId);
            throw new InvalidOperationException($"El reporte {reportId} no tiene imágenes procesadas correctamente");
        }

        _logger.LogInformation("Found {Count} processed images for report {ReportId}", 
            processedImages.Count, reportId);

        // Convertir los datos de JSON a VoucherProcessingResultDto
        var results = new List<VoucherProcessingResultDto>();

        foreach (var image in processedImages)
        {
            try
            {
                // Deserializar el JSON guardado
                var extractedData = System.Text.Json.JsonSerializer.Deserialize<GeminiVoucherResponseDto>(
                    image.ProcessData,
                    new System.Text.Json.JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
                    });

                if (extractedData != null)
                {
                    results.Add(new VoucherProcessingResultDto
                    {
                        ImageId = image.Id,
                        FileName = image.FileName,
                        Success = true,
                        ExtractedData = extractedData
                    });
                }
                else
                {
                    _logger.LogWarning("Failed to deserialize ProcessData for image {ImageId}", image.Id);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deserializing ProcessData for image {ImageId}", image.Id);
            }
        }

        if (!results.Any())
        {
            throw new InvalidOperationException($"No se pudieron cargar los datos procesados del reporte {reportId}");
        }

        _logger.LogInformation("Successfully loaded {Count} vouchers from database for Excel generation", 
            results.Count);

        // Usar el método existente para generar el Excel
        return GenerateExcel(results, report.ClientName, report.Month, report.Year);
    }
}
