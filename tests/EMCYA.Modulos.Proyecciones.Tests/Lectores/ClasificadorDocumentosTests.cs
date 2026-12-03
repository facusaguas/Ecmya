using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using EMCYA.Modulos.Proyecciones.Reglas;

namespace EMCYA.Modulos.Proyecciones.Tests.Lectores;

public class ClasificadorDocumentosTests
{
    private readonly ClasificadorDocumentos _clasificador;

    public ClasificadorDocumentosTests()
    {
        _clasificador = new ClasificadorDocumentos(ReglasProyeccion.Cargar());
    }

    [Fact]
    public void Clasificar_SaludPublicaPorPrefijo_RetornaTipoCorrecto()
    {
        // Arrange
        var nombreArchivo = "sp_2024-05_cultivo.pdf";
        var texto = @"
            DECLARACIÓN JURADA
            Salud Pública
            Cultivo de tabaco
            Total: $ 10.000,00
        ";
        var documento = DocumentoTexto.DesdeTexto(texto);

        // Act
        var tipo = _clasificador.Clasificar(nombreArchivo, documento);

        // Assert
        Assert.Equal("SALUD_PUBLICA", tipo);
    }

    [Fact]
    public void Clasificar_SaludPublicaPorF621_RetornaTipoCorrecto()
    {
        // Arrange
        var nombreArchivo = "f621_mayo_2024.pdf";
        var texto = @"
            DECLARACIÓN JURADA
            Salud Pública
            Formulario F.621
        ";
        var documento = DocumentoTexto.DesdeTexto(texto);

        // Act
        var tipo = _clasificador.Clasificar(nombreArchivo, documento);

        // Assert
        Assert.Equal("SALUD_PUBLICA", tipo);
    }

    [Fact]
    public void Clasificar_SaludPublicaPorContenido_RetornaTipoCorrecto()
    {
        // Arrange
        var nombreArchivo = "declaracion_mayo.pdf";
        var texto = @"
            DECLARACIÓN JURADA MENSUAL
            Salud Pública de Tucumán
            Cultivo de tabaco
            Base imponible: $ 1.000.000,00
        ";
        var documento = DocumentoTexto.DesdeTexto(texto);

        // Act
        var tipo = _clasificador.Clasificar(nombreArchivo, documento);

        // Assert
        Assert.Equal("SALUD_PUBLICA", tipo);
    }

    [Fact]
    public void Clasificar_BancoGalicia_RetornaTipoCorrecto()
    {
        // Arrange
        var nombreArchivo = "galicia_mayo_2024.pdf";
        var texto = @"
            Banco de Galicia
            www.bancogalicia.com
            Resumen de Cuenta
            Saldo anterior: $ 50.000,00
        ";
        var documento = DocumentoTexto.DesdeTexto(texto);

        // Act
        var tipo = _clasificador.Clasificar(nombreArchivo, documento);

        // Assert
        Assert.Equal("BANCO_GALICIA", tipo);
    }

    [Fact]
    public void Clasificar_DocumentoDesconocido_RetornaNull()
    {
        // Arrange
        var nombreArchivo = "documento_aleatorio.pdf";
        var texto = @"
            Este es un documento que no coincide
            con ningún tipo conocido
            No tiene patrones reconocibles
        ";
        var documento = DocumentoTexto.DesdeTexto(texto);

        // Act
        var tipo = _clasificador.Clasificar(nombreArchivo, documento);

        // Assert
        Assert.Null(tipo);
    }

    [Fact]
    public void Clasificar_PrefijoSinPatronesEnContenido_NoClasificaSiRequierePatrones()
    {
        // Arrange  
        // SALUD_PUBLICA requiere patrones ("cultivo", "salud publica") en el contenido
        var nombreArchivo = "sp_documento.pdf";
        var texto = @"
            Este documento tiene el prefijo en el nombre
            pero no tiene los patrones requeridos
            en el contenido
        ";
        var documento = DocumentoTexto.DesdeTexto(texto);

        // Act
        var tipo = _clasificador.Clasificar(nombreArchivo, documento);

        // Assert
        // No debe clasificar porque no cumple con los patrones de contenido requeridos
        Assert.Null(tipo);
    }

    [Fact]
    public void Clasificar_DocumentoVacio_RetornaNull()
    {
        // Arrange
        var nombreArchivo = "documento.pdf";
        var documento = DocumentoTexto.DesdeTexto("");

        // Act
        var tipo = _clasificador.Clasificar(nombreArchivo, documento);

        // Assert
        Assert.Null(tipo);
    }

    [Theory]
    [InlineData("santander_resumen.pdf", "Banco Santander Argentina\nMovimientos en Pesos", "BANCO_SANTANDER")]
    [InlineData("macro_extracto.pdf", "Banco Macro S.A. - Casa Central\nSaldo: $ 10.000", "BANCO_MACRO")]
    [InlineData("nacion_cuenta.pdf", "Banco de la Nación Argentina\nResumen de Cuenta", "BANCO_NACION")]
    public void Clasificar_DiferentesBancos_ClasificaCorrectamente(
        string nombreArchivo, 
        string contenido, 
        string tipoEsperado)
    {
        // Arrange
        var documento = DocumentoTexto.DesdeTexto(contenido);

        // Act
        var tipo = _clasificador.Clasificar(nombreArchivo, documento);

        // Assert
        Assert.Equal(tipoEsperado, tipo);
    }
}
