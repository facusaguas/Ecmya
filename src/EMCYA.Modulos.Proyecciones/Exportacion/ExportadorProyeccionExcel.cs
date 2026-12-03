using ClosedXML.Excel;
using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.DTOs;
using System.Globalization;

namespace EMCYA.Modulos.Proyecciones.Exportacion;

/// <summary>
/// Exporta una proyección a formato Excel con ClosedXML.
/// Genera un archivo .xlsx con hojas de proyección, bancos, retenciones, etc.
/// </summary>
public class ExportadorProyeccionExcel
{
    private readonly CultureInfo _cultura = new("es-AR");
    private const int TamanioLetraNumeros = 12;
    private const string FormatoNumero = "#,##0.00";

    /// <summary>
    /// Exporta la proyección a un stream de Excel.
    /// </summary>
    public Stream Exportar(ProyeccionEjercicioDto proyeccion, string nombreCliente)
    {
        using var workbook = new XLWorkbook();

        // Crear hoja de proyección principal
        CrearHojaProyeccion(workbook, proyeccion, nombreCliente);

        // TODO: Agregar otras hojas (BANCOS, RETENCIONES, etc.) en futuras tareas

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    private void CrearHojaProyeccion(IXLWorkbook workbook, ProyeccionEjercicioDto proyeccion, string nombreCliente)
    {
        var hoja = workbook.Worksheets.Add("PROYECCION");

        // Título y encabezado
        hoja.Cell(1, 1).Value = $"Proyección {proyeccion.Ejercicio.AnioCierre} - {nombreCliente}";
        hoja.Cell(1, 1).Style.Font.Bold = true;
        hoja.Cell(1, 1).Style.Font.FontSize = 14;

        // Encabezados de columnas
        int fila = 3;
        int col = 1;

        hoja.Cell(fila, col).Value = "Período";
        hoja.Cell(fila, col).Style.Font.Bold = true;
        hoja.Cell(fila, col).Style.Fill.BackgroundColor = XLColor.DarkGray;
        hoja.Cell(fila, col).Style.Font.FontColor = XLColor.White;
        col++;

        // Columnas de datos (solo las no omitidas)
        var columnasActivas = proyeccion.Columnas.Where(c => c.Estado != "OMITIDA").ToList();
        var colIndexMap = new Dictionary<string, int>(); // Mapa de código de columna a índice en Excel

        foreach (var columna in columnasActivas)
        {
            colIndexMap[columna.Codigo] = col;
            
            // Título de la columna con tooltip
            var celda = hoja.Cell(fila, col);
            celda.Value = columna.Titulo;
            celda.Style.Font.Bold = true;
            celda.Style.Fill.BackgroundColor = XLColor.DarkGray;
            celda.Style.Font.FontColor = XLColor.White;
            celda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            
            // Agregar comentario con información adicional
            if (!string.IsNullOrWhiteSpace(columna.Cuenta))
            {
                celda.CreateComment().AddText($"Destino: {columna.Destino}\nCuenta: {columna.Cuenta}\nEstado: {columna.Estado}");
            }

            col++;
        }

        fila++;

        // Filas de meses
        int filaInicioDatos = fila;
        foreach (var periodo in proyeccion.Meses)
        {
            col = 1;
            var fecha = new DateOnly(periodo.Anio, periodo.Mes, 1);

            // Período (formato MMM-yyyy)
            hoja.Cell(fila, col).Value = fecha.ToString("MMM-yyyy", _cultura);
            hoja.Cell(fila, col).Style.Font.Bold = true;
            hoja.Cell(fila, col).Style.Fill.BackgroundColor = XLColor.LightGray;
            col++;

            // Celdas de datos
            var celdasDelMes = proyeccion.Celdas.ContainsKey(fecha) 
                ? proyeccion.Celdas[fecha] 
                : new Dictionary<string, CeldaDto?>();

            foreach (var columna in columnasActivas)
            {
                var celda = celdasDelMes.ContainsKey(columna.Codigo) 
                    ? celdasDelMes[columna.Codigo] 
                    : null;

                var celdaExcel = hoja.Cell(fila, col);

                if (celda?.Importe.HasValue == true)
                {
                    // Escribir valor
                    celdaExcel.Value = (double)celda.Importe.Value;
                    celdaExcel.Style.NumberFormat.Format = FormatoNumero;
                    celdaExcel.Style.Font.FontSize = TamanioLetraNumeros;
                    celdaExcel.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                    // Color de fondo según origen
                    if (celda.Origen == "Manual")
                    {
                        celdaExcel.Style.Fill.BackgroundColor = XLColor.LightYellow;
                    }

                    // Agregar comentario con información del documento
                    var comentario = $"Origen: {celda.Origen}\n";
                    comentario += $"Actualizado: {celda.ActualizadoEn:dd/MM/yyyy HH:mm}\n";
                    
                    if (!string.IsNullOrWhiteSpace(celda.NombreDocumento))
                    {
                        comentario += $"Documento: {PrevenirInyeccionFormulas(celda.NombreDocumento)}\n";
                    }
                    
                    if (!string.IsNullOrWhiteSpace(celda.Cuenta))
                    {
                        comentario += $"Cuenta: {celda.Cuenta}\n";
                    }
                    
                    if (!string.IsNullOrWhiteSpace(celda.Detalle))
                    {
                        comentario += $"Detalle: {PrevenirInyeccionFormulas(celda.Detalle)}";
                    }

                    celdaExcel.CreateComment().AddText(comentario.TrimEnd());
                }
                else
                {
                    // Celda vacía
                    celdaExcel.Value = "";
                }

                col++;
            }

            fila++;
        }

        // Fila de totales
        col = 1;
        hoja.Cell(fila, col).Value = "TOTAL";
        hoja.Cell(fila, col).Style.Font.Bold = true;
        hoja.Cell(fila, col).Style.Fill.BackgroundColor = XLColor.LightGray;
        col++;

        int filaTotal = fila;
        int cantidadMeses = proyeccion.Meses.Count;

        foreach (var columna in columnasActivas)
        {
            if (colIndexMap.TryGetValue(columna.Codigo, out int colIndex))
            {
                var celdaTotal = hoja.Cell(filaTotal, colIndex);
                
                // Crear fórmula SUM para el total
                var rangoInicio = hoja.Cell(filaInicioDatos, colIndex).Address;
                var rangoFin = hoja.Cell(filaInicioDatos + cantidadMeses - 1, colIndex).Address;
                celdaTotal.FormulaA1 = $"SUM({rangoInicio}:{rangoFin})";
                
                celdaTotal.Style.Font.Bold = true;
                celdaTotal.Style.NumberFormat.Format = FormatoNumero;
                celdaTotal.Style.Font.FontSize = TamanioLetraNumeros;
                celdaTotal.Style.Fill.BackgroundColor = XLColor.LightGray;
                celdaTotal.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }
        }

        // Ajustar anchos de columna
        hoja.Columns().AdjustToContents();
        
        // Columna de período un poco más ancha
        hoja.Column(1).Width = 15;
    }

    /// <summary>
    /// Previene inyección de fórmulas en celdas de texto.
    /// Si el texto empieza con =, +, -, @ se agrega un apóstrofe al inicio.
    /// </summary>
    private string PrevenirInyeccionFormulas(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return texto;

        var primerCaracter = texto.TrimStart()[0];
        if (primerCaracter == '=' || primerCaracter == '+' || primerCaracter == '-' || primerCaracter == '@')
        {
            return "'" + texto;
        }

        return texto;
    }
}
