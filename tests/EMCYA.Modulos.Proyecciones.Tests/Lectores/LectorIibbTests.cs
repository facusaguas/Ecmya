using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using Xunit;

namespace EMCYA.Modulos.Proyecciones.Tests.Lectores;

public sealed class LectorIibbTests
{
    private readonly LectorIibb _lector = new();

    [Fact]
    public void Leer_DocumentoVacio_RetornaResultadoVacio()
    {
        // Arrange
        var doc = DocumentoTexto.DesdeTexto("");

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("IIBB", resultado.Tipo);
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_ExtraePeriodo()
    {
        // Arrange
        var texto = @"
CONVENIO MULTILATERAL
PERIODO: 05/2024
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(5, resultado.Periodo.Value.Mes);
    }

    [Fact]
    public void Leer_ExtraeTotales_ConDosColumnas()
    {
        // Arrange
        var texto = @"
DDJJ INGRESOS BRUTOS - CONVENIO MULTILATERAL
PERIODO: 05/2024

TOTALES   150.000,00   50.000,00   10.000,00   5.000,00   0,00   85.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(150000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(5000m, resultado.Conceptos["IIBB_A_FAVOR"]);
        Assert.Equal(85000m, resultado.Conceptos["IIBB_A_PAGAR"]);
    }

    [Fact]
    public void Leer_ExtraeTotales_SinAPagar()
    {
        // Arrange
        var texto = @"
CONVENIO MULTILATERAL CM03
PERIODO: 06/2024

TOTALES   200.000,00   80.000,00   30.000,00   10.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(200000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(10000m, resultado.Conceptos["IIBB_A_FAVOR"]);
        Assert.False(resultado.Conceptos.ContainsKey("IIBB_A_PAGAR"));
    }

    [Fact]
    public void Leer_TotalesConFormatoPuntoYComa()
    {
        // Arrange
        var texto = @"
CM03 - DDJJ MENSUAL
PERIODO: 07/2024

Jurisdicción  Base Imponible  Impuesto
Buenos Aires  5.000.000,00    125.000,00
Córdoba       3.000.000,00    75.000,00

LIQUIDACIÓN
TOTALES   200.000,00    50.000,00    15.000,00    0,00    135.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(200000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(0m, resultado.Conceptos["IIBB_A_FAVOR"]); // columna 4 es 0
        Assert.False(resultado.Conceptos.ContainsKey("IIBB_A_PAGAR")); // Solo 5 columnas
    }

    [Fact]
    public void Leer_TotalesMayusculas_FuncionaCorrectamente()
    {
        // Arrange
        var texto = @"
CM03
PERIODO: 08/2024

TOTALES   100.000,00   20.000,00   5.000,00   2.500,00   0,00   72.500,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(100000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(2500m, resultado.Conceptos["IIBB_A_FAVOR"]);
    }

    [Fact]
    public void Leer_TotalesMinusculas_FuncionaCorrectamente()
    {
        // Arrange
        var texto = @"
CM03
PERIODO: 09/2024

totales   50.000,00   10.000,00   3.000,00   1.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(50000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(1000m, resultado.Conceptos["IIBB_A_FAVOR"]);
    }

    [Fact]
    public void Leer_SinLineaDeTotales_NoExtraConceptos()
    {
        // Arrange
        var texto = @"
CM03
PERIODO: 10/2024

Buenos Aires  5.000.000,00    125.000,00
Córdoba       3.000.000,00    75.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_DocumentoCompleto_ExtraeTodosLosDatos()
    {
        // Arrange
        var texto = @"
DECLARACIÓN JURADA
CONVENIO MULTILATERAL CM03
PERIODO: 11/2024

Detalle por Jurisdicción:
Jurisdicción           Base Imponible    Alícuota   Impuesto Determinado
Buenos Aires          15.000.000,00      2,50%      375.000,00
Córdoba                8.000.000,00      3,00%      240.000,00
Santa Fe               5.000.000,00      3,50%      175.000,00
Mendoza                2.000.000,00      4,00%       80.000,00

LIQUIDACIÓN FINAL:
TOTALES   870.000,00   150.000,00   80.000,00   45.000,00   10.000,00   585.000,00

Resumen:
- Impuesto Determinado: 870.000,00
- Deducciones: 150.000,00
- Retenciones y Percepciones: 80.000,00
- Saldo a Favor: 45.000,00
- Otros Conceptos: 10.000,00
- Total a Pagar: 585.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("IIBB", resultado.Tipo);
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(11, resultado.Periodo.Value.Mes);
        Assert.Equal(870000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(45000m, resultado.Conceptos["IIBB_A_FAVOR"]);
        Assert.Equal(585000m, resultado.Conceptos["IIBB_A_PAGAR"]);
    }
}
