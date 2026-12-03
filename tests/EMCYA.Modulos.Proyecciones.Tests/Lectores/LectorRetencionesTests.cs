using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using Xunit;

namespace EMCYA.Modulos.Proyecciones.Tests.Lectores;

public sealed class LectorRetencionesTests
{
    private readonly LectorRetenciones _lector = new();

    [Fact]
    public void Leer_DocumentoVacio_RetornaResultadoVacio()
    {
        // Arrange
        var doc = DocumentoTexto.DesdeTexto("");

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("RETENCIONES", resultado.Tipo);
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_ExtraePeriodo_DeLaUltimaFecha()
    {
        // Arrange
        var texto = @"
MIS RETENCIONES

Fecha       CUIT           Certificado    Importe
15/05/2024  30-71234567-8  A12345        5.000,00
20/05/2024  30-78901234-5  B67890        3.000,00
10/06/2024  30-71234567-8  C11111        2.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(6, resultado.Periodo.Value.Mes); // Última fecha: junio
    }

    [Fact]
    public void Leer_SumaTodasLasRetenciones()
    {
        // Arrange
        var texto = @"
MIS RETENCIONES

Fecha       CUIT           Certificado    Importe
15/05/2024  30-71234567-8  A12345        5.000,00
20/05/2024  30-78901234-5  B67890        3.000,00
25/05/2024  30-71234567-8  C11111        2.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(10000m, resultado.Conceptos["RETENCIONES_TOTAL"]);
        Assert.Equal(3m, resultado.Conceptos["RETENCIONES_CANTIDAD"]);
    }

    [Fact]
    public void Leer_DetectaDuplicados_MismoCuitCertificadoImporte()
    {
        // Arrange
        var texto = @"
MIS RETENCIONES

Fecha       CUIT           Certificado    Importe
15/05/2024  30-71234567-8  A12345        5.000,00
20/05/2024  30-71234567-8  A12345        5.000,00
25/05/2024  30-71234567-8  B67890        3.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(8000m, resultado.Conceptos["RETENCIONES_TOTAL"]); // Solo 2 retenciones únicas
        Assert.Equal(2m, resultado.Conceptos["RETENCIONES_CANTIDAD"]);
    }

    [Fact]
    public void Leer_NoDuplicaSiImporteDifiere()
    {
        // Arrange
        var texto = @"
MIS RETENCIONES

Fecha       CUIT           Certificado    Importe
15/05/2024  30-71234567-8  A12345        5.000,00
20/05/2024  30-71234567-8  A12345        6.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(11000m, resultado.Conceptos["RETENCIONES_TOTAL"]); // Ambas son válidas
        Assert.Equal(2m, resultado.Conceptos["RETENCIONES_CANTIDAD"]);
    }

    [Fact]
    public void Leer_CuitSinGuiones()
    {
        // Arrange
        var texto = @"
MIS RETENCIONES

Fecha       CUIT          Certificado    Importe
15/05/2024  30712345678   A12345        5.000,00
20/05/2024  30789012345   B67890        3.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(8000m, resultado.Conceptos["RETENCIONES_TOTAL"]);
        Assert.Equal(2m, resultado.Conceptos["RETENCIONES_CANTIDAD"]);
    }

    [Fact]
    public void Leer_FechaConGuiones()
    {
        // Arrange
        var texto = @"
MIS RETENCIONES

Fecha       CUIT           Certificado    Importe
2024-05-15  30-71234567-8  A12345        5.000,00
2024-06-20  30-78901234-5  B67890        3.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(6, resultado.Periodo.Value.Mes);
        Assert.Equal(8000m, resultado.Conceptos["RETENCIONES_TOTAL"]);
    }

    [Fact]
    public void Leer_DocumentoCompleto()
    {
        // Arrange
        var texto = @"
MIS RETENCIONES Y PERCEPCIONES
PERÍODO: MAYO 2024

Fecha       Tipo        CUIT           Agente                      Certificado    Base Imponible    Alícuota    Importe Retenido
15/05/2024  Retención   30-71234567-8  CLIENTE EJEMPLO SA          CERT-A12345    100.000,00        5%          5.000,00
18/05/2024  Retención   30-78901234-5  OTRO CLIENTE SRL            CERT-B67890    60.000,00         5%          3.000,00
22/05/2024  Retención   30-71234567-8  CLIENTE EJEMPLO SA          CERT-C11111    40.000,00         5%          2.000,00
25/05/2024  Percepción  30-55555555-5  PROVEEDOR ABC               CERT-D22222    80.000,00         3%          2.400,00
28/05/2024  Retención   30-71234567-8  CLIENTE EJEMPLO SA          CERT-A12345    100.000,00        5%          5.000,00

TOTALES:
Total Retenciones: 15.000,00
Total Percepciones: 2.400,00
Total General: 17.400,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("RETENCIONES", resultado.Tipo);
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(5, resultado.Periodo.Value.Mes);
        // 4 retenciones únicas (la última es duplicada)
        Assert.Equal(12400m, resultado.Conceptos["RETENCIONES_TOTAL"]);
        Assert.Equal(4m, resultado.Conceptos["RETENCIONES_CANTIDAD"]);
    }

    [Fact]
    public void Leer_SinRetenciones_NoAgregaConceptos()
    {
        // Arrange
        var texto = @"
MIS RETENCIONES
PERÍODO: MAYO 2024

No hay retenciones para este período.
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_TextoNormalizado()
    {
        // Arrange
        var texto = @"
MIS RETENCIONES

FECHA       CUIT           CERTIFICADO    IMPORTE
15/05/2024  30-71234567-8  A12345        5.000,00
20/05/2024  30-78901234-5  B67890        3.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(8000m, resultado.Conceptos["RETENCIONES_TOTAL"]);
        Assert.Equal(2m, resultado.Conceptos["RETENCIONES_CANTIDAD"]);
    }
}
