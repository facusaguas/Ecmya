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

    // Colores del tema
    private static readonly Color HeaderBackgroundColor = Color.FromArgb(70, 130, 180); // Steel Blue
    private static readonly Color HeaderFontColor = Color.White;
    private static readonly Color AlternateRowColor = Color.FromArgb(240, 248, 255); // Alice Blue
    private static readonly Color TotalRowColor = Color.FromArgb(144, 238, 144); // Light Green
    private static readonly Color ErrorRowColor = Color.FromArgb(255, 200, 200); // Light Red

    public VoucherExcelService(ILogger<VoucherExcelService> logger)
    {
        _logger = logger;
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

        // Crear hoja principal de comprobantes
        var worksheet = package.Workbook.Worksheets.Add("Comprobantes");

        // Configurar encabezados
        var headers = new[]
        {
            "N°", "Archivo", "Tipo", "Número", "Fecha", "Proveedor", "CUIT",
            "Subtotal", "IVA", "% IVA", "Otros Imp.", "Total",
            "Descripción", "Forma Pago", "CAE", "Confianza", "Estado"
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
        var row = 2;
        var totalGeneral = 0m;
        var processedCount = 0;

        foreach (var result in results)
        {
            var data = result.ExtractedData;

            // N°
            worksheet.Cells[row, 1].Value = row - 1;

            // Archivo
            worksheet.Cells[row, 2].Value = result.FileName;

            if (result.Success && data != null)
            {
                // Tipo
                worksheet.Cells[row, 3].Value = data.TipoComprobante;

                // Número
                worksheet.Cells[row, 4].Value = data.NumeroComprobante;

                // Fecha
                worksheet.Cells[row, 5].Value = data.Fecha;
                worksheet.Cells[row, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                // Proveedor
                worksheet.Cells[row, 6].Value = data.Proveedor;

                // CUIT
                worksheet.Cells[row, 7].Value = data.CuitProveedor;

                // Subtotal
                if (data.Subtotal.HasValue)
                {
                    worksheet.Cells[row, 8].Value = data.Subtotal.Value;
                    worksheet.Cells[row, 8].Style.Numberformat.Format = "#,##0.00";
                }

                // IVA
                if (data.Iva.HasValue)
                {
                    worksheet.Cells[row, 9].Value = data.Iva.Value;
                    worksheet.Cells[row, 9].Style.Numberformat.Format = "#,##0.00";
                }

                // % IVA
                if (data.PorcentajeIva.HasValue)
                {
                    worksheet.Cells[row, 10].Value = data.PorcentajeIva.Value;
                    worksheet.Cells[row, 10].Style.Numberformat.Format = "0.0%";
                    worksheet.Cells[row, 10].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                // Otros Impuestos
                if (data.OtrosImpuestos.HasValue)
                {
                    worksheet.Cells[row, 11].Value = data.OtrosImpuestos.Value;
                    worksheet.Cells[row, 11].Style.Numberformat.Format = "#,##0.00";
                }

                // Total
                if (data.Total.HasValue)
                {
                    worksheet.Cells[row, 12].Value = data.Total.Value;
                    worksheet.Cells[row, 12].Style.Numberformat.Format = "#,##0.00";
                    worksheet.Cells[row, 12].Style.Font.Bold = true;
                    totalGeneral += data.Total.Value;
                }

                // Descripción
                worksheet.Cells[row, 13].Value = data.Descripcion;

                // Forma Pago
                worksheet.Cells[row, 14].Value = data.FormaPago;

                // CAE
                worksheet.Cells[row, 15].Value = data.Cae;

                // Confianza
                if (data.Confianza.HasValue)
                {
                    worksheet.Cells[row, 16].Value = data.Confianza.Value / 100;
                    worksheet.Cells[row, 16].Style.Numberformat.Format = "0%";
                    worksheet.Cells[row, 16].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                }

                // Estado
                worksheet.Cells[row, 17].Value = "OK";
                worksheet.Cells[row, 17].Style.Font.Color.SetColor(Color.Green);

                processedCount++;
            }
            else
            {
                // Marcar fila con error
                worksheet.Cells[row, 17].Value = result.Error ?? "Error";
                worksheet.Cells[row, 17].Style.Font.Color.SetColor(Color.Red);

                // Fondo rojo claro para toda la fila
                var errorRange = worksheet.Cells[row, 1, row, headers.Length];
                errorRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                errorRange.Style.Fill.BackgroundColor.SetColor(ErrorRowColor);
            }

            // Bordes para toda la fila
            var rowRange = worksheet.Cells[row, 1, row, headers.Length];
            rowRange.Style.Border.BorderAround(ExcelBorderStyle.Thin);
            foreach (var cell in rowRange)
            {
                cell.Style.Border.BorderAround(ExcelBorderStyle.Hair);
            }

            // Alternar colores de fila (solo si no tiene error)
            if (result.Success && (row - 1) % 2 == 0)
            {
                rowRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
                rowRange.Style.Fill.BackgroundColor.SetColor(AlternateRowColor);
            }

            row++;
        }

        // Fila de totales
        var totalRow = row;
        worksheet.Cells[totalRow, 1].Value = "";
        worksheet.Cells[totalRow, 2].Value = "TOTALES";
        worksheet.Cells[totalRow, 2].Style.Font.Bold = true;

        // Total general
        worksheet.Cells[totalRow, 12].Value = totalGeneral;
        worksheet.Cells[totalRow, 12].Style.Numberformat.Format = "#,##0.00";
        worksheet.Cells[totalRow, 12].Style.Font.Bold = true;
        worksheet.Cells[totalRow, 12].Style.Font.Size = 12;

        // Resumen
        worksheet.Cells[totalRow, 17].Value = $"{processedCount}/{results.Count}";
        worksheet.Cells[totalRow, 17].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

        // Estilo de la fila de totales
        var totalRange = worksheet.Cells[totalRow, 1, totalRow, headers.Length];
        totalRange.Style.Fill.PatternType = ExcelFillStyle.Solid;
        totalRange.Style.Fill.BackgroundColor.SetColor(TotalRowColor);
        totalRange.Style.Border.Top.Style = ExcelBorderStyle.Double;
        totalRange.Style.Border.Bottom.Style = ExcelBorderStyle.Double;

        // Ajustar anchos de columna
        worksheet.Column(1).Width = 5;    // N°
        worksheet.Column(2).Width = 30;   // Archivo
        worksheet.Column(3).Width = 15;   // Tipo
        worksheet.Column(4).Width = 20;   // Número
        worksheet.Column(5).Width = 12;   // Fecha
        worksheet.Column(6).Width = 35;   // Proveedor
        worksheet.Column(7).Width = 15;   // CUIT
        worksheet.Column(8).Width = 12;   // Subtotal
        worksheet.Column(9).Width = 12;   // IVA
        worksheet.Column(10).Width = 8;   // % IVA
        worksheet.Column(11).Width = 12;  // Otros Imp.
        worksheet.Column(12).Width = 14;  // Total
        worksheet.Column(13).Width = 40;  // Descripción
        worksheet.Column(14).Width = 15;  // Forma Pago
        worksheet.Column(15).Width = 18;  // CAE
        worksheet.Column(16).Width = 10;  // Confianza
        worksheet.Column(17).Width = 15;  // Estado

        // Congelar primera fila
        worksheet.View.FreezePanes(2, 1);

        // Agregar hoja de resumen
        AddSummarySheet(package, results, clientName, month, year, totalGeneral);

        _logger.LogInformation("Excel generated successfully. Total: {Total:C}, Processed: {Processed}/{Total}",
            totalGeneral, processedCount, results.Count);

        return package.GetAsByteArray();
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
                Total = g.Sum(r => r.ExtractedData?.Total ?? 0)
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
}
