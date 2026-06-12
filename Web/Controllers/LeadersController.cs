using Application.ViewModels.ElectiveOffice;
using Application.ViewModels.Leader;
using Domain.Interfaces;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Web.Controllers;

[Authorize(Roles = "Leader")]
public class LeadersController : Controller
{
    private readonly IUserRepository _userRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IPoliticalAllianceRepository _politicalAllianceRepository;
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly IElectiveOfficeRepository _electiveOfficeRepository;

    public LeadersController(
        IUserRepository userRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        ICandidateRepository candidateRepository,
        IPoliticalAllianceRepository politicalAllianceRepository,
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        IElectiveOfficeRepository electiveOfficeRepository)
    {
        _userRepository = userRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _candidateRepository = candidateRepository;
        _politicalAllianceRepository = politicalAllianceRepository;
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
        _electiveOfficeRepository = electiveOfficeRepository;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        int userId = GetActiveUserId();
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            return Challenge();
        }

        if (!user.PoliticalPartyId.HasValue)
        {
            ViewBag.ErrorMessage = "Usted no tiene un partido político asignado. Por favor, póngase en contacto con el administrador.";
            return View("NoParty");
        }

        int partyId = user.PoliticalPartyId.Value;
        var party = await _politicalPartyRepository.GetByIdAsync(partyId);
        if (party == null || !party.IsActive)
        {
            ViewBag.ErrorMessage = "El partido político asignado está inactivo o no existe. Por favor, póngase en contacto con el administrador.";
            return View("NoParty");
        }

        // 1. Total candidatos inscritos activos
        var candidates = await _candidateRepository.GetAllAsync();
        int totalCandidates = candidates.Count(c => c.PoliticalPartyId == partyId && c.IsActive);

        // 2. Alianzas activas y pendientes
        var alliances = await _politicalAllianceRepository.GetAllAsync();
        int activeAlliances = alliances.Count(a => a.IsActive && 
                                                   a.Status == AllianceStatus.Accepted && 
                                                   (a.RequestingPartyId == partyId || a.ReceivingPartyId == partyId));
        int pendingAlliances = alliances.Count(a => a.IsActive && 
                                                    a.Status == AllianceStatus.Pending && 
                                                    (a.RequestingPartyId == partyId || a.ReceivingPartyId == partyId));

        // 3. Puestos electivos que no tienen candidatos asignados por su partido
        var offices = await _electiveOfficeRepository.GetAllAsync();
        var activeOffices = offices.Where(o => o.IsActive).ToList();

        var assignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var partyActiveAssignments = assignments
            .Where(a => a.IsActive && a.NominatingPartyId == partyId)
            .Select(a => a.ElectiveOfficeId)
            .ToHashSet();

        var unassignedOffices = activeOffices
            .Where(o => !partyActiveAssignments.Contains(o.Id))
            .Select(o => new ElectiveOfficeViewModel
            {
                Id = o.Id,
                Name = o.Name,
                Description = o.Description,
                IsActive = o.IsActive,
                CreatedAt = o.CreatedAt,
                UpdatedAt = o.UpdatedAt
            })
            .ToList();

        var viewModel = new LeaderDashboardViewModel
        {
            PartyName = party.Name,
            PartyAcronym = party.Acronym,
            PartyLogoUrl = party.LogoUrl,
            TotalCandidates = totalCandidates,
            ActiveAlliances = activeAlliances,
            PendingAlliances = pendingAlliances,
            UnassignedOffices = unassignedOffices
        };

        return View(viewModel);
    }

    private int GetActiveUserId()
    {
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        return claim != null && int.TryParse(claim.Value, out var id) ? id : 0;
    }
}
