using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using Xunit;

namespace EMCYA.Modulos.Proyecciones.Tests.Lectores;

public sealed class LectorIvaDdjjTests
{
    private readonly LectorIvaDdjj _lector = new();

    [Fact]
    public void Leer_DocumentoVacio_RetornaResultadoVacio()
    {
        // Arrange
        var doc = DocumentoTexto.DesdeTexto("");

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("IVA_DDJJ", resultado.Tipo);
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_ExtraePeriodo()
    {
        // Arrange
        var texto = @"
F.2051 - DECLARACIÓN JURADA DE IVA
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
    public void Leer_ExtraeSaldoTecnicoARCA()
    {
        // Arrange
        var texto = @"
F.2051 - IVA
PERIODO: 06/2024

Saldo Técnico a Favor de ARCA: 150.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(150000m, resultado.Conceptos["IVA_SALDO_TECNICO_ARCA"]);
    }

    [Fact]
    public void Leer_ExtraeSaldoImpuestoARCA()
    {
        // Arrange
        var texto = @"
F.2051
PERIODO: 07/2024

Saldo de Impuesto a Favor de AFIP: 200.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(200000m, resultado.Conceptos["IVA_SALDO_TECNICO_ARCA"]);
    }

    [Fact]
    public void Leer_ExtraeSaldoTecnicoContribuyente()
    {
        // Arrange
        var texto = @"
F.2051
PERIODO: 08/2024

Saldo Técnico a Favor del Contribuyente: 50.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(50000m, resultado.Conceptos["IVA_SALDO_TECNICO_CONTRIB"]);
    }

    [Fact]
    public void Leer_ExtraeSaldoLibreDisponibilidad()
    {
        // Arrange
        var texto = @"
F.2051
PERIODO: 09/2024

Saldo de Libre Disponibilidad a Favor del Contribuyente: 75.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(75000m, resultado.Conceptos["IVA_SALDO_LIBRE_DISP"]);
    }

    [Fact]
    public void Leer_ExtraeSaldoImpuestoContribuyente()
    {
        // Arrange
        var texto = @"
F.2051
PERIODO: 10/2024

Saldo de Impuesto a Favor del Contribuyente: 100.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(100000m, resultado.Conceptos["IVA_SALDO_LIBRE_DISP"]);
    }

    [Fact]
    public void Leer_IgnoraSaldosPeriodoAnterior()
    {
        // Arrange
        var texto = @"
F.2051
PERIODO: 11/2024

Saldo Técnico a Favor del Contribuyente del Período Anterior: 50.000,00
Saldo de Libre Disponibilidad a Favor del Contribuyente del Período Anterior: 75.000,00

Saldo Técnico a Favor del Contribuyente: 30.000,00
Saldo de Libre Disponibilidad a Favor del Contribuyente: 45.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(30000m, resultado.Conceptos["IVA_SALDO_TECNICO_CONTRIB"]);
        Assert.Equal(45000m, resultado.Conceptos["IVA_SALDO_LIBRE_DISP"]);
    }

    [Fact]
    public void Leer_DocumentoCompleto()
    {
        // Arrange
        var texto = @"
ADMINISTRACIÓN FEDERAL DE INGRESOS PÚBLICOS
DECLARACIÓN JURADA DE IVA
FORMULARIO F.2051
PERIODO: 12/2024

DATOS DEL CONTRIBUYENTE
CUIT: 30-12345678-9
Razón Social: EJEMPLO SA

LIQUIDACIÓN

Débito Fiscal:                       500.000,00
Crédito Fiscal:                      350.000,00
Saldo Técnico:                       150.000,00

Pagos a Cuenta:                       80.000,00
Libre Disponibilidad Período Anterior: 20.000,00

Saldo de Impuesto a Favor de ARCA:    50.000,00

Saldo de Libre Disponibilidad a Favor del Contribuyente:  30.000,00
Saldo Técnico a Favor del Contribuyente:                  20.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("IVA_DDJJ", resultado.Tipo);
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(12, resultado.Periodo.Value.Mes);
        Assert.Equal(50000m, resultado.Conceptos["IVA_SALDO_TECNICO_ARCA"]);
        Assert.Equal(20000m, resultado.Conceptos["IVA_SALDO_TECNICO_CONTRIB"]);
        Assert.Equal(30000m, resultado.Conceptos["IVA_SALDO_LIBRE_DISP"]);
    }

    [Fact]
    public void Leer_TextoNormalizado()
    {
        // Arrange
        var texto = @"
F.2051
PERIODO: 01/2025

SALDO DE IMPUESTO A FAVOR DE LA AFIP: 100.000,00
SALDO TECNICO A FAVOR DEL CONTRIBUYENTE: 25.000,00
SALDO DE LIBRE DISPONIBILIDAD A FAVOR DEL CONTRIBUYENTE: 50.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(100000m, resultado.Conceptos["IVA_SALDO_TECNICO_ARCA"]);
        Assert.Equal(25000m, resultado.Conceptos["IVA_SALDO_TECNICO_CONTRIB"]);
        Assert.Equal(50000m, resultado.Conceptos["IVA_SALDO_LIBRE_DISP"]);
    }
}
