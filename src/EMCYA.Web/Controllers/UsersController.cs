using EMCYA.Application.DTOs;
using EMCYA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EMCYA.Web.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService) => _userService = userService;

    public async Task<IActionResult> Index()
    {
        var users = await _userService.GetAllAsync();
        return View(users);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var dto = new UserFormDto { Roles = await _userService.GetRolesAsync() };
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormDto dto)
    {
        if (!ModelState.IsValid)
        {
            dto.Roles = await _userService.GetRolesAsync();
            return View(dto);
        }

        var (success, error) = await _userService.CreateAsync(dto);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error!);
            dto.Roles = await _userService.GetRolesAsync();
            return View(dto);
        }

        TempData["Success"] = "Usuario creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var dto = await _userService.GetByIdAsync(id);
        if (dto is null) return NotFound();
        return View(dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserFormDto dto)
    {
        // Password no es requerida en edición
        ModelState.Remove(nameof(dto.Password));
        ModelState.Remove(nameof(dto.ConfirmPassword));

        if (!ModelState.IsValid)
        {
            dto.Roles = await _userService.GetRolesAsync();
            return View(dto);
        }

        var (success, error) = await _userService.UpdateAsync(dto);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, error!);
            dto.Roles = await _userService.GetRolesAsync();
            return View(dto);
        }

        TempData["Success"] = "Usuario actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _userService.DeleteAsync(id);
        TempData["Success"] = "Usuario eliminado correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
