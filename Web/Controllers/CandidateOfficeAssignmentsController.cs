using Application.Dtos.CandidateOfficeAssignment;
using Application.Interfaces;
using Application.ViewModels.CandidateOfficeAssignment;
using Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Web.Controllers;

[Authorize(Roles = "Leader")]
public class CandidateOfficeAssignmentsController : Controller
{
    private readonly ICandidateOfficeAssignmentService _candidateOfficeAssignmentService;
    private readonly IUserRepository _userRepository;

    public CandidateOfficeAssignmentsController(
        ICandidateOfficeAssignmentService candidateOfficeAssignmentService,
        IUserRepository userRepository)
    {
        _candidateOfficeAssignmentService = candidateOfficeAssignmentService;
        _userRepository = userRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        var dtos = await _candidateOfficeAssignmentService.GetActiveAssignmentsByPartyAsync(partyId.Value);
        var viewModels = dtos.Select(d => new CandidateOfficeAssignmentViewModel
        {
            Id = d.Id,
            NominatingPartyId = d.NominatingPartyId,
            NominatingPartyName = d.NominatingPartyName,
            NominatingPartyAcronym = d.NominatingPartyAcronym,
            CandidateId = d.CandidateId,
            CandidateFullName = d.CandidateFullName,
            CandidatePhotoUrl = d.CandidatePhotoUrl,
            ElectiveOfficeId = d.ElectiveOfficeId,
            ElectiveOfficeName = d.ElectiveOfficeName,
            CandidacyType = d.CandidacyType,
            PoliticalAllianceId = d.PoliticalAllianceId,
            OriginAssignmentId = d.OriginAssignmentId,
            IsActive = d.IsActive,
            AssignedAt = d.AssignedAt,
            RemovedAt = d.RemovedAt
        }).ToList();

        return View(viewModels);
    }

    [HttpGet]
    public async Task<IActionResult> Assign()
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        var model = await _candidateOfficeAssignmentService.GetAssignFormModelAsync(partyId.Value);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(AssignCandidateOfficeViewModel model)
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        if (!ModelState.IsValid)
        {
            var formModel = await _candidateOfficeAssignmentService.GetAssignFormModelAsync(partyId.Value);
            model.AvailableCandidates = formModel.AvailableCandidates;
            model.AvailableOffices = formModel.AvailableOffices;
            return View(model);
        }

        var dto = new AssignCandidateOfficeDto
        {
            CandidateId = model.CandidateId,
            ElectiveOfficeId = model.ElectiveOfficeId
        };

        var result = await _candidateOfficeAssignmentService.AssignCandidateAsync(partyId.Value, dto);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);

            var formModel = await _candidateOfficeAssignmentService.GetAssignFormModelAsync(partyId.Value);
            model.AvailableCandidates = formModel.AvailableCandidates;
            model.AvailableOffices = formModel.AvailableOffices;
            return View(model);
        }

        TempData["SuccessMessage"] = "Candidato asignado correctamente al puesto electivo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int id)
    {
        var partyId = await GetLeaderPartyIdAsync();
        if (!partyId.HasValue)
        {
            TempData["ErrorMessage"] = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return RedirectToAction("Index", "Leaders");
        }

        var result = await _candidateOfficeAssignmentService.RemoveAssignmentAsync(id, partyId.Value);
        if (result.IsFailure)
        {
            TempData["ErrorMessage"] = result.Error;
        }
        else
        {
            TempData["SuccessMessage"] = "Asignación revocada correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<int?> GetLeaderPartyIdAsync()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (claim == null || !int.TryParse(claim.Value, out var userId))
        {
            return null;
        }
        var user = await _userRepository.GetByIdAsync(userId);
        return user?.PoliticalPartyId;
    }
}
