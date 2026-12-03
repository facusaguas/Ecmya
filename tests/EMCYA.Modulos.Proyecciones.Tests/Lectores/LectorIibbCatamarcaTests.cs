using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using Xunit;

namespace EMCYA.Modulos.Proyecciones.Tests.Lectores;

public sealed class LectorIibbCatamarcaTests
{
    private readonly LectorIibbCatamarca _lector = new();

    [Fact]
    public void Leer_DocumentoVacio_RetornaResultadoVacio()
    {
        // Arrange
        var doc = DocumentoTexto.DesdeTexto("");

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("IIBB_CAT", resultado.Tipo);
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_ExtraePeriodo()
    {
        // Arrange
        var texto = @"
F.5563 - A.G.R. CATAMARCA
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
    public void Leer_ExtraeImpuestoDeterminado()
    {
        // Arrange
        var texto = @"
F.5563 - CATAMARCA
PERIODO: 06/2024

Total Liquidación del Impuesto: 250.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(250000m, resultado.Conceptos["IIBB_DETERMINADO"]);
    }

    [Fact]
    public void Leer_SaldoAFavor_CuandoTotalEsNegativo()
    {
        // Arrange
        var texto = @"
F.5563 - A.G.R.
PERIODO: 07/2024

Total Liquidación del Impuesto: 300.000,00

Deducciones y Retenciones: 320.000,00

Total Declaración Jurada: (20.000,00)
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(300000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(20000m, resultado.Conceptos["IIBB_A_FAVOR"]);
    }

    [Fact]
    public void Leer_SaldoCero_CuandoTotalEsPositivo()
    {
        // Arrange
        var texto = @"
F.5563
PERIODO: 08/2024

Total Liquidación del Impuesto: 300.000,00

Deducciones: 50.000,00

Total Declaración Jurada: 250.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(300000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(0m, resultado.Conceptos["IIBB_A_FAVOR"]);
    }

    [Fact]
    public void Leer_DocumentoCompleto()
    {
        // Arrange
        var texto = @"
DIRECCIÓN GENERAL DE RENTAS
PROVINCIA DE CATAMARCA

FORMULARIO F.5563
DECLARACIÓN JURADA DE INGRESOS BRUTOS
LEY 5024
PERIODO: 09/2024

DATOS DEL CONTRIBUYENTE
CUIT: 30-12345678-9
Razón Social: EJEMPLO CATAMARCA SRL

LIQUIDACIÓN DEL IMPUESTO

Base Imponible:              5.000.000,00
Alícuota:                    3,0%
Impuesto:                      150.000,00

Adicional Ley 5024:            10.000,00

Total Liquidación del Impuesto:  160.000,00

DEDUCCIONES

Retenciones Sufridas:          25.000,00
Percepciones:                  15.000,00
Pagos a Cuenta:                30.000,00

Total Deducciones:             70.000,00

RESUMEN

Total Liquidación del Impuesto:   160.000,00
(-) Total Deducciones:             70.000,00
(=) Total Declaración Jurada:      90.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("IIBB_CAT", resultado.Tipo);
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(9, resultado.Periodo.Value.Mes);
        Assert.Equal(160000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(0m, resultado.Conceptos["IIBB_A_FAVOR"]); // Positivo = a pagar
    }

    [Fact]
    public void Leer_SaldoAFavorConSignoMenos()
    {
        // Arrange
        var texto = @"
F.5563
PERIODO: 10/2024

Total Liquidación del Impuesto: 100.000,00

Total Declaración Jurada: -15.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(100000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(15000m, resultado.Conceptos["IIBB_A_FAVOR"]);
    }

    [Fact]
    public void Leer_TextoNormalizado()
    {
        // Arrange
        var texto = @"
F.5563
PERIODO: 11/2024

TOTAL LIQUIDACION DEL IMPUESTO: 200.000,00
TOTAL DECLARACION JURADA: 150.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(200000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(0m, resultado.Conceptos["IIBB_A_FAVOR"]);
    }
}
