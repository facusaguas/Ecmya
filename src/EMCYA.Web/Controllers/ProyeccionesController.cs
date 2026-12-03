using EMCYA.Modulos.Proyecciones.Exportacion;
using EMCYA.Modulos.Proyecciones.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EMCYA.Web.Controllers;

[Authorize]
public class ProyeccionesController : Controller
{
    private readonly ClienteProyeccionService _clienteService;
    private readonly ProyeccionVistaService _vistaService;
    private readonly ExportadorProyeccionExcel _exportador;

    public ProyeccionesController(
        ClienteProyeccionService clienteService,
        ProyeccionVistaService vistaService,
        ExportadorProyeccionExcel exportador)
    {
        _clienteService = clienteService;
        _vistaService = vistaService;
        _exportador = exportador;
    }

    /// <summary>
    /// Muestra la lista de clientes con sus proyecciones.
    /// </summary>
    public async Task<IActionResult> Index()
    {
        var clientes = await _clienteService.ListarClientesConProyeccionesAsync();
        return View(clientes);
    }

    /// <summary>
    /// Muestra la proyección del ejercicio en curso para un cliente.
    /// </summary>
    /// <param name="clientId">ID del cliente</param>
    public async Task<IActionResult> Ver(int clientId)
    {
        var cliente = await _clienteService.ObtenerClientePorIdAsync(clientId);
        if (cliente == null)
        {
            return NotFound("Cliente no encontrado");
        }

        var config = await _clienteService.ObtenerConfiguracionAsync(clientId);
        if (config == null)
        {
            return NotFound("El cliente no tiene configuración de proyecciones");
        }

        var ejercicio = await _clienteService.ObtenerEjercicioEnCursoAsync(clientId);
        if (ejercicio == null)
        {
            // No hay ejercicio en curso, mostrar mensaje
            ViewBag.Cliente = cliente;
            ViewBag.Config = config;
            return View("SinEjercicio");
        }

        // Obtener la proyección completa
        var proyeccion = await _vistaService.ObtenerProyeccionAsync(ejercicio.Id);
        if (proyeccion == null)
        {
            return NotFound("No se pudo cargar la proyección");
        }

        ViewBag.Cliente = cliente;
        ViewBag.Config = config;

        return View(proyeccion);
    }

    /// <summary>
    /// Exporta la proyección del ejercicio a Excel.
    /// </summary>
    /// <param name="clientId">ID del cliente</param>
    [HttpGet]
    public async Task<IActionResult> ExportarExcel(int clientId)
    {
        var cliente = await _clienteService.ObtenerClientePorIdAsync(clientId);
        if (cliente == null)
        {
            return NotFound("Cliente no encontrado");
        }

        var ejercicio = await _clienteService.ObtenerEjercicioEnCursoAsync(clientId);
        if (ejercicio == null)
        {
            return NotFound("No hay ejercicio en curso para este cliente");
        }

        var proyeccion = await _vistaService.ObtenerProyeccionAsync(ejercicio.Id);
        if (proyeccion == null)
        {
            return NotFound("No se pudo cargar la proyección");
        }

        // Exportar a Excel
        var stream = _exportador.Exportar(proyeccion, cliente.Company ?? "Cliente");
        
        var nombreArchivo = $"Proyeccion_{proyeccion.Ejercicio.AnioCierre}_{cliente.Company?.Replace(" ", "_") ?? "Cliente"}.xlsx";

        return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", nombreArchivo);
    }
}