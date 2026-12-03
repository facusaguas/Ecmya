using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Lectores;
using EMCYA.Modulos.Proyecciones.Motor;
using EMCYA.Modulos.Proyecciones.Reglas;

namespace EMCYA.Modulos.Proyecciones.Tests.Motor;

public class MotorProyeccionTests
{
    private readonly MotorProyeccion _motor;

    public MotorProyeccionTests()
    {
        _motor = new MotorProyeccion(ReglasProyeccion.Cargar());
    }

    [Fact]
    public void Proyectar_SaludPublica_ProyectaAColumnaCorrecta()
    {
        // Arrange
        var lectura = new ResultadoLectura
        {
            Tipo = "SALUD_PUBLICA",
            Periodo = new Periodo(2024, 5),
            Conceptos = new Dictionary<string, decimal>
            {
                ["SP_TOTAL"] = 18000.00m
            }
        };

        // Act
        var resultado = _motor.Proyectar(lectura);

        // Assert
        Assert.NotNull(resultado.Periodo);
        Assert.Equal(2024, resultado.Periodo.Value.Anio);
        Assert.Equal(5, resultado.Periodo.Value.Mes);
        Assert.Single(resultado.Celdas);
        Assert.True(resultado.Celdas.ContainsKey("SP"));
        Assert.Equal(18000.00m, resultado.Celdas["SP"]);
    }

    [Fact]
    public void Proyectar_SinPeriodo_RetornaAviso()
    {
        // Arrange
        var lectura = new ResultadoLectura
        {
            Tipo = "SALUD_PUBLICA",
            Periodo = null,
            Conceptos = new Dictionary<string, decimal>
            {
                ["SP_TOTAL"] = 18000.00m
            }
        };

        // Act
        var resultado = _motor.Proyectar(lectura);

        // Assert
        Assert.Null(resultado.Periodo);
        Assert.Empty(resultado.Celdas);
        Assert.Contains(resultado.Avisos, a => a.Contains("período"));
    }

    [Fact]
    public void Proyectar_ConceptoSinColumna_RetornaAviso()
    {
        // Arrange
        var lectura = new ResultadoLectura
        {
            Tipo = "SALUD_PUBLICA",
            Periodo = new Periodo(2024, 5),
            Conceptos = new Dictionary<string, decimal>
            {
                ["CONCEPTO_INEXISTENTE"] = 1000.00m
            }
        };

        // Act
        var resultado = _motor.Proyectar(lectura);

        // Assert
        Assert.Empty(resultado.Celdas);
        Assert.Contains(resultado.Avisos, a => a.Contains("CONCEPTO_INEXISTENTE") && a.Contains("no está mapeado"));
    }

    [Fact]
    public void Proyectar_VariosConceptos_ProyectaATodas()
    {
        // Arrange
        var lectura = new ResultadoLectura
        {
            Tipo = "MIXED",
            Periodo = new Periodo(2024, 5),
            Conceptos = new Dictionary<string, decimal>
            {
                ["SP_TOTAL"] = 18000.00m,
                // Agregar más conceptos cuando estén implementados
            }
        };

        // Act
        var resultado = _motor.Proyectar(lectura);

        // Assert
        Assert.NotEmpty(resultado.Celdas);
    }

    [Fact]
    public void Proyectar_DocumentoVacio_RetornaSinCeldas()
    {
        // Arrange
        var lectura = new ResultadoLectura
        {
            Tipo = "SALUD_PUBLICA",
            Periodo = new Periodo(2024, 5),
            Conceptos = new Dictionary<string, decimal>()
        };

        // Act
        var resultado = _motor.Proyectar(lectura);

        // Assert
        Assert.Empty(resultado.Celdas);
        Assert.Empty(resultado.Avisos);
    }

    [Fact]
    public void Proyectar_AvisosEnLectura_SePreservanEnResultado()
    {
        // Arrange
        var lectura = new ResultadoLectura
        {
            Tipo = "SALUD_PUBLICA",
            Periodo = new Periodo(2024, 5),
            Conceptos = new Dictionary<string, decimal>
            {
                ["SP_TOTAL"] = 18000.00m
            },
            Avisos = new List<string> { "Aviso de prueba" }
        };

        // Act
        var resultado = _motor.Proyectar(lectura);

        // Assert
        Assert.Contains("Aviso de prueba", resultado.Avisos);
    }
}
