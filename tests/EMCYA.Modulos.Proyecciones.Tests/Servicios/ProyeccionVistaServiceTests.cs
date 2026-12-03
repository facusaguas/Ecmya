using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Dominio;
using EMCYA.Modulos.Proyecciones.Persistencia;
using EMCYA.Modulos.Proyecciones.Servicios;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Modulos.Proyecciones.Tests.Servicios;

public class ProyeccionVistaServiceTests
{
    private ProyeccionesDbContext CrearContextoEnMemoria()
    {
        var options = new DbContextOptionsBuilder<ProyeccionesDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ProyeccionesDbContext(options);
    }

    [Fact]
    public async Task ObtenerProyeccionAsync_EjercicioNoExiste_RetornaNull()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ProyeccionVistaService(context);

        // Act
        var result = await service.ObtenerProyeccionAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task ObtenerProyeccionAsync_EjercicioSinCeldas_RetornaProyeccionVacia()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ProyeccionVistaService(context);

        var ejercicio = new Ejercicio
        {
            ClientId = 1,
            AnioCierre = 2026,
            MesCierre = 12,
            Nombre = "Proyección 2026 - Test",
            Estado = EstadoEjercicio.Abierto,
            CreadoEn = DateTime.UtcNow
        };

        context.Ejercicios.Add(ejercicio);
        await context.SaveChangesAsync();

        // Act
        var result = await service.ObtenerProyeccionAsync(ejercicio.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(ejercicio.AnioCierre, result.Ejercicio.AnioCierre);
        Assert.Equal(ejercicio.MesCierre, result.Ejercicio.MesCierre);
        Assert.Equal(12, result.Meses.Count); // 12 meses del ejercicio
        Assert.Empty(result.Totales.Where(t => t.Value != 0)); // Todos los totales en 0
    }

    [Fact]
    public async Task ObtenerProyeccionAsync_EjercicioConCeldas_RetornaProyeccionConDatos()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ProyeccionVistaService(context);

        var ejercicio = new Ejercicio
        {
            ClientId = 1,
            AnioCierre = 2026,
            MesCierre = 12,
            Nombre = "Proyección 2026 - Test",
            Estado = EstadoEjercicio.Abierto,
            CreadoEn = DateTime.UtcNow
        };

        context.Ejercicios.Add(ejercicio);
        await context.SaveChangesAsync();

        // Agregar celdas de prueba
        var periodo1 = new DateOnly(2026, 1, 1);
        var periodo2 = new DateOnly(2026, 2, 1);

        var celda1 = new Celda
        {
            EjercicioId = ejercicio.Id,
            Periodo = periodo1,
            Columna = "SP", // Código correcto de Salud Pública
            Importe = 150000m,
            Origen = OrigenCelda.Documento,
            Cuenta = "SP_TOTAL",
            ActualizadoEn = DateTime.UtcNow
        };

        var celda2 = new Celda
        {
            EjercicioId = ejercicio.Id,
            Periodo = periodo2,
            Columna = "SP", // Código correcto de Salud Pública
            Importe = 160000m,
            Origen = OrigenCelda.Documento,
            Cuenta = "SP_TOTAL",
            ActualizadoEn = DateTime.UtcNow
        };

        context.Celdas.AddRange(celda1, celda2);
        await context.SaveChangesAsync();

        // Act
        var result = await service.ObtenerProyeccionAsync(ejercicio.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(12, result.Meses.Count);
        Assert.True(result.Columnas.Count > 0); // Debe haber columnas de las reglas
        Assert.True(result.Totales.ContainsKey("SP"));
        Assert.Equal(310000m, result.Totales["SP"]); // 150000 + 160000

        // Verificar celdas
        Assert.True(result.Celdas.ContainsKey(periodo1));
        Assert.True(result.Celdas[periodo1].ContainsKey("SP"));
        Assert.Equal(150000m, result.Celdas[periodo1]["SP"]!.Importe);
    }

    [Fact]
    public async Task ObtenerProyeccionAsync_CeldasConDocumentos_IncluyeNombreDocumento()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ProyeccionVistaService(context);

        var ejercicio = new Ejercicio
        {
            ClientId = 1,
            AnioCierre = 2026,
            MesCierre = 12,
            Nombre = "Proyección 2026 - Test",
            Estado = EstadoEjercicio.Abierto,
            CreadoEn = DateTime.UtcNow
        };

        context.Ejercicios.Add(ejercicio);
        await context.SaveChangesAsync();

        var documento = new Documento
        {
            ClientId = 1,
            EjercicioId = ejercicio.Id,
            Tipo = "SALUD_PUBLICA",
            Periodo = new DateOnly(2026, 1, 1),
            Sha256 = "abc123",
            NombreOriginal = "salud_publica_2026-01.pdf",
            NombreEstandar = "SALUD_PUBLICA_2026-01.pdf",
            Ruta = "/uploads/test.pdf",
            Bytes = 1000,
            Estado = EstadoDocumento.Cargado,
            SubidoEn = DateTime.UtcNow
        };

        context.Documentos.Add(documento);
        await context.SaveChangesAsync();

        var celda = new Celda
        {
            EjercicioId = ejercicio.Id,
            Periodo = new DateOnly(2026, 1, 1),
            Columna = "SP",
            Importe = 150000m,
            Origen = OrigenCelda.Documento,
            DocumentoId = documento.Id,
            Cuenta = "SP_TOTAL",
            ActualizadoEn = DateTime.UtcNow
        };

        context.Celdas.Add(celda);
        await context.SaveChangesAsync();

        // Act
        var result = await service.ObtenerProyeccionAsync(ejercicio.Id);

        // Assert
        Assert.NotNull(result);
        var celdaDto = result.Celdas[new DateOnly(2026, 1, 1)]["SP"];
        Assert.NotNull(celdaDto);
        Assert.Equal("SALUD_PUBLICA_2026-01.pdf", celdaDto.NombreDocumento);
        Assert.Equal(documento.Id, celdaDto.DocumentoId);
    }

    [Fact]
    public async Task ObtenerProyeccionAsync_EjercicioConMesCierreJunio_GeneraMesesCorrectamente()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ProyeccionVistaService(context);

        var ejercicio = new Ejercicio
        {
            ClientId = 1,
            AnioCierre = 2026,
            MesCierre = 6, // Cierre en junio
            Nombre = "Proyección 2026 - Test",
            Estado = EstadoEjercicio.Abierto,
            CreadoEn = DateTime.UtcNow
        };

        context.Ejercicios.Add(ejercicio);
        await context.SaveChangesAsync();

        // Act
        var result = await service.ObtenerProyeccionAsync(ejercicio.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(12, result.Meses.Count);
        
        // Verificar que empieza en julio del año anterior
        Assert.Equal(7, result.Meses[0].Mes);
        Assert.Equal(2025, result.Meses[0].Anio);
        
        // Verificar que termina en junio del año de cierre
        Assert.Equal(6, result.Meses[11].Mes);
        Assert.Equal(2026, result.Meses[11].Anio);
    }

    [Fact]
    public async Task ObtenerProyeccionAsync_CalculaTotalesPorColumnaCorrectamente()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ProyeccionVistaService(context);

        var ejercicio = new Ejercicio
        {
            ClientId = 1,
            AnioCierre = 2026,
            MesCierre = 12,
            Nombre = "Proyección 2026 - Test",
            Estado = EstadoEjercicio.Abierto,
            CreadoEn = DateTime.UtcNow
        };

        context.Ejercicios.Add(ejercicio);
        await context.SaveChangesAsync();

        // Agregar varias celdas de diferentes columnas
        var celdas = new[]
        {
            new Celda { EjercicioId = ejercicio.Id, Periodo = new DateOnly(2026, 1, 1), Columna = "SP", Importe = 100m, Cuenta = "SP_TOTAL", ActualizadoEn = DateTime.UtcNow },
            new Celda { EjercicioId = ejercicio.Id, Periodo = new DateOnly(2026, 2, 1), Columna = "SP", Importe = 200m, Cuenta = "SP_TOTAL", ActualizadoEn = DateTime.UtcNow },
            new Celda { EjercicioId = ejercicio.Id, Periodo = new DateOnly(2026, 3, 1), Columna = "SP", Importe = 300m, Cuenta = "SP_TOTAL", ActualizadoEn = DateTime.UtcNow },
            new Celda { EjercicioId = ejercicio.Id, Periodo = new DateOnly(2026, 1, 1), Columna = "BRUTO", Importe = 500m, Cuenta = "F931_REM1", ActualizadoEn = DateTime.UtcNow },
            new Celda { EjercicioId = ejercicio.Id, Periodo = new DateOnly(2026, 2, 1), Columna = "BRUTO", Importe = 600m, Cuenta = "F931_REM1", ActualizadoEn = DateTime.UtcNow }
        };

        context.Celdas.AddRange(celdas);
        await context.SaveChangesAsync();

        // Act
        var result = await service.ObtenerProyeccionAsync(ejercicio.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(600m, result.Totales["SP"]); // 100 + 200 + 300
        Assert.Equal(1100m, result.Totales["BRUTO"]); // 500 + 600
    }
}
