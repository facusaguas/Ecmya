using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EMCYA.Web.Controllers;

[Authorize(Roles = "Admin")]
public class SalariosController : Controller
{
    private readonly IClientService _clientService;
    private readonly IReportService _reportService;

    public SalariosController(IClientService clientService, IReportService reportService)
    {
        _clientService = clientService;
        _reportService = reportService;
    }

    // Vista principal de reportes
    public async Task<IActionResult> Reportes()
    {
        ViewData["Title"] = "Reportes de Sueldos";
        ViewData["ActiveMenu"] = "Salarios";
        
        var clients = await _clientService.GetAllAsync();
        return View(clients);
    }

    // Endpoint para obtener reportes por cliente
    [HttpGet]
    public async Task<IActionResult> GetReportesByCliente(int clienteId, int? mes, int? anio, string? tipoReporte)
    {
        var reportes = await _reportService.GetReportsByClientAsync(clienteId, mes, anio, tipoReporte);
        return Json(reportes);
    }

    // Endpoint para obtener detalle de un reporte
    [HttpGet]
    public async Task<IActionResult> GetReporteDetalle(int id)
    {
        var reporte = await _reportService.GetReportByIdAsync(id);
        if (reporte is null) return NotFound();
        return Json(reporte);
    }

    // Endpoint para crear un nuevo reporte
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateReporte([FromForm] ReportFormDto dto, List<IFormFile>? Files)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));

        var (success, error) = await _reportService.CreateAsync(dto);
        if (!success) return BadRequest(error);
        
        // TODO: Procesar archivos cuando se implemente ReportFileService
        // if (Files != null && Files.Count > 0)
        // {
        //     await ProcessFilesAsync(reportId, dto.ClientId, dto.Month, dto.Year, Files);
        // }
        
        return Ok(new { message = "Reporte creado correctamente" });
    }

    // Endpoint para actualizar un reporte
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateReporte([FromForm] ReportFormDto dto, List<IFormFile>? Files)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));

        var (success, error) = await _reportService.UpdateAsync(dto);
        if (!success) return BadRequest(error);
        
        // TODO: Procesar archivos cuando se implemente ReportFileService
        // if (Files != null && Files.Count > 0)
        // {
        //     await ProcessFilesAsync(dto.Id, dto.ClientId, dto.Month, dto.Year, Files);
        // }
        
        return Ok(new { message = "Reporte actualizado correctamente" });
    }

    // Endpoint para eliminar un reporte
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReporte(int id)
    {
        var (success, error) = await _reportService.DeleteAsync(id);
        if (!success) return BadRequest(error);
        
        return Ok();
    }

    // Endpoint para obtener tipos de reporte
    [HttpGet]
    public async Task<IActionResult> GetTiposReporte()
    {
        var tipos = await _reportService.GetReportTypesAsync();
        return Json(tipos);
    }
}
