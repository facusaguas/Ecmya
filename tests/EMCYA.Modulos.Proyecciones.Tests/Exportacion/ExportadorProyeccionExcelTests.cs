using ClosedXML.Excel;
using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.DTOs;
using EMCYA.Modulos.Proyecciones.Exportacion;

namespace EMCYA.Modulos.Proyecciones.Tests.Exportacion;

public class ExportadorProyeccionExcelTests
{
    private ProyeccionEjercicioDto CrearProyeccionPrueba()
    {
        var ejercicioDto = new EjercicioDto
        {
            Id = 1,
            ClientId = 1,
            AnioCierre = 2026,
            MesCierre = 12,
            Nombre = "Proyección 2026 - Test",
            Estado = "Abierto",
            CreadoEn = DateTime.UtcNow
        };

        var meses = new List<Periodo>
        {
            new Periodo(2026, 1),
            new Periodo(2026, 2),
            new Periodo(2026, 3)
        };

        var columnas = new List<ColumnaDto>
        {
            new ColumnaDto
            {
                Codigo = "SP",
                Destino = "L",
                Titulo = "Salud Pública",
                Cuenta = "SP_TOTAL",
                SoloCierre = false,
                Estado = "CONFIRMADO"
            },
            new ColumnaDto
            {
                Codigo = "BRUTO",
                Destino = "I",
                Titulo = "Bruto",
                Cuenta = "F931_REM1",
                SoloCierre = false,
                Estado = "CONFIRMADO"
            }
        };

        var celdas = new Dictionary<DateOnly, Dictionary<string, CeldaDto?>>
        {
            [new DateOnly(2026, 1, 1)] = new Dictionary<string, CeldaDto?>
            {
                ["SP"] = new CeldaDto
                {
                    Periodo = new DateOnly(2026, 1, 1),
                    Columna = "SP",
                    Importe = 150000m,
                    Origen = "Documento",
                    Cuenta = "SP_TOTAL",
                    NombreDocumento = "SALUD_PUBLICA_2026-01.pdf",
                    ActualizadoEn = DateTime.UtcNow
                },
                ["BRUTO"] = new CeldaDto
                {
                    Periodo = new DateOnly(2026, 1, 1),
                    Columna = "BRUTO",
                    Importe = 1000000m,
                    Origen = "Documento",
                    Cuenta = "F931_REM1",
                    NombreDocumento = "F931_2026-01.pdf",
                    ActualizadoEn = DateTime.UtcNow
                }
            },
            [new DateOnly(2026, 2, 1)] = new Dictionary<string, CeldaDto?>
            {
                ["SP"] = new CeldaDto
                {
                    Periodo = new DateOnly(2026, 2, 1),
                    Columna = "SP",
                    Importe = 160000m,
                    Origen = "Documento",
                    Cuenta = "SP_TOTAL",
                    NombreDocumento = "SALUD_PUBLICA_2026-02.pdf",
                    ActualizadoEn = DateTime.UtcNow
                },
                ["BRUTO"] = new CeldaDto
                {
                    Periodo = new DateOnly(2026, 2, 1),
                    Columna = "BRUTO",
                    Importe = 1100000m,
                    Origen = "Manual",
                    Cuenta = "F931_REM1",
                    ActualizadoEn = DateTime.UtcNow
                }
            },
            [new DateOnly(2026, 3, 1)] = new Dictionary<string, CeldaDto?>()
        };

        var totales = new Dictionary<string, decimal>
        {
            ["SP"] = 310000m,
            ["BRUTO"] = 2100000m
        };

        return new ProyeccionEjercicioDto
        {
            Ejercicio = ejercicioDto,
            Meses = meses,
            Columnas = columnas,
            Celdas = celdas,
            Totales = totales
        };
    }

    [Fact]
    public void Exportar_ProyeccionValida_CreaArchivoExcel()
    {
        // Arrange
        var exportador = new ExportadorProyeccionExcel();
        var proyeccion = CrearProyeccionPrueba();

        // Act
        var stream = exportador.Exportar(proyeccion, "Test Cliente");

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public void Exportar_ProyeccionValida_ContieneHojaProyeccion()
    {
        // Arrange
        var exportador = new ExportadorProyeccionExcel();
        var proyeccion = CrearProyeccionPrueba();

        // Act
        var stream = exportador.Exportar(proyeccion, "Test Cliente");

        // Assert
        using var workbook = new XLWorkbook(stream);
        Assert.True(workbook.Worksheets.Contains("PROYECCION"));
    }

    [Fact]
    public void Exportar_ProyeccionValida_TieneTituloEnPrimeraFila()
    {
        // Arrange
        var exportador = new ExportadorProyeccionExcel();
        var proyeccion = CrearProyeccionPrueba();

        // Act
        var stream = exportador.Exportar(proyeccion, "Test Cliente");

        // Assert
        using var workbook = new XLWorkbook(stream);
        var hoja = workbook.Worksheet("PROYECCION");
        var titulo = hoja.Cell(1, 1).Value.ToString();
        
        Assert.Contains("Proyección 2026", titulo);
        Assert.Contains("Test Cliente", titulo);
    }

    [Fact]
    public void Exportar_ProyeccionValida_TieneEncabezadosDeColumnas()
    {
        // Arrange
        var exportador = new ExportadorProyeccionExcel();
        var proyeccion = CrearProyeccionPrueba();

        // Act
        var stream = exportador.Exportar(proyeccion, "Test Cliente");

        // Assert
        using var workbook = new XLWorkbook(stream);
        var hoja = workbook.Worksheet("PROYECCION");
        
        Assert.Equal("Período", hoja.Cell(3, 1).Value.ToString());
        Assert.Equal("Salud Pública", hoja.Cell(3, 2).Value.ToString());
        Assert.Equal("Bruto", hoja.Cell(3, 3).Value.ToString());
    }

    [Fact]
    public void Exportar_ProyeccionValida_TieneDatosEnFilas()
    {
        // Arrange
        var exportador = new ExportadorProyeccionExcel();
        var proyeccion = CrearProyeccionPrueba();

        // Act
        var stream = exportador.Exportar(proyeccion, "Test Cliente");

        // Assert
        using var workbook = new XLWorkbook(stream);
        var hoja = workbook.Worksheet("PROYECCION");
        
        // Verificar primera fila de datos (enero 2026)
        Assert.Contains("ene", hoja.Cell(4, 1).Value.ToString().ToLower());
        Assert.Equal(150000.0, hoja.Cell(4, 2).Value.GetNumber());
        Assert.Equal(1000000.0, hoja.Cell(4, 3).Value.GetNumber());
        
        // Verificar segunda fila de datos (febrero 2026)
        Assert.Contains("feb", hoja.Cell(5, 1).Value.ToString().ToLower());
        Assert.Equal(160000.0, hoja.Cell(5, 2).Value.GetNumber());
        Assert.Equal(1100000.0, hoja.Cell(5, 3).Value.GetNumber());
    }

    [Fact]
    public void Exportar_ProyeccionValida_TieneFormulasEnTotales()
    {
        // Arrange
        var exportador = new ExportadorProyeccionExcel();
        var proyeccion = CrearProyeccionPrueba();

        // Act
        var stream = exportador.Exportar(proyeccion, "Test Cliente");

        // Assert
        using var workbook = new XLWorkbook(stream);
        var hoja = workbook.Worksheet("PROYECCION");
        
        // Fila de totales es después de los 3 meses (fila 7)
        Assert.Equal("TOTAL", hoja.Cell(7, 1).Value.ToString());
        
        // Verificar que hay fórmulas SUM
        var formulaSP = hoja.Cell(7, 2).FormulaA1;
        var formulaBruto = hoja.Cell(7, 3).FormulaA1;
        
        Assert.Contains("SUM", formulaSP);
        Assert.Contains("SUM", formulaBruto);
    }

    [Fact]
    public void Exportar_CeldaConOrigenManual_TieneFondoAmarillo()
    {
        // Arrange
        var exportador = new ExportadorProyeccionExcel();
        var proyeccion = CrearProyeccionPrueba();

        // Act
        var stream = exportador.Exportar(proyeccion, "Test Cliente");

        // Assert
        using var workbook = new XLWorkbook(stream);
        var hoja = workbook.Worksheet("PROYECCION");
        
        // Celda BRUTO de febrero es manual (fila 5, columna 3)
        var celda = hoja.Cell(5, 3);
        var colorFondo = celda.Style.Fill.BackgroundColor;
        
        Assert.Equal(XLColor.LightYellow, colorFondo);
    }

    [Fact]
    public void Exportar_CeldasConDatos_TienenComentarios()
    {
        // Arrange
        var exportador = new ExportadorProyeccionExcel();
        var proyeccion = CrearProyeccionPrueba();

        // Act
        var stream = exportador.Exportar(proyeccion, "Test Cliente");

        // Assert
        using var workbook = new XLWorkbook(stream);
        var hoja = workbook.Worksheet("PROYECCION");
        
        // Celda SP de enero (fila 4, columna 2) debe tener comentario
        var celda = hoja.Cell(4, 2);
        Assert.True(celda.HasComment);
        
        var comentario = celda.GetComment().Text;
        Assert.Contains("Origen: Documento", comentario);
        Assert.Contains("SALUD_PUBLICA_2026-01.pdf", comentario);
        Assert.Contains("SP_TOTAL", comentario);
    }

    [Fact]
    public void Exportar_TextoConCaracteresEspeciales_PrevieneInyeccionFormulas()
    {
        // Arrange
        var exportador = new ExportadorProyeccionExcel();
        var proyeccion = CrearProyeccionPrueba();
        
        // Modificar una celda para que tenga un nombre de documento que empieza con =
        proyeccion.Celdas[new DateOnly(2026, 1, 1)]["SP"] = new CeldaDto
        {
            Periodo = new DateOnly(2026, 1, 1),
            Columna = "SP",
            Importe = 150000m,
            Origen = "Documento",
            Cuenta = "SP_TOTAL",
            NombreDocumento = "=MALICIOUS_FORMULA()",
            ActualizadoEn = DateTime.UtcNow
        };

        // Act
        var stream = exportador.Exportar(proyeccion, "Test Cliente");

        // Assert
        using var workbook = new XLWorkbook(stream);
        var hoja = workbook.Worksheet("PROYECCION");
        
        var celda = hoja.Cell(4, 2);
        var comentario = celda.GetComment().Text;
        
        // El comentario debe tener el apóstrofe para prevenir la fórmula
        Assert.Contains("'=MALICIOUS_FORMULA()", comentario);
    }
}
