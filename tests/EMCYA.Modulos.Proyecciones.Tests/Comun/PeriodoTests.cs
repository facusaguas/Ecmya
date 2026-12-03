using EMCYA.Modulos.Proyecciones.Comun;

namespace EMCYA.Modulos.Proyecciones.Tests.Comun;

public class PeriodoTests
{
    [Theory]                                                       // R4.2 y R4.15
    [InlineData(2026, 6, 6, 2026)]
    [InlineData(2026, 7, 6, 2027)]
    [InlineData(2026, 12, 12, 2026)]
    [InlineData(2026, 1, 12, 2026)]
    [InlineData(2025, 9, 8, 2026)]                                 // ROJOFA cierra en agosto
    [InlineData(2026, 8, 8, 2026)]
    public void AnioCierre(int anio, int mes, int mesCierre, int esperado)
    {
        Assert.Equal(esperado, Ejercicios.AnioCierre(new Periodo(anio, mes), mesCierre));
    }

    [Fact]
    public void Meses_del_ejercicio_con_cierre_en_agosto()      // R4.3
    {
        var meses = Ejercicios.MesesDelEjercicio(2026, 8);
        Assert.Equal(12, meses.Count);
        Assert.Equal(new Periodo(2025, 9), meses[0]);
        Assert.Equal(new Periodo(2026, 8), meses[^1]);
    }

    [Fact]
    public void Meses_del_ejercicio_con_cierre_en_diciembre()
    {
        var meses = Ejercicios.MesesDelEjercicio(2026, 12);
        Assert.Equal(new Periodo(2026, 1), meses[0]);
        Assert.Equal(new Periodo(2026, 12), meses[^1]);
        Assert.All(meses, m => Assert.Equal(2026, Ejercicios.AnioCierre(m, 12)));
    }

    [Fact]
    public void Nombre_de_la_proyeccion()                         // R4.4
    {
        Assert.Equal("Proyeccion 2026 - ROJOFA S.A.S.", Ejercicios.NombreProyeccion(2026, " ROJOFA S.A.S. "));
        Assert.Equal("septiembre 2025 a agosto 2026", Ejercicios.TextoEjercicio(2026, 8));
    }

    [Fact]
    public void Parse_y_ToString()
    {
        Assert.True(Periodo.TryParse("2026-08", out var p));
        Assert.Equal(new Periodo(2026, 8), p);
        Assert.Equal("2026-08", p.ToString());
        Assert.False(Periodo.TryParse("2026-13", out _));
        Assert.False(Periodo.TryParse("agosto", out _));
        Assert.Equal(new Periodo(2027, 1), new Periodo(2026, 12).Siguiente());
        Assert.Equal(new Periodo(2025, 12), new Periodo(2026, 1).Anterior());
        Assert.True(new Periodo(2025, 12) < new Periodo(2026, 1));
    }

    [Fact]
    public void Mes_de_cierre_fuera_de_rango()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Ejercicios.AnioCierre(new Periodo(2026, 1), 13));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Periodo(2026, 0));
    }

    [Theory]
    [InlineData("30-71825983-1", "30718259831")]
    [InlineData("30718259831", "30718259831")]
    [InlineData("30-7182598", null)]
    [InlineData(null, null)]
    public void Cuit_normalizado(string? cuit, string? esperado)
    {
        Assert.Equal(esperado, Cuit.Normalizar(cuit));
    }

    [Fact]
    public void Cuit_formateado() => Assert.Equal("30-71825983-1", Cuit.Formatear("30718259831"));

    [Theory]
    [InlineData("Construcción", "construccion")]
    [InlineData("SALUD PÚBLICA", "salud publica")]
    [InlineData("Año", "ano")]
    public void Normalizar_texto(string texto, string esperado) => Assert.Equal(esperado, Texto.Normalizar(texto));

    [Fact]
    public void Normalizar_patron_respeta_los_escapes() =>
        Assert.Equal(@"\D+ año", Texto.NormalizarPatron(@"\D+ AÑO").Replace("ano", "año"));
}
