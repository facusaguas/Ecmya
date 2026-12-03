using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using Xunit;

namespace EMCYA.Modulos.Proyecciones.Tests.Lectores;

public sealed class LectorLibroIvaTests
{
    private readonly LectorLibroIva _lector = new();

    [Fact]
    public void Leer_DocumentoVacio_RetornaResultadoVacio()
    {
        // Arrange
        var doc = DocumentoTexto.DesdeTexto("");

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("LIBRO_IVA", resultado.Tipo);
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_CsvVentas_AcumulaTodosLosConceptos()
    {
        // Arrange
        var csv = @"Fecha Emisión;Tipo Comprobante;Neto Gravado IVA 2,5%;Neto Gravado IVA 5%;Neto Gravado IVA 10,5%;Neto Gravado IVA 21%;Neto Gravado IVA 27%;Neto Gravado IVA 0%;Importe Exento;Importe No Gravado
01/05/2024;FACTURA A;1.000,00;2.000,00;3.000,00;10.000,00;5.000,00;500,00;800,00;200,00
05/05/2024;FACTURA A;500,00;1.000,00;1.500,00;5.000,00;2.500,00;250,00;400,00;100,00";
        
        var doc = DocumentoTexto.DesdeTexto(csv);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("LIBRO_IVA", resultado.Tipo);
        Assert.Equal(1500m, resultado.Conceptos["VTA_NETO_25"]);
        Assert.Equal(3000m, resultado.Conceptos["VTA_NETO_5"]);
        Assert.Equal(4500m, resultado.Conceptos["VTA_NETO_105"]);
        Assert.Equal(15000m, resultado.Conceptos["VTA_NETO_21"]);
        Assert.Equal(7500m, resultado.Conceptos["VTA_NETO_27"]);
        Assert.Equal(750m, resultado.Conceptos["VTA_NETO_0"]);
        Assert.Equal(1200m, resultado.Conceptos["VTA_EXENTO"]);
        Assert.Equal(300m, resultado.Conceptos["VTA_NO_GRAV"]);
    }

    [Fact]
    public void Leer_CsvCompras_AcumulaTodosLosConceptos()
    {
        // Arrange
        var csv = @"Fecha Comprobante;Tipo Comprobante;Neto Gravado IVA 0%;Neto Gravado IVA 10,5%;Neto Gravado IVA 21%;Neto Gravado IVA 27%
01/05/2024;FACTURA A;100,00;2.000,00;8.000,00;1.000,00
05/05/2024;FACTURA A;50,00;1.000,00;4.000,00;500,00";
        
        var doc = DocumentoTexto.DesdeTexto(csv);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("LIBRO_IVA", resultado.Tipo);
        Assert.Equal(150m, resultado.Conceptos["CPA_NETO_0"]);
        Assert.Equal(3000m, resultado.Conceptos["CPA_NETO_105"]);
        Assert.Equal(12000m, resultado.Conceptos["CPA_NETO_21"]);
        Assert.Equal(1500m, resultado.Conceptos["CPA_NETO_27"]);
    }

    [Fact]
    public void Leer_XmlLibroIva_ExtraeConceptosDeCompras()
    {
        // Arrange
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<libro_iva>
  <iva_compras>
    <informacion_consolidada>
      <total_exento_no_gravado>5000.50</total_exento_no_gravado>
      <total_exento_no_gravado_nc>500.25</total_exento_no_gravado_nc>
      <total_compras_no_fiscal>1200.75</total_compras_no_fiscal>
      <totales_ajustes_segsoc_art91_ley27467>
        <total_computable>3000.00</total_computable>
      </totales_ajustes_segsoc_art91_ley27467>
      <totales_ajustes_segsoc_dto814_2001>
        <total_computable>1500.00</total_computable>
      </totales_ajustes_segsoc_dto814_2001>
    </informacion_consolidada>
  </iva_compras>
</libro_iva>";
        
        var doc = DocumentoTexto.DesdeTexto(xml);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("LIBRO_IVA", resultado.Tipo);
        Assert.Equal(5000.50m, resultado.Conceptos["CPA_EXENTAS"]);
        Assert.Equal(500.25m, resultado.Conceptos["CPA_EXENTAS_NC"]);
        Assert.Equal(1200.75m, resultado.Conceptos["CPA_NO_CF"]);
        Assert.Equal(3000.00m, resultado.Conceptos["CPA_DTO814"]);
        Assert.Equal(1500.00m, resultado.Conceptos["CPA_DTO814_2001"]);
    }

    [Fact]
    public void Leer_CsvVentasConImportesEnCero_NoAgregaConceptos()
    {
        // Arrange
        var csv = @"Fecha Emisión;Tipo Comprobante;Neto Gravado IVA 21%;Neto Gravado IVA 10,5%
01/05/2024;FACTURA A;0,00;0,00";
        
        var doc = DocumentoTexto.DesdeTexto(csv);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(0m, resultado.Conceptos.GetValueOrDefault("VTA_NETO_21"));
        Assert.Equal(0m, resultado.Conceptos.GetValueOrDefault("VTA_NETO_105"));
    }

    [Fact]
    public void Leer_CsvConFormatoDePuntoYComa_ParseaCorrectamente()
    {
        // Arrange
        var csv = @"Fecha Emisión;Tipo Comprobante;Neto Gravado IVA 21%
01/05/2024;FACTURA A;1.234.567,89";
        
        var doc = DocumentoTexto.DesdeTexto(csv);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(1234567.89m, resultado.Conceptos["VTA_NETO_21"]);
    }

    [Fact]
    public void Leer_CsvConSimbololoDollar_ParseaCorrectamente()
    {
        // Arrange
        var csv = @"Fecha Emisión;Tipo Comprobante;Neto Gravado IVA 21%
01/05/2024;FACTURA A;$ 10.000,00";
        
        var doc = DocumentoTexto.DesdeTexto(csv);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(10000m, resultado.Conceptos["VTA_NETO_21"]);
    }

    [Fact]
    public void Leer_XmlConEstructuraIncompleta_NoFalla()
    {
        // Arrange
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<libro_iva>
  <iva_compras>
  </iva_compras>
</libro_iva>";
        
        var doc = DocumentoTexto.DesdeTexto(xml);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("LIBRO_IVA", resultado.Tipo);
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_XmlInvalido_NoFalla()
    {
        // Arrange
        var xml = @"<?xml version=""1.0"" encoding=""UTF-8""?>
<libro_iva>
  <iva_compras";
        
        var doc = DocumentoTexto.DesdeTexto(xml);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal("LIBRO_IVA", resultado.Tipo);
        Assert.Empty(resultado.Conceptos);
    }

    [Fact]
    public void Leer_CsvVentasConLineasVacias_LasIgnora()
    {
        // Arrange
        var csv = @"Fecha Emisión;Tipo Comprobante;Neto Gravado IVA 21%
01/05/2024;FACTURA A;5.000,00

05/05/2024;FACTURA A;3.000,00

";
        
        var doc = DocumentoTexto.DesdeTexto(csv);

        // Act
        var resultado = _lector.Leer(doc);

        // Assert
        Assert.Equal(8000m, resultado.Conceptos["VTA_NETO_21"]);
    }
}
