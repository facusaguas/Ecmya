using EMCYA.Modulos.Proyecciones.Comun;

namespace EMCYA.Modulos.Proyecciones.Tests.Comun;

public class NumeroArTests
{
    [Theory]
    [InlineData("X 154.054,97", new[] { "154.054,97" })]
    [InlineData("552119 servicio ex 10 6.162.198,66 2,50 154.054,97", new[] { "6.162.198,66", "2,50", "154.054,97" })]
    [InlineData("Total Tributo 601,283.65", new[] { "601,283.65" })]                 // formato inglés (DDJJ TEM)
    [InlineData("saldo (1.234,56) y 12.074.482,21-", new[] { "(1.234,56)", "12.074.482,21-" })]
    [InlineData("alicuota 2,50% sin importes 2026", new string[0])]                   // con % no es importe
    [InlineData("codigo 522420 cuenta 4", new string[0])]                              // sin decimales no es importe
    [InlineData("USD0,00", new[] { "0,00" })]
    public void Importes_encuentra_los_mismos_que_el_Python(string texto, string[] esperados)
    {
        Assert.Equal(esperados, NumeroAr.Importes(texto));
    }

    [Theory]
    [InlineData("154.054,97", 154054.97)]
    [InlineData("601,283.65", 601283.65)]
    [InlineData("1234567.89", 1234567.89)]
    [InlineData("(1.234,56)", -1234.56)]
    [InlineData("12.074.482,21-", -12074482.21)]
    [InlineData("-$ 1.234,56", -1234.56)]
    [InlineData("0,00", 0)]
    public void DesdeDocumento_convierte_igual_que_a_numero(string texto, double esperado)
    {
        Assert.Equal((decimal)esperado, NumeroAr.DesdeDocumento(texto));
    }

    [Theory]                                                       // R5.5.2: formatos que acepta un campo de importe
    [InlineData("9875650,50", 9875650.50)]
    [InlineData("9.875.650,50", 9875650.50)]
    [InlineData("9875650.50", 9875650.50)]
    [InlineData("15000000", 15000000)]
    [InlineData("15.000.000", 15000000)]
    [InlineData("652000", 652000)]
    [InlineData("12.790,5", 12790.5)]
    [InlineData("12790.5", 12790.5)]
    public void TryParsearIngresado_acepta_coma_o_punto(string texto, double esperado)
    {
        Assert.True(NumeroAr.TryParsearIngresado(texto, out var v));
        Assert.Equal((decimal)esperado, v);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("1,2,3")]
    [InlineData("9.87.650,50")]
    [InlineData("1,234.56")]
    public void TryParsearIngresado_rechaza_lo_que_no_es_importe(string texto)
    {
        Assert.False(NumeroAr.TryParsearIngresado(texto, out _));
    }

    [Fact]
    public void Formatear_usa_formato_argentino()
    {
        Assert.Equal("1.234.567,89", NumeroAr.Formatear(1234567.89m));
        Assert.Equal("0,00", NumeroAr.Formatear(0m));
        Assert.Equal("-154.054,97", NumeroAr.Formatear(-154054.97m));
    }

    [Theory]
    [InlineData(2.345, 2.35)]
    [InlineData(-2.345, -2.35)]
    [InlineData(2.344, 2.34)]
    public void Redondear_la_mitad_hacia_afuera(double valor, double esperado)
    {
        Assert.Equal((decimal)esperado, NumeroAr.Redondear((decimal)valor));
    }
}
