using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using Xunit;

namespace EMCYA.Modulos.Proyecciones.Tests.Lectores;

public sealed class LectorTemTests
{
    private readonly LectorTem _lector = new();

    [Fact]
    public void Leer_DocumentoVacio_RetornaResultadoVacio()
    {
        // Arrange
        var doc = DocumentoTexto.DesdeTexto("");

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("TEM", resultado.Tipo);
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_ExtraePeriodo()
    {
        // Arrange
        var texto = @"
TRIBUTO ECONÓMICO MUNICIPAL
PERIODO: 01/2026
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2026, resultado.Periodo.Value.Anio);
        Assert.Equal(1, resultado.Periodo.Value.Mes);
    }

    [Fact]
    public void Leer_ExtraeTotalTributo_FormatoTEM()
    {
        // Arrange
        var texto = @"
TEM - SAN MIGUEL DE TUCUMÁN
PERIODO: 01/2026

Base Imponible: 10.000.000,00
Alícuota: 6%

Total Tributo: 601.283,65
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(601283.65m, resultado.Conceptos["TEM_TOTAL"]);
    }

    [Fact]
    public void Leer_ExtraeMonto_FormatoTHYS()
    {
        // Arrange
        var texto = @"
THYS - YERBA BUENA
PERIODO: 02/2026

RESUMEN

Monto $ 350.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(350000m, resultado.Conceptos["TEM_TOTAL"]);
    }

    [Fact]
    public void Leer_ExtraeRetencionesPercepciones()
    {
        // Arrange
        var texto = @"
TEM
PERIODO: 03/2026

Total Tributo: 500.000,00
Total de Retenciones/Percepciones: 75.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(500000m, resultado.Conceptos["TEM_TOTAL"]);
        Assert.Equal(75000m, resultado.Conceptos["TEM_RET_PERC"]);
    }

    [Fact]
    public void Leer_RetencionesConEspacios()
    {
        // Arrange
        var texto = @"
TEM
PERIODO: 04/2026

Total Tributo: 400.000,00
Total de Retenciones / Percepciones: 50.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(400000m, resultado.Conceptos["TEM_TOTAL"]);
        Assert.Equal(50000m, resultado.Conceptos["TEM_RET_PERC"]);
    }

    [Fact]
    public void Leer_SoloTotalTributo_SinRetenciones()
    {
        // Arrange
        var texto = @"
TEM
PERIODO: 05/2026

Total Tributo: 300.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(300000m, resultado.Conceptos["TEM_TOTAL"]);
        Assert.False(resultado.Conceptos.ContainsKey("TEM_RET_PERC"));
    }

    [Fact]
    public void Leer_DocumentoCompletoTEM()
    {
        // Arrange
        var texto = @"
MUNICIPALIDAD DE SAN MIGUEL DE TUCUMÁN
DIRECCIÓN GENERAL DE RENTAS

DECLARACIÓN JURADA
TRIBUTO ECONÓMICO MUNICIPAL (TEM)
PERIODO: 06/2026

DATOS DEL CONTRIBUYENTE
CUIT: 30-12345678-9
Razón Social: EJEMPLO SA
Domicilio Comercial: Av. Principal 123

LIQUIDACIÓN

Ingresos Brutos del Mes:     8.000.000,00
Alícuota Aplicable:          6,0%
Impuesto Determinado:          480.000,00

Adicionales y Recargos:         20.000,00

Total Tributo:                 500.000,00

DEDUCCIONES

Retenciones Sufridas:           30.000,00
Percepciones:                   10.000,00

Total de Retenciones/Percepciones: 40.000,00

Pagos a Cuenta:                 50.000,00

RESUMEN

Total Tributo:                 500.000,00
(-) Retenciones/Percepciones:   40.000,00
(-) Pagos a Cuenta:             50.000,00
(=) Saldo a Pagar:             410.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("TEM", resultado.Tipo);
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2026, resultado.Periodo.Value.Anio);
        Assert.Equal(6, resultado.Periodo.Value.Mes);
        Assert.Equal(500000m, resultado.Conceptos["TEM_TOTAL"]);
        Assert.Equal(40000m, resultado.Conceptos["TEM_RET_PERC"]);
    }

    [Fact]
    public void Leer_TextoNormalizado()
    {
        // Arrange
        var texto = @"
TEM
PERIODO: 07/2026

TOTAL TRIBUTO: 250.000,00
TOTAL DE RETENCIONES/PERCEPCIONES: 25.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(250000m, resultado.Conceptos["TEM_TOTAL"]);
        Assert.Equal(25000m, resultado.Conceptos["TEM_RET_PERC"]);
    }
}
