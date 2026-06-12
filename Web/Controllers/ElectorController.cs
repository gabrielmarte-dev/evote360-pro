using Application.Interfaces;
using Application.ViewModels.Elector;
using Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;

namespace Web.Controllers;

public class ElectorController : Controller
{
    private readonly IElectorService _electorService;
    private readonly IElectionService _electionService;

    public ElectorController(
        IElectorService electorService,
        IElectionService electionService)
    {
        _electorService = electorService;
        _electionService = electionService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        // 1. Redirecciones de seguridad para Admin y Leader
        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Home");
            }
            if (User.IsInRole("Leader"))
            {
                return RedirectToAction("Index", "Leaders");
            }
        }

        // 2. Validar que exista una elección activa
        var elections = await _electionService.GetAllElectionsAsync();
        var activeElection = elections.FirstOrDefault(e => e.Status == ElectionStatus.Active);
        if (activeElection == null)
        {
            return View("NoElection");
        }

        ViewBag.ElectionName = activeElection.Name;
        return View(new VerifyElectorDocumentViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyDocument(VerifyElectorDocumentViewModel model)
    {
        if (User.Identity != null && User.Identity.IsAuthenticated)
        {
            if (User.IsInRole("Admin")) return RedirectToAction("Index", "Home");
            if (User.IsInRole("Leader")) return RedirectToAction("Index", "Leaders");
        }

        var elections = await _electionService.GetAllElectionsAsync();
        var activeElection = elections.FirstOrDefault(e => e.Status == ElectionStatus.Active);
        if (activeElection == null)
        {
            return View("NoElection");
        }

        ViewBag.ElectionName = activeElection.Name;

        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        var result = await _electorService.VerifyElectorDocumentAsync(model.IdentityDocumentNumber);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            return View("Index", model);
        }

        // Guardar ciudadano verificado en la sesión
        HttpContext.Session.SetInt32("ElectorId", result.Value.Id);
        HttpContext.Session.SetString("ElectorName", $"{result.Value.FirstName} {result.Value.LastName}");
        HttpContext.Session.SetString("ElectorEmail", result.Value.Email);
        HttpContext.Session.SetString("ElectorDocument", result.Value.IdentityDocumentNumber);

        HttpContext.Session.Remove("OcrValidated");
        HttpContext.Session.Remove("OtpValidated");

        return RedirectToAction("ValidateIdentity");
    }

    [HttpGet]
    public IActionResult NoElection()
    {
        return View();
    }

    [HttpGet]
    public IActionResult ValidateIdentity()
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        if (!electorId.HasValue)
        {
            return RedirectToAction(nameof(Index));
        }
        return Content("Próximamente: Validación de identidad por foto OCR (T20)");
    }
}
