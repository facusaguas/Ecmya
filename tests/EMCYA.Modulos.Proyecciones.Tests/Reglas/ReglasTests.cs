using EMCYA.Modulos.Proyecciones.Documentos;
using EMCYA.Modulos.Proyecciones.Lectores;
using EMCYA.Modulos.Proyecciones.Reglas;

namespace EMCYA.Modulos.Proyecciones.Tests.Reglas;

public class ReglasTests
{
    [Fact]
    public void Las_reglas_embebidas_se_cargan()
    {
        var r = ReglasProyeccion.Cargar();
        Assert.Contains(r.Documentos, d => d.Tipo == "SALUD_PUBLICA");
        var sp = Assert.Single(r.ConceptosDe("SALUD_PUBLICA"));
        Assert.Equal("SP_TOTAL", sp.Codigo);
        Assert.Equal("ultimo", sp.Toma);
        var col = r.Columna("SP");
        Assert.Equal("L", col.Destino);
        Assert.Equal("SP_TOTAL", col.Cuenta);
        Assert.Equal(0.025m, r.Parametros["TASA_SP"]);
    }

    [Fact]
    public void Todas_las_cuentas_se_pueden_leer()
    {
        foreach (var c in ReglasProyeccion.Cargar().Columnas)
            Assert.NotEmpty(EvaluadorCuentas.NombresUsados(c.Cuenta));
    }

    [Fact]
    public void Todos_los_patrones_de_renglon_compilan()
    {
        var doc = new DocumentoTexto(["linea de prueba 1,00"]);
        foreach (var c in ReglasProyeccion.Cargar().Conceptos.Where(c => c.Toma is "primero" or "ultimo" or "sumar" || c.Toma.StartsWith("n:")))
            _ = BuscadorConceptos.Buscar(doc, c.Patron, c.Toma);      // una expresión mal escrita tira excepción
    }
}

public class EvaluadorCuentasTests
{
    private static readonly Dictionary<string, decimal> Valores = new()
    {
        ["F931_351"] = 1000.10m, ["F931_352"] = 200.20m, ["F931_360"] = 0m, ["F931_312"] = 30.30m, ["F931_028"] = 4.40m,
        ["TASA_SP"] = 0.025m, ["F931_REM1"] = 12014317.99m,
    };

    [Fact]
    public void Suma_de_conceptos() =>
        Assert.Equal(1235.00m, EvaluadorCuentas.Evaluar("F931_351 + F931_352 + F931_360 + F931_312 + F931_028", Valores));

    [Fact]
    public void Producto_y_parentesis_redondea_a_centavos() =>
        Assert.Equal(300357.95m, EvaluadorCuentas.Evaluar("F931_REM1 * TASA_SP", Valores));

    [Fact]
    public void Resta_y_negativo() =>
        Assert.Equal(-1200.30m, EvaluadorCuentas.Evaluar("-(F931_351 + F931_352)", Valores));

    [Fact]
    public void Nombres_usados() =>
        Assert.Equal(new HashSet<string> { "CPA_EXENTAS", "CPA_EXENTAS_NC", "CPA_NO_CF" },
            EvaluadorCuentas.NombresUsados("CPA_EXENTAS - CPA_EXENTAS_NC + CPA_NO_CF"));

    [Theory]
    [InlineData("__import__('os')")]
    [InlineData("F931_351; F931_352")]
    [InlineData("F931_351 ** 2")]
    [InlineData("(F931_351")]
    public void Rechaza_lo_que_no_es_una_cuenta(string cuenta) =>
        Assert.ThrowsAny<Exception>(() => EvaluadorCuentas.Evaluar(cuenta, Valores));

    [Fact]
    public void Concepto_sin_valor_es_error() =>
        Assert.Throws<KeyNotFoundException>(() => EvaluadorCuentas.Evaluar("NO_EXISTE + 1", Valores));
}

public class BuscadorConceptosTests
{
    private static readonly DocumentoTexto F621 = new(
    [
        "ROJOFA S.A.S.",
        "30-71825983-1 1 de 1",
        "Original 08/09/2026 202608164104",
        "8 2026",
        "552119 servicio de mesa y/o en mostrador ex 10 6.162.198,66 2,50 154.054,97",
        "6.162.198,66 154.054,97",
        "7 2026 0,00",
        "X 154.054,97",
        "CIENTO CINCUENTA Y CUATRO MIL CINCUENTA Y CUATRO CON 97/100.-",
    ]);

    [Fact]
    public void Ultimo_importe_del_renglon_X() =>
        Assert.Equal(154054.97m, BuscadorConceptos.Buscar(F621, @"^\s*x\s", "ultimo").Importe);

    [Fact]
    public void Primero_y_posicion()
    {
        Assert.Equal(6162198.66m, BuscadorConceptos.Buscar(F621, @"^552119", "primero").Importe);
        Assert.Equal(2.50m, BuscadorConceptos.Buscar(F621, @"^552119", "n:2").Importe);
        Assert.False(BuscadorConceptos.Buscar(F621, @"^552119", "n:9").Encontrado);
    }

    [Fact]
    public void Alternativas_con_doble_barra() =>
        Assert.Equal(154054.97m, BuscadorConceptos.Buscar(F621, @"no existe || ^\s*x\s", "ultimo").Importe);

    [Fact]
    public void Importe_en_la_linea_de_abajo()
    {
        var doc = new DocumentoTexto(["Subtotal contribuciones S.S.", "1.234,56"]);
        var h = BuscadorConceptos.Buscar(doc, @"subtotal contribuciones s\.s\.", "primero");
        Assert.Equal(1234.56m, h.Importe);
        Assert.Contains("⏎", h.Origen);
    }

    [Fact]
    public void Sumar_todos_los_renglones()
    {
        var doc = new DocumentoTexto(["actividad 1 100,10", "actividad 2 200,20", "otra 5,00"]);
        Assert.Equal(300.30m, BuscadorConceptos.Buscar(doc, "^actividad", "sumar").Importe);
    }

    [Fact]
    public void Sin_renglon_no_encontrado() =>
        Assert.False(BuscadorConceptos.Buscar(F621, "no existe", "ultimo").Encontrado);

    [Fact]
    public void Formas_no_implementadas_avisan() =>
        Assert.Throws<NotSupportedException>(() => BuscadorConceptos.Buscar(F621, "x", "movimientos"));
}
