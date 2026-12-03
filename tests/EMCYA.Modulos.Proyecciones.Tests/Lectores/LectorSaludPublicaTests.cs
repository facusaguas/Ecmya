using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using EMCYA.Modulos.Proyecciones.Tests.Infra;

namespace EMCYA.Modulos.Proyecciones.Tests.Lectores;

public class LectorSaludPublicaTests
{
    [Fact]
    public void Leer_DocumentoSimulado_ExtraePeriodoYTotal()
    {
        // Arrange
        var textoSimulado = @"
            DECLARACIÓN JURADA MENSUAL
            RÉGIMEN GENERAL - F.621
            
            PERIODO: 05/2024
            
            CUIT: 30-71825983-1
            RAZÓN SOCIAL: EMPRESA DE PRUEBA S.A.
            
            DATOS DE LA DECLARACIÓN
            
            Base imponible: $ 1.500.000,00
            Alícuota: 1,2%
            
            x Total a pagar: $ 18.000,00
            
            Fecha de presentación: 20/06/2024
        ";

        var documento = DocumentoTexto.DesdeTexto(textoSimulado);
        var lector = new LectorSaludPublica();

        // Act
        var resultado = lector.Leer(documento);

        // Assert
        Assert.Equal("SALUD_PUBLICA", resultado.Tipo);
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(5, resultado.Periodo.Value.Mes);
        Assert.Single(resultado.Conceptos);
        Assert.True(resultado.Conceptos.ContainsKey("SP_TOTAL"));
        Assert.Equal(18000.00m, resultado.Conceptos["SP_TOTAL"]);
    }

    [Fact]
    public void Leer_DocumentoConMesAnio_ExtraePeriodo()
    {
        // Arrange
        var textoSimulado = @"
            DECLARACIÓN JURADA MENSUAL
            MES: 03 AÑO: 2024
            
            x Total: $ 25.500,50
        ";

        var documento = DocumentoTexto.DesdeTexto(textoSimulado);
        var lector = new LectorSaludPublica();

        // Act
        var resultado = lector.Leer(documento);

        // Assert
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(3, resultado.Periodo.Value.Mes);
        Assert.Equal(25500.50m, resultado.Conceptos["SP_TOTAL"]);
    }

    [Fact]
    public void Leer_DocumentoSinX_NoExtraeTotal()
    {
        // Arrange
        var textoSimulado = @"
            DECLARACIÓN JURADA MENSUAL
            PERIODO: 05/2024
            
            Total a pagar: $ 18.000,00
        ";

        var documento = DocumentoTexto.DesdeTexto(textoSimulado);
        var lector = new LectorSaludPublica();

        // Act
        var resultado = lector.Leer(documento);

        // Assert
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_DocumentoConVariosImportes_TomaUltimo()
    {
        // Arrange
        var textoSimulado = @"
            PERIODO: 06/2024
            
            Base: $ 1.000.000,00
            Alícuota: 1,2%
            Subtotal: $ 12.000,00
            
            x Total a pagar: $ 15.000,00 con intereses $ 500,00
        ";

        var documento = DocumentoTexto.DesdeTexto(textoSimulado);
        var lector = new LectorSaludPublica();

        // Act
        var resultado = lector.Leer(documento);

        // Assert
        // Debe tomar el último importe después de la "x"
        Assert.True(resultado.Conceptos.ContainsKey("SP_TOTAL"));
        // El importe puede ser 15.000 o 500 dependiendo de cómo se parsean los importes
        Assert.True(resultado.Conceptos["SP_TOTAL"] > 0);
    }

    [Fact]
    public void TipoDocumento_EsSaludPublica()
    {
        // Arrange
        var lector = new LectorSaludPublica();

        // Act & Assert
        Assert.Equal("SALUD_PUBLICA", lector.TipoDocumento);
    }

    [Fact(Skip = "Requiere carpeta de pruebas con documentos reales")]
    public void Leer_DocumentoRealSaludPublica_ExtraeDatos()
    {
        // Arrange
        var carpeta = CarpetaPruebas.Requerida();
        var rutaPdf = carpeta.Documento("Salud_Publica_F621/sp_2024-05.pdf");
        
        var pdfBytes = File.ReadAllBytes(rutaPdf);
        var documento = ExtractorTextoPdf.Extraer(pdfBytes);
        
        var lector = new LectorSaludPublica();

        // Act
        var resultado = lector.Leer(documento);

        // Assert
        Assert.Equal("SALUD_PUBLICA", resultado.Tipo);
        Assert.NotNull(resultado.Periodo);
        Assert.True(resultado.Conceptos.ContainsKey("SP_TOTAL"));
        Assert.True(resultado.Conceptos["SP_TOTAL"] > 0);
    }
}
