using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EMCYA.Web.Controllers;

[Authorize(Roles = "Admin")]
public class CiliController : Controller
{
    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Configuracion()
    {
        return View();
    }

    public IActionResult Procesos()
    {
        return View();
    }

    public IActionResult Informes()
    {
        return View();
    }

    public IActionResult Liquidaciones()
    {
        return View();
    }
}
