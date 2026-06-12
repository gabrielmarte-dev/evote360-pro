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
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ValidateIdentity(IFormFile documentImage)
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        if (!electorId.HasValue)
        {
            return RedirectToAction(nameof(Index));
        }

        if (documentImage == null || documentImage.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Debe seleccionar la imagen física de su cédula.");
            return View();
        }

        var allowedTypes = new[] { "image/jpeg", "image/png", "image/jpg" };
        if (!allowedTypes.Contains(documentImage.ContentType.ToLower()))
        {
            ModelState.AddModelError(string.Empty, "Solo se admiten archivos de tipo imagen (.png, .jpg, .jpeg).");
            return View();
        }

        byte[] imageBytes;
        using (var memoryStream = new System.IO.MemoryStream())
        {
            await documentImage.CopyToAsync(memoryStream);
            imageBytes = memoryStream.ToArray();
        }

        var result = await _electorService.ValidateOcrAsync(electorId.Value, imageBytes);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            return View();
        }

        HttpContext.Session.SetString("OcrValidated", "true");

        return RedirectToAction("VerifyOtp");
    }

    [HttpGet]
    public IActionResult VerifyOtp()
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        if (!electorId.HasValue || ocrValidated != "true")
        {
            return RedirectToAction(nameof(Index));
        }
        return Content("Próximamente: Envío y verificación de código OTP por email (T21)");
    }
}
