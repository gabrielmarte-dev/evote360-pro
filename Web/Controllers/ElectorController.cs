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

        // Enviar OTP una vez que la validación OCR fue exitosa
        var otpResult = await _electorService.SendOtpAsync(electorId.Value);
        if (otpResult.IsFailure)
        {
            ModelState.AddModelError(string.Empty, otpResult.Error);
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

        var email = HttpContext.Session.GetString("ElectorEmail");
        var maskedEmail = "";
        if (!string.IsNullOrEmpty(email) && email.Contains('@'))
        {
            var parts = email.Split('@');
            var local = parts[0];
            var domain = parts[1];
            if (local.Length <= 2)
            {
                maskedEmail = $"{local[0]}*@{domain}";
            }
            else
            {
                maskedEmail = $"{local[0]}{new string('*', local.Length - 2)}{local[^1]}@{domain}";
            }
        }
        ViewBag.MaskedEmail = maskedEmail;

        return View(new VerifyOtpViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyOtp(VerifyOtpViewModel model)
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        if (!electorId.HasValue || ocrValidated != "true")
        {
            return RedirectToAction(nameof(Index));
        }

        var email = HttpContext.Session.GetString("ElectorEmail");
        var maskedEmail = "";
        if (!string.IsNullOrEmpty(email) && email.Contains('@'))
        {
            var parts = email.Split('@');
            var local = parts[0];
            var domain = parts[1];
            if (local.Length <= 2)
            {
                maskedEmail = $"{local[0]}*@{domain}";
            }
            else
            {
                maskedEmail = $"{local[0]}{new string('*', local.Length - 2)}{local[^1]}@{domain}";
            }
        }
        ViewBag.MaskedEmail = maskedEmail;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _electorService.ValidateOtpAsync(electorId.Value, model.Code);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            return View(model);
        }

        HttpContext.Session.SetString("OtpValidated", "true");

        return RedirectToAction(nameof(ElectiveOffices));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendOtp()
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        if (!electorId.HasValue || ocrValidated != "true")
        {
            return RedirectToAction(nameof(Index));
        }

        var result = await _electorService.SendOtpAsync(electorId.Value);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Se ha enviado un nuevo código de verificación a su correo electrónico.";
        }

        return RedirectToAction(nameof(VerifyOtp));
    }

    [HttpGet]
    public async Task<IActionResult> ElectiveOffices()
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        var otpValidated = HttpContext.Session.GetString("OtpValidated");

        if (!electorId.HasValue || ocrValidated != "true" || otpValidated != "true")
        {
            return RedirectToAction(nameof(Index));
        }

        var result = await _electorService.GetAvailableOfficesAsync(electorId.Value);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        ViewBag.ElectorName = HttpContext.Session.GetString("ElectorName");
        return View(result.Value);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinalizeVoting()
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        var otpValidated = HttpContext.Session.GetString("OtpValidated");

        if (!electorId.HasValue || ocrValidated != "true" || otpValidated != "true")
        {
            return RedirectToAction(nameof(Index));
        }

        var result = await _electorService.GetAvailableOfficesAsync(electorId.Value);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(ElectiveOffices));
        }

        var unvotedOffices = result.Value.Where(o => !o.IsVoted).ToList();
        if (unvotedOffices.Any())
        {
            var listText = string.Join(", ", unvotedOffices.Select(o => o.Name));
            TempData["ErrorMessage"] = $"Debe completar su selección para los siguientes puestos electivos: {listText}.";
            return RedirectToAction(nameof(ElectiveOffices));
        }

        // Si pasa todas las validaciones de completitud, redirigimos a un placeholder de finalización
        return RedirectToAction(nameof(FinalizeVotingPlaceholder));
    }

    [HttpGet]
    public IActionResult FinalizeVotingPlaceholder()
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        var otpValidated = HttpContext.Session.GetString("OtpValidated");

        if (!electorId.HasValue || ocrValidated != "true" || otpValidated != "true")
        {
            return RedirectToAction(nameof(Index));
        }

        return Content("Próximamente: Registro formal del voto, finalización de participación y envío de correo de resumen (T24 y T25)");
    }

    [HttpGet]
    public async Task<IActionResult> SelectCandidate(int officeId)
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        var otpValidated = HttpContext.Session.GetString("OtpValidated");

        if (!electorId.HasValue || ocrValidated != "true" || otpValidated != "true")
        {
            return RedirectToAction(nameof(Index));
        }

        var result = await _electorService.GetOfficeDetailsForVotingAsync(electorId.Value, officeId);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(ElectiveOffices));
        }

        ViewBag.ElectorName = HttpContext.Session.GetString("ElectorName");
        return View(result.Value);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectCandidate(SelectCandidateViewModel model)
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        var otpValidated = HttpContext.Session.GetString("OtpValidated");

        if (!electorId.HasValue || ocrValidated != "true" || otpValidated != "true")
        {
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            var detailsResult = await _electorService.GetOfficeDetailsForVotingAsync(electorId.Value, model.OfficeId);
            if (detailsResult.IsFailure)
            {
                TempData["ErrorMessage"] = detailsResult.Error;
                return RedirectToAction(nameof(ElectiveOffices));
            }
            ViewBag.ElectorName = HttpContext.Session.GetString("ElectorName");
            return View(detailsResult.Value);
        }

        var result = await _electorService.SaveVoteAsync(electorId.Value, model.OfficeId, model.SelectedAssignmentId);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            var detailsResult = await _electorService.GetOfficeDetailsForVotingAsync(electorId.Value, model.OfficeId);
            if (detailsResult.IsFailure)
            {
                TempData["ErrorMessage"] = detailsResult.Error;
                return RedirectToAction(nameof(ElectiveOffices));
            }
            ViewBag.ElectorName = HttpContext.Session.GetString("ElectorName");
            return View(detailsResult.Value);
        }

        return RedirectToAction(nameof(ElectiveOffices));
    }
}
