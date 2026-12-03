using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using Xunit;

namespace EMCYA.Modulos.Proyecciones.Tests.Lectores;

public sealed class LectorF931Tests
{
    private readonly LectorF931 _lector = new();

    [Fact]
    public void Leer_DocumentoVacio_RetornaResultadoVacio()
    {
        // Arrange
        var doc = DocumentoTexto.DesdeTexto("");

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("F931", resultado.Tipo);
        Assert.Null(resultado.Periodo);
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_ExtraePeriodoFormatoPeriodo()
    {
        // Arrange
        var texto = @"
F.931 - DECLARACIÓN EN LÍNEA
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
    public void Leer_ExtraePeriodoFormatoMesAnio()
    {
        // Arrange
        var texto = @"
F.931 - DECLARACIÓN EN LÍNEA
MES: 06 AÑO: 2024
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(6, resultado.Periodo.Value.Mes);
    }

    [Fact]
    public void Leer_ExtraeRemuneraciones()
    {
        // Arrange
        var texto = @"
F.931 - SUSS
PERIODO: 05/2024

Suma de Rem. 1: $ 500.000,00
Suma de Rem. 9: $ 480.000,00
Suma de Rem. 10: $ 20.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(500000m, resultado.Conceptos["F931_REM1"]);
        Assert.Equal(480000m, resultado.Conceptos["F931_REM9"]);
        Assert.Equal(20000m, resultado.Conceptos["F931_REM10"]);
    }

    [Fact]
    public void Leer_ExtraeAportesConTextoDescriptivo()
    {
        // Arrange
        var texto = @"
F.931 - SUSS
PERIODO: 05/2024

a1 – Total de aportes S.S.: $ 55.000,00
a1 – Total de aportes O.S.: $ 30.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(55000m, resultado.Conceptos["F931_301"]);
        Assert.Equal(30000m, resultado.Conceptos["F931_302"]);
    }

    [Fact]
    public void Leer_ExtraeAportesConCodigo()
    {
        // Arrange
        var texto = @"
F.931 - SUSS
PERIODO: 05/2024

301 - Aportes Seguridad Social $ 55.000,00
302 - Aportes Obra Social $ 30.000,00
935 - Seguro Sepelio UATRE $ 1.500,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(55000m, resultado.Conceptos["F931_301"]);
        Assert.Equal(30000m, resultado.Conceptos["F931_302"]);
        Assert.Equal(1500m, resultado.Conceptos["F931_935"]);
    }

    [Fact]
    public void Leer_ExtraeContribucionesConTextoDescriptivo()
    {
        // Arrange
        var texto = @"
F.931 - SUSS
PERIODO: 05/2024

Subtotal contribuciones S.S.: $ 105.000,00
Subtotal contribuciones O.S.: $ 45.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(105000m, resultado.Conceptos["F931_351"]);
        Assert.Equal(45000m, resultado.Conceptos["F931_352"]);
    }

    [Fact]
    public void Leer_ExtraeContribucionesConCodigo()
    {
        // Arrange
        var texto = @"
F.931 - SUSS
PERIODO: 05/2024

351 - Contribuciones Seguridad Social $ 105.000,00
352 - Contribuciones Obra Social $ 45.000,00
360 - Contribuciones RENATRE $ 2.500,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(105000m, resultado.Conceptos["F931_351"]);
        Assert.Equal(45000m, resultado.Conceptos["F931_352"]);
        Assert.Equal(2500m, resultado.Conceptos["F931_360"]);
    }

    [Fact]
    public void Leer_ExtraeOtrosConceptos()
    {
        // Arrange
        var texto = @"
F.931 - SUSS
PERIODO: 05/2024

312 - L.R.T. (ART) $ 15.000,00
028 - Seguro Colectivo de Vida Obligatorio $ 500,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(15000m, resultado.Conceptos["F931_312"]);
        Assert.Equal(500m, resultado.Conceptos["F931_028"]);
    }

    [Fact]
    public void Leer_ExtraeConceptosNoRemunerativos()
    {
        // Arrange
        var texto = @"
F.931 - SUSS
PERIODO: 05/2024

Conceptos no remunerativos: $ 50.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(50000m, resultado.Conceptos["F931_NO_REM"]);
    }

    [Fact]
    public void Leer_DocumentoCompletoConTodosLosConceptos()
    {
        // Arrange
        var texto = @"
F.931 - DECLARACIÓN EN LÍNEA SUSS
PERIODO: 05/2024

REMUNERACIONES:
Suma de Rem. 1: $ 500.000,00
Suma de Rem. 9: $ 480.000,00
Suma de Rem. 10: $ 20.000,00

APORTES:
301 - Aportes Seguridad Social $ 55.000,00
302 - Aportes Obra Social $ 30.000,00
935 - Seguro Sepelio UATRE $ 1.500,00

CONTRIBUCIONES:
351 - Contribuciones Seguridad Social $ 105.000,00
352 - Contribuciones Obra Social $ 45.000,00
360 - Contribuciones RENATRE $ 2.500,00

OTROS:
312 - L.R.T. (ART) $ 15.000,00
028 - Seguro Colectivo de Vida Obligatorio $ 500,00

Conceptos no remunerativos: $ 50.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("F931", resultado.Tipo);
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(5, resultado.Periodo.Value.Mes);
        
        // Remuneraciones
        Assert.Equal(500000m, resultado.Conceptos["F931_REM1"]);
        Assert.Equal(480000m, resultado.Conceptos["F931_REM9"]);
        Assert.Equal(20000m, resultado.Conceptos["F931_REM10"]);
        
        // Aportes
        Assert.Equal(55000m, resultado.Conceptos["F931_301"]);
        Assert.Equal(30000m, resultado.Conceptos["F931_302"]);
        Assert.Equal(1500m, resultado.Conceptos["F931_935"]);
        
        // Contribuciones
        Assert.Equal(105000m, resultado.Conceptos["F931_351"]);
        Assert.Equal(45000m, resultado.Conceptos["F931_352"]);
        Assert.Equal(2500m, resultado.Conceptos["F931_360"]);
        
        // Otros
        Assert.Equal(15000m, resultado.Conceptos["F931_312"]);
        Assert.Equal(500m, resultado.Conceptos["F931_028"]);
        Assert.Equal(50000m, resultado.Conceptos["F931_NO_REM"]);
    }

    [Fact]
    public void Leer_TextoNormalizadoConPuntos()
    {
        // Arrange
        var texto = @"
F.931 - SUSS
PERIODO: 05/2024

a1 - TOTAL DE APORTES S.S.: $ 55.000,00
";
        var doc = DocumentoTexto.DesdeTexto(texto);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(55000m, resultado.Conceptos["F931_301"]);
    }
}
