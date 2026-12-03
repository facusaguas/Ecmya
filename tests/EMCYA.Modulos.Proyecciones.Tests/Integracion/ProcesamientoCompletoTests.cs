using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using EMCYA.Modulos.Proyecciones.Motor;
using EMCYA.Modulos.Proyecciones.Reglas;
using EMCYA.Modulos.Proyecciones.Servicios;
using EMCYA.Modulos.Proyecciones.Tests.Infra;

namespace EMCYA.Modulos.Proyecciones.Tests.Integracion;

public class ProcesamientoCompletoTests
{
    private readonly ReglasProyeccion _reglas;
    private readonly ClasificadorDocumentos _clasificador;
    private readonly LectorSaludPublica _lector;
    private readonly MotorProyeccion _motor;

    public ProcesamientoCompletoTests()
    {
        _reglas = ReglasProyeccion.Cargar();
        _clasificador = new ClasificadorDocumentos(_reglas);
        _lector = new LectorSaludPublica();
        _motor = new MotorProyeccion(_reglas);
    }

    [Fact]
    public void Flujo_Completo_SaludPublica_ClasificaLeeProyecta()
    {
        // Arrange
        var nombreArchivo = "sp_2024-05.pdf";
        var textoSaludPublica = @"
            DECLARACIÓN JURADA MENSUAL
            RÉGIMEN GENERAL - F.621
            
            PERIODO: 05/2024
            
            CUIT: 30-71825983-1
            RAZÓN SOCIAL: EMPRESA DE PRUEBA S.A.
            
            Salud Pública de Tucumán
            Cultivo de tabaco
            
            Base imponible: $ 1.500.000,00
            Alícuota: 1,2%
            
            x Total a pagar: $ 18.000,00
        ";

        var documento = DocumentoTexto.DesdeTexto(textoSaludPublica);

        // Act - Paso 1: Clasificar
        var tipoDocumento = _clasificador.Clasificar(nombreArchivo, documento);

        // Assert - Clasificación
        Assert.Equal("SALUD_PUBLICA", tipoDocumento);

        // Act - Paso 2: Leer conceptos
        var lectura = _lector.Leer(documento);

        // Assert - Lectura
        Assert.Equal("SALUD_PUBLICA", lectura.Tipo);
        Assert.NotNull(lectura.Periodo);
        Assert.Equal(2024, lectura.Periodo.Value.Anio);
        Assert.Equal(5, lectura.Periodo.Value.Mes);
        Assert.Single(lectura.Conceptos);
        Assert.True(lectura.Conceptos.ContainsKey("SP_TOTAL"));
        Assert.Equal(18000.00m, lectura.Conceptos["SP_TOTAL"]);

        // Act - Paso 3: Proyectar
        var proyeccion = _motor.Proyectar(lectura);

        // Assert - Proyección
        Assert.NotNull(proyeccion.Periodo);
        Assert.Equal(2024, proyeccion.Periodo.Value.Anio);
        Assert.Equal(5, proyeccion.Periodo.Value.Mes);
        Assert.Single(proyeccion.Celdas);
        Assert.True(proyeccion.Celdas.ContainsKey("SP"));
        Assert.Equal(18000.00m, proyeccion.Celdas["SP"]);
    }

    [Fact]
    public void Flujo_DocumentoDesconocido_NoSeClasifica()
    {
        // Arrange
        var nombreArchivo = "documento.pdf";
        var textoAleatorio = "Este es un documento que no se puede clasificar";
        var documento = DocumentoTexto.DesdeTexto(textoAleatorio);

        // Act
        var tipoDocumento = _clasificador.Clasificar(nombreArchivo, documento);

        // Assert
        Assert.Null(tipoDocumento);
    }

    [Fact]
    public void Flujo_DocumentoSinPeriodo_ProyeccionSinCeldas()
    {
        // Arrange
        var textoSinPeriodo = @"
            Salud Pública
            Cultivo
            x Total: $ 10.000,00
        ";
        var documento = DocumentoTexto.DesdeTexto(textoSinPeriodo);

        // Act
        var lectura = _lector.Leer(documento);
        var proyeccion = _motor.Proyectar(lectura);

        // Assert
        Assert.Null(lectura.Periodo);
        Assert.Empty(proyeccion.Celdas);
        Assert.Contains(proyeccion.Avisos, a => a.Contains("período"));
    }

    [Fact(Skip = "Requiere carpeta de pruebas con documentos reales")]
    public void Flujo_DocumentoRealSaludPublica_ProcesamientoExitoso()
    {
        // Arrange
        var carpeta = CarpetaPruebas.Requerida();
        var rutaPdf = carpeta.Documento("Salud_Publica_F621/sp_2024-05.pdf");
        var pdfBytes = File.ReadAllBytes(rutaPdf);
        var documento = ExtractorTextoPdf.Extraer(pdfBytes);

        // Act - Clasificar, leer y proyectar
        var tipoDocumento = _clasificador.Clasificar(Path.GetFileName(rutaPdf), documento);
        var lectura = _lector.Leer(documento);
        var proyeccion = _motor.Proyectar(lectura);

        // Assert
        Assert.Equal("SALUD_PUBLICA", tipoDocumento);
        Assert.NotNull(lectura.Periodo);
        Assert.NotEmpty(lectura.Conceptos);
        Assert.NotEmpty(proyeccion.Celdas);
        Assert.True(proyeccion.Celdas.ContainsKey("SP"));
        Assert.True(proyeccion.Celdas["SP"] > 0);
    }
}
