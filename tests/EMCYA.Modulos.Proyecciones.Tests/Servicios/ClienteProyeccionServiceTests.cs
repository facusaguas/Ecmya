using EMCYA.Modulos.Proyecciones.Comun;
using EMCYA.Modulos.Proyecciones.Dominio;
using EMCYA.Modulos.Proyecciones.Persistencia;
using EMCYA.Modulos.Proyecciones.Servicios;
using Microsoft.EntityFrameworkCore;

namespace EMCYA.Modulos.Proyecciones.Tests.Servicios;

public class ClienteProyeccionServiceTests
{
    private ProyeccionesDbContext CrearContextoEnMemoria()
    {
        var options = new DbContextOptionsBuilder<ProyeccionesDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ProyeccionesDbContext(options);
    }

    private async Task<ClienteEmcya> CrearClienteEnContextoAsync(
        ProyeccionesDbContext context,
        string cuit,
        string nombre)
    {
        var cliente = new ClienteEmcya
        {
            Id = new Random().Next(1, 10000),
            Arca = new Cuit(cuit).Valor,
            Company = nombre,
            IsActive = true
        };

        context.Clientes.Add(cliente);
        await context.SaveChangesAsync();
        return cliente;
    }

    [Fact]
    public async Task ObtenerClientePorCuit_ClienteNoExiste_RetornaNull()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);
        var cuit = new Cuit("20-12345678-9");

        // Act
        var cliente = await service.ObtenerClientePorCuitAsync(cuit);

        // Assert
        Assert.Null(cliente);
    }

    [Fact]
    public async Task ObtenerClientePorCuit_ClienteExiste_RetornaCliente()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);
        var cuit = new Cuit("20-12345678-9");
        await CrearClienteEnContextoAsync(context, cuit.Valor, "Test Cliente");

        // Act
        var cliente = await service.ObtenerClientePorCuitAsync(cuit);

        // Assert
        Assert.NotNull(cliente);
        Assert.Equal(cuit.Valor, cliente.Arca);
    }

    [Fact]
    public async Task ObtenerConfiguracion_ClienteNoExiste_RetornaNull()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);

        // Act
        var config = await service.ObtenerConfiguracionAsync(999);

        // Assert
        Assert.Null(config);
    }

    [Fact]
    public async Task ObtenerOCrearConfiguracion_ClienteNoExiste_CreaConfiguracion()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);
        var cliente = await CrearClienteEnContextoAsync(context, "20-12345678-9", "Test Cliente");

        // Act
        var config = await service.ObtenerOCrearConfiguracionAsync(cliente.Id, mesCierre: 12);

        // Assert
        Assert.NotNull(config);
        Assert.Equal(cliente.Id, config.ClientId);
        Assert.Equal(12, config.MesCierre);
        Assert.True((DateTime.UtcNow - config.CreadoEn).TotalSeconds < 5);
    }

    [Fact]
    public async Task ObtenerOCrearConfiguracion_ClienteExiste_RetornaExistente()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);
        var cliente = await CrearClienteEnContextoAsync(context, "20-12345678-9", "Test Cliente");

        var configOriginal = await service.ObtenerOCrearConfiguracionAsync(cliente.Id, mesCierre: 6);

        // Act
        var config = await service.ObtenerOCrearConfiguracionAsync(cliente.Id, mesCierre: 12);

        // Assert
        Assert.Equal(configOriginal.ClientId, config.ClientId);
        Assert.Equal(6, config.MesCierre); // No cambió
    }

    [Fact]
    public async Task ActualizarMesCierre_ClienteExiste_ActualizaMes()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);
        var cliente = await CrearClienteEnContextoAsync(context, "20-12345678-9", "Test");

        await service.ObtenerOCrearConfiguracionAsync(cliente.Id, mesCierre: 12);

        // Act
        await service.ActualizarMesCierreAsync(cliente.Id, 6);

        // Assert
        var config = await service.ObtenerConfiguracionAsync(cliente.Id);
        Assert.NotNull(config);
        Assert.Equal(6, config.MesCierre);
    }

    [Fact]
    public async Task ActualizarMesCierre_MesInvalido_LanzaExcepcion()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);
        var cliente = await CrearClienteEnContextoAsync(context, "20-12345678-9", "Test");

        await service.ObtenerOCrearConfiguracionAsync(cliente.Id);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => service.ActualizarMesCierreAsync(cliente.Id, 13));
    }

    [Fact]
    public async Task CrearEjercicio_EjercicioNuevo_CreaEjercicio()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);
        var cliente = await CrearClienteEnContextoAsync(context, "20-12345678-9", "Test");
        await service.ObtenerOCrearConfiguracionAsync(cliente.Id, mesCierre: 12);

        // Act
        var ejercicio = await service.CrearEjercicioAsync(
            cliente.Id, anioCierre: 2024, mesCierre: 12, nombre: "Ejercicio 2024");

        // Assert
        Assert.NotNull(ejercicio);
        Assert.Equal(2024, ejercicio.AnioCierre);
        Assert.Equal(12, ejercicio.MesCierre);
        Assert.Equal("Ejercicio 2024", ejercicio.Nombre);
        Assert.Equal(EstadoEjercicio.Abierto, ejercicio.Estado);
    }

    [Fact]
    public async Task CrearEjercicio_EjercicioDuplicado_LanzaExcepcion()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);
        var cliente = await CrearClienteEnContextoAsync(context, "20-12345678-9", "Test");
        await service.ObtenerOCrearConfiguracionAsync(cliente.Id, mesCierre: 12);

        await service.CrearEjercicioAsync(cliente.Id, anioCierre: 2024, mesCierre: 12);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CrearEjercicioAsync(cliente.Id, anioCierre: 2024, mesCierre: 12));
    }

    [Fact]
    public async Task CerrarEjercicio_EjercicioAbierto_CierraEjercicio()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);
        var cliente = await CrearClienteEnContextoAsync(context, "20-12345678-9", "Test");
        await service.ObtenerOCrearConfiguracionAsync(cliente.Id, mesCierre: 12);

        var ejercicio = await service.CrearEjercicioAsync(cliente.Id, anioCierre: 2024, mesCierre: 12);

        // Act
        await service.CerrarEjercicioAsync(ejercicio.Id, usuarioEmail: "test@example.com");

        // Assert
        var actualizado = await context.Ejercicios.FindAsync(ejercicio.Id);
        Assert.NotNull(actualizado);
        Assert.Equal(EstadoEjercicio.Cerrado, actualizado.Estado);
        Assert.NotNull(actualizado.CerradoEn);
        Assert.Equal("test@example.com", actualizado.CerradoPor);
    }

    [Fact]
    public async Task ListarClientesActivos_SinClientes_RetornaListaVacia()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);

        // Act
        var clientes = await service.ListarClientesActivosAsync();

        // Assert
        Assert.Empty(clientes);
    }

    [Fact]
    public async Task ListarClientesActivos_ConClientes_RetornaClientes()
    {
        // Arrange
        using var context = CrearContextoEnMemoria();
        var service = new ClienteProyeccionService(context);

        await CrearClienteEnContextoAsync(context, "20-11111111-1", "Cliente A");
        await CrearClienteEnContextoAsync(context, "20-22222222-2", "Cliente B");

        // Act
        var clientes = await service.ListarClientesActivosAsync();

        // Assert
        Assert.Equal(2, clientes.Count);
    }
}
