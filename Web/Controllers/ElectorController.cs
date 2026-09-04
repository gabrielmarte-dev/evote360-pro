using Application.Interfaces.Elections;
using Application.Interfaces.IdentityAndAccess;
using Application.Interfaces.Voting;
using Application.ViewModels.Elector;
using Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace Web.Controllers;

public class ElectorController : Controller
{
    private readonly IElectorService _electorService;
    private readonly IElectionService _electionService;
    private readonly IUserRedirectService _redirectService;

    public ElectorController(
        IElectorService electorService,
        IElectionService electionService,
        IUserRedirectService redirectService)
    {
        _electorService = electorService;
        _electionService = electionService;
        _redirectService = redirectService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var (action, controller) = _redirectService.GetRedirectRoute(User);
            return RedirectToAction(action, controller);
        }
        
        var elections = await _electionService.GetAllElectionsAsync();
        var activeElection = elections.FirstOrDefault(e => e.Status == ElectionStatus.Active);
        if (activeElection == null)
        {
            return View("NoElection");
        }
        
        return View(new VerifyElectorDocumentViewModel { ElectionName = activeElection.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyDocument(VerifyElectorDocumentViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            var (action, controller) = _redirectService.GetRedirectRoute(User);
            return RedirectToAction(action, controller);
        }

        var elections = await _electionService.GetAllElectionsAsync();
        var activeElection = elections.FirstOrDefault(e => e.Status == ElectionStatus.Active);
        if (activeElection == null)
        {
            return View("NoElection");
        }

        model.ElectionName = activeElection.Name;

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

        HttpContext.Session.SetInt32("ElectorId", result.Value.Id);
        HttpContext.Session.SetString("ElectorName", $"{result.Value.FirstName} {result.Value.LastName}");
        HttpContext.Session.SetString("ElectorEmail", result.Value.Email);
        HttpContext.Session.SetString("ElectorDocument", result.Value.IdentityDocumentNumber);

        HttpContext.Session.Remove("OcrValidated");
        HttpContext.Session.Remove("OtpValidated");
        HttpContext.Session.Remove("AnonymousBallotId");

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
            ModelState.AddModelError(string.Empty, "Debe subir una imagen de su cédula para validar su identidad.");
            return View();
        }

        var extension = System.IO.Path.GetExtension(documentImage.FileName).ToLower();
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
        if (!allowedExtensions.Contains(extension))
        {
            ModelState.AddModelError(string.Empty, "El archivo seleccionado no tiene un formato de imagen válido.");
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
        var maskedEmail = MaskEmail(email);

        return View(new VerifyOtpViewModel { MaskedEmail = maskedEmail });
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
        model.MaskedEmail = MaskEmail(email);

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

        var ballotResult = await _electorService.StartBallotAsync(electorId.Value);
        if (ballotResult.IsFailure)
        {
            HttpContext.Session.Remove("OtpValidated");
            ModelState.AddModelError(string.Empty, ballotResult.Error);
            return View(model);
        }

        HttpContext.Session.SetString("AnonymousBallotId", ballotResult.Value);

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
        var ballotId = HttpContext.Session.GetString("AnonymousBallotId");

        if (!electorId.HasValue || ocrValidated != "true" || otpValidated != "true" || string.IsNullOrWhiteSpace(ballotId))
        {
            return RedirectToAction(nameof(Index));
        }

        var result = await _electorService.GetAvailableOfficesAsync(electorId.Value, ballotId);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        return View(result.Value);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FinalizeVoting()
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        var otpValidated = HttpContext.Session.GetString("OtpValidated");
        var ballotId = HttpContext.Session.GetString("AnonymousBallotId");

        if (!electorId.HasValue || ocrValidated != "true" || otpValidated != "true" || string.IsNullOrWhiteSpace(ballotId))
        {
            return RedirectToAction(nameof(Index));
        }

        var result = await _electorService.FinalizeVotingAsync(electorId.Value, ballotId);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(ElectiveOffices));
        }

        var electorName = HttpContext.Session.GetString("ElectorName");
        TempData["SuccessElectorName"] = electorName;

        HttpContext.Session.Remove("ElectorId");
        HttpContext.Session.Remove("OcrValidated");
        HttpContext.Session.Remove("OtpValidated");
        HttpContext.Session.Remove("ElectorName");
        HttpContext.Session.Remove("ElectorEmail");
        HttpContext.Session.Remove("ElectorDocument");
        HttpContext.Session.Remove("AnonymousBallotId");
        HttpContext.Session.Clear();

        return RedirectToAction(nameof(VotingSuccess));
    }

    [HttpGet]
    public IActionResult VotingSuccess()
    {
        var successElectorName = TempData["SuccessElectorName"] as string;
        if (string.IsNullOrEmpty(successElectorName))
        {
            return RedirectToAction(nameof(Index));
        }
        
        return View(new VotingSuccessViewModel { ElectorName = successElectorName });
    }

    [HttpGet]
    public async Task<IActionResult> SelectCandidate(int officeId)
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        var otpValidated = HttpContext.Session.GetString("OtpValidated");
        var ballotId = HttpContext.Session.GetString("AnonymousBallotId");

        if (!electorId.HasValue || ocrValidated != "true" || otpValidated != "true" || string.IsNullOrWhiteSpace(ballotId))
        {
            return RedirectToAction(nameof(Index));
        }

        var result = await _electorService.GetOfficeDetailsForVotingAsync(electorId.Value, ballotId, officeId);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
            return RedirectToAction(nameof(ElectiveOffices));
        }

        return View(result.Value);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SelectCandidate(SelectCandidateViewModel model)
    {
        var electorId = HttpContext.Session.GetInt32("ElectorId");
        var ocrValidated = HttpContext.Session.GetString("OcrValidated");
        var otpValidated = HttpContext.Session.GetString("OtpValidated");
        var ballotId = HttpContext.Session.GetString("AnonymousBallotId");

        if (!electorId.HasValue || ocrValidated != "true" || otpValidated != "true" || string.IsNullOrWhiteSpace(ballotId))
        {
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            var detailsResult = await _electorService.GetOfficeDetailsForVotingAsync(electorId.Value, ballotId, model.OfficeId);
            if (detailsResult.IsFailure)
            {
                TempData["ErrorMessage"] = detailsResult.Error;
                return RedirectToAction(nameof(ElectiveOffices));
            }
            return View(detailsResult.Value);
        }

        var result = await _electorService.SaveVoteAsync(electorId.Value, ballotId, model.OfficeId, model.SelectedAssignmentId);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);
            var detailsResult = await _electorService.GetOfficeDetailsForVotingAsync(electorId.Value, ballotId, model.OfficeId);
            if (detailsResult.IsFailure)
            {
                TempData["ErrorMessage"] = detailsResult.Error;
                return RedirectToAction(nameof(ElectiveOffices));
            }
            return View(detailsResult.Value);
        }

        return RedirectToAction(nameof(ElectiveOffices));
    }

    private string MaskEmail(string? email)
    {
        if (string.IsNullOrEmpty(email) || !email.Contains('@'))
        {
            return string.Empty;
        }

        var parts = email.Split('@');
        var local = parts[0];
        var domain = parts[1];
        if (local.Length <= 2)
        {
            return $"{local[0]}*@{domain}";
        }

        return $"{local[0]}{new string('*', local.Length - 2)}{local[^1]}@{domain}";
    }
}
