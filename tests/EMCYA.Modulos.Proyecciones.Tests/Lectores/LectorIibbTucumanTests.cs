using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using Xunit;

namespace EMCYA.Modulos.Proyecciones.Tests.Lectores;

public sealed class LectorIibbTucumanTests
{
    private readonly LectorIibbTucuman _lector = new();

    [Fact]
    public void Leer_DocumentoVacio_RetornaResultadoVacio()
    {
        // Arrange
        var doc = DocumentoTexto.DesdeTexto("");

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("IIBB_TUC", resultado.Tipo);
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_ExtraePeriodo()
    {
        // Arrange
        var texto = @"
F.611 WEB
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
    public void Leer_ExtraeImpuestoDeterminado_DosColumnas()
    {
        // Arrange
        var texto = @"
F.611 - INGRESOS BRUTOS TUCUMÁN
PERIODO: 06/2024

Actividad: Servicios Agrícolas

Base Imponible       Impuesto
5.000.000,00         125.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(125000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(0m, resultado.Conceptos["IIBB_A_FAVOR"]); // Sin saldo a favor explícito
    }

    [Fact]
    public void Leer_ExtraeImpuestoDeterminado_ConVariasActividades()
    {
        // Arrange
        var texto = @"
F.611 WEB - TUCUMÁN
PERIODO: 07/2024

Actividad 1          3.000.000,00    75.000,00
Actividad 2          2.000.000,00    50.000,00

Totales:
5.000.000,00         125.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(125000m, resultado.Conceptos["IIBB_DETERMINADO"]);
    }

    [Fact]
    public void Leer_ExtraeSaldoAFavor_CuandoEstaPresente()
    {
        // Arrange
        var texto = @"
F.611 - TUCUMÁN
PERIODO: 08/2024

Base Imponible Total:   10.000.000,00
Impuesto Determinado:      250.000,00

10.000.000,00         250.000,00

Deducciones:              50.000,00
Retenciones:              30.000,00
Pagos a Cuenta:           20.000,00

Saldo a Favor del Contribuyente: 15.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(250000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(15000m, resultado.Conceptos["IIBB_A_FAVOR"]);
    }

    [Fact]
    public void Leer_SaldoAFavorEnNegativo_LoIgnora()
    {
        // Arrange
        var texto = @"
F.611
PERIODO: 09/2024

8.000.000,00         200.000,00

A Favor del Contribuyente: 0,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(200000m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(0m, resultado.Conceptos["IIBB_A_FAVOR"]);
    }

    [Fact]
    public void Leer_FormatoConPuntoYComa()
    {
        // Arrange
        var texto = @"
F.611 WEB
PERIODO: 10/2024

12.345.678,90        308.641,97
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(308641.97m, resultado.Conceptos["IIBB_DETERMINADO"]);
    }

    [Fact]
    public void Leer_SinLineaDeTotales_NoExtraConceptos()
    {
        // Arrange
        var texto = @"
F.611
PERIODO: 11/2024

Solo texto sin importes
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_ImporteCero_NoLoToma()
    {
        // Arrange
        var texto = @"
F.611
PERIODO: 12/2024

0,00    0,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_DocumentoCompleto()
    {
        // Arrange
        var texto = @"
DIRECCIÓN GENERAL DE RENTAS
PROVINCIA DE TUCUMÁN

FORMULARIO F.611 WEB
DECLARACIÓN JURADA DE INGRESOS BRUTOS
PERIODO: 01/2026

DATOS DEL CONTRIBUYENTE
CUIT: 30-71234567-8
Razón Social: EJEMPLO SA

DETALLE DE ACTIVIDADES

Actividad: Servicios Agrícolas
Código: 011200
Base Imponible:          8.500.000,00
Alícuota:                2,5%
Impuesto:                  212.500,00

Actividad: Comercialización
Código: 464900
Base Imponible:          3.500.000,00
Alícuota:                3,0%
Impuesto:                  105.000,00

TOTALES
Base Imponible Total:   12.000.000,00
Impuesto Determinado:      317.500,00

12.000.000,00         317.500,00

LIQUIDACIÓN

Impuesto Determinado:                317.500,00
(-) Retenciones y Percepciones:       45.000,00
(-) Pagos a Cuenta:                   30.000,00
(-) Saldo a Favor Período Anterior:   10.000,00
(=) Saldo a Favor del Contribuyente:  12.500,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("IIBB_TUC", resultado.Tipo);
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2026, resultado.Periodo.Value.Anio);
        Assert.Equal(1, resultado.Periodo.Value.Mes);
        Assert.Equal(317500m, resultado.Conceptos["IIBB_DETERMINADO"]);
        Assert.Equal(12500m, resultado.Conceptos["IIBB_A_FAVOR"]);
    }
}
