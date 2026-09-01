using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EMCYA.Web.Controllers;

[Authorize(Roles = "Admin")]
public class ClientsController : Controller
{
    private readonly IClientService _clientService;
    private readonly IArcaAccessService _arcaService;
    private readonly IClientEmailService _emailService;

    public ClientsController(IClientService clientService, IArcaAccessService arcaService, IClientEmailService emailService)
    {
        _clientService = clientService;
        _arcaService   = arcaService;
        _emailService  = emailService;
    }

    public async Task<IActionResult> Index(string? company)
    {
        var clients = await _clientService.GetAllAsync(company);
        ViewBag.CompanyFilter = company;
        return View(clients);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var dto = new ClientFormDto { Provinces = await _clientService.GetProvincesAsync() };
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ClientFormDto dto)
    {
        if (!ModelState.IsValid)
        {
            dto.Provinces = await _clientService.GetProvincesAsync();
            dto.Cities    = dto.ProvinceId.HasValue ? await _clientService.GetCitiesByProvinceAsync(dto.ProvinceId.Value) : [];
            return View(dto);
        }

        var (success, error) = await _clientService.CreateAsync(dto);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error!);
            dto.Provinces = await _clientService.GetProvincesAsync();
            dto.Cities    = dto.ProvinceId.HasValue ? await _clientService.GetCitiesByProvinceAsync(dto.ProvinceId.Value) : [];
            return View(dto);
        }

        TempData["Success"] = "Cliente creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var dto = await _clientService.GetByIdAsync(id);
        if (dto is null) return NotFound();
        
        // Cargar emails del cliente
        dto.ClientEmails = await _emailService.GetByClientAsync(id);
        
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ClientFormDto dto)
    {
        ModelState.Remove(nameof(dto.Password));
        ModelState.Remove(nameof(dto.ConfirmPassword));

        if (!ModelState.IsValid)
        {
            dto.Provinces    = await _clientService.GetProvincesAsync();
            dto.Cities       = dto.ProvinceId.HasValue ? await _clientService.GetCitiesByProvinceAsync(dto.ProvinceId.Value) : [];
            dto.ArcaAccesses = await _arcaService.GetByClientAsync(dto.Id);
            dto.ClientEmails = await _emailService.GetByClientAsync(dto.Id);
            return View(dto);
        }

        var (success, error) = await _clientService.UpdateAsync(dto);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error!);
            dto.Provinces    = await _clientService.GetProvincesAsync();
            dto.Cities       = dto.ProvinceId.HasValue ? await _clientService.GetCitiesByProvinceAsync(dto.ProvinceId.Value) : [];
            dto.ArcaAccesses = await _arcaService.GetByClientAsync(dto.Id);
            dto.ClientEmails = await _emailService.GetByClientAsync(dto.Id);
            return View(dto);
        }

        TempData["Success"] = "Cliente actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _clientService.DeleteAsync(id);
        TempData["Success"] = "Cliente eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    // --- Endpoints JSON para cascada Province → City ---

    [HttpGet]
    public async Task<IActionResult> GetCities(int provinceId)
    {
        var cities = await _clientService.GetCitiesByProvinceAsync(provinceId);
        return Json(cities);
    }

    // --- Endpoints JSON para ABM de ArcaAccess ---

    [HttpGet]
    public async Task<IActionResult> GetArcaAccesses(int clientId)
    {
        var list = await _arcaService.GetByClientAsync(clientId);
        return Json(list);
    }

    [HttpGet]
    public async Task<IActionResult> GetArcaAccess(int id)
    {
        var dto = await _arcaService.GetByIdAsync(id);
        if (dto is null) return NotFound();
        return Json(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateArcaAccess([FromBody] ArcaAccessFormDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));

        var (success, error) = await _arcaService.CreateAsync(dto);
        if (!success) return BadRequest(error);
        return Ok();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateArcaAccess([FromBody] ArcaAccessFormDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));

        var (success, error) = await _arcaService.UpdateAsync(dto);
        if (!success) return BadRequest(error);
        return Ok();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteArcaAccess(int id)
    {
        var (success, error) = await _arcaService.DeleteAsync(id);
        if (!success) return BadRequest(error);
        return Ok();
    }

    // --- Endpoints JSON para ABM de ClientEmail ---

    [HttpGet]
    public async Task<IActionResult> GetClientEmails(int clientId)
    {
        var list = await _emailService.GetByClientAsync(clientId);
        return Json(list);
    }

    [HttpGet]
    public async Task<IActionResult> GetClientEmail(int id)
    {
        var dto = await _emailService.GetByIdAsync(id);
        if (dto is null) return NotFound();
        return Json(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateClientEmail([FromBody] ClientEmailFormDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));

        var (success, error) = await _emailService.CreateAsync(dto);
        if (!success) return BadRequest(error);
        return Ok();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateClientEmail([FromBody] ClientEmailFormDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));

        var (success, error) = await _emailService.UpdateAsync(dto);
        if (!success) return BadRequest(error);
        return Ok();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteClientEmail(int id)
    {
        var (success, error) = await _emailService.DeleteAsync(id);
        if (!success) return BadRequest(error);
        return Ok();
    }
}
