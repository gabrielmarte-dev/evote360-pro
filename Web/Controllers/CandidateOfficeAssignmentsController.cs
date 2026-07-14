using Application.Dtos.CandidateOfficeAssignment;
using Application.ViewModels.CandidateOfficeAssignment;
using Application.Common.Mappings;
using Domain.Interfaces;
using Web.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Interfaces.Candidacies;
using Application.Interfaces.IdentityAndAccess;

namespace Web.Controllers;

[Authorize(Roles = "Leader")]
[RequireAssignedParty]
public class CandidateOfficeAssignmentsController : Controller
{
    private readonly ICandidateOfficeAssignmentService _candidateOfficeAssignmentService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IElectionRepository _electionRepository;

    public CandidateOfficeAssignmentsController(
        ICandidateOfficeAssignmentService candidateOfficeAssignmentService,
        ICurrentUserService currentUserService,
        IElectionRepository electionRepository)
    {
        _candidateOfficeAssignmentService = candidateOfficeAssignmentService;
        _currentUserService = currentUserService;
        _electionRepository = electionRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var dtos = await _candidateOfficeAssignmentService.GetActiveAssignmentsByPartyAsync(partyId);
        var viewModels = dtos.Select(d => d.ToViewModel()).ToList();

        var activeElection = await _electionRepository.GetActiveElectionAsync();
        ViewBag.IsElectionActive = activeElection != null;

        return View(viewModels);
    }

    [HttpGet]
    public async Task<IActionResult> Assign()
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            TempData["ErrorMessage"] = "No se pueden modificar asignaciones de candidatos a puestos mientras exista una elección activa.";
            return RedirectToAction(nameof(Index));
        }

        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var model = await _candidateOfficeAssignmentService.GetAssignFormModelAsync(partyId);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(AssignCandidateOfficeViewModel model)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            TempData["ErrorMessage"] = "No se pueden modificar asignaciones de candidatos a puestos mientras exista una elección activa.";
            return RedirectToAction(nameof(Index));
        }

        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;

        if (!ModelState.IsValid)
        {
            var formModel = await _candidateOfficeAssignmentService.GetAssignFormModelAsync(partyId);
            model.AvailableCandidates = formModel.AvailableCandidates;
            model.AvailableOffices = formModel.AvailableOffices;
            return View(model);
        }

        var dto = new AssignCandidateOfficeDto
        {
            CandidateId = model.CandidateId,
            ElectiveOfficeId = model.ElectiveOfficeId
        };

        var result = await _candidateOfficeAssignmentService.AssignCandidateAsync(partyId, dto);
        if (result.IsFailure)
        {
            ModelState.AddModelError(string.Empty, result.Error);

            var formModel = await _candidateOfficeAssignmentService.GetAssignFormModelAsync(partyId);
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
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection != null)
        {
            TempData["ErrorMessage"] = "No se pueden modificar asignaciones de candidatos a puestos mientras exista una elección activa.";
            return RedirectToAction(nameof(Index));
        }

        var partyId = (await _currentUserService.GetPoliticalPartyIdAsync())!.Value;
        var result = await _candidateOfficeAssignmentService.RemoveAssignmentAsync(id, partyId);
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
}
