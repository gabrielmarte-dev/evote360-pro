using Application.Common;
using Application.Dtos.Citizen;
using Application.Dtos.Elector;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Application.Services;

public class ElectorService : IElectorService
{
    private readonly ICitizenRepository _citizenRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IElectionParticipationRepository _electionParticipationRepository;
    private readonly ITesseractOcrService _tesseractOcrService;
    private readonly IVoterVerificationCodeRepository _voterVerificationCodeRepository;
    private readonly IEmailService _emailService;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IElectiveOfficeRepository _electiveOfficeRepository;
    private readonly IAnonymousBallotRepository _anonymousBallotRepository;
    private readonly IVoteRepository _voteRepository;
    private readonly ICandidateOfficeAssignmentRepository _candidateOfficeAssignmentRepository;
    private readonly ICandidateRepository _candidateRepository;
    private readonly IPoliticalPartyRepository _politicalPartyRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ElectorService(
        ICitizenRepository citizenRepository,
        IElectionRepository electionRepository,
        IElectionParticipationRepository electionParticipationRepository,
        ITesseractOcrService tesseractOcrService,
        IVoterVerificationCodeRepository voterVerificationCodeRepository,
        IEmailService emailService,
        IPasswordHasher passwordHasher,
        IElectiveOfficeRepository electiveOfficeRepository,
        IAnonymousBallotRepository anonymousBallotRepository,
        IVoteRepository voteRepository,
        ICandidateOfficeAssignmentRepository candidateOfficeAssignmentRepository,
        ICandidateRepository candidateRepository,
        IPoliticalPartyRepository politicalPartyRepository,
        IUnitOfWork unitOfWork)
    {
        _citizenRepository = citizenRepository;
        _electionRepository = electionRepository;
        _electionParticipationRepository = electionParticipationRepository;
        _tesseractOcrService = tesseractOcrService;
        _voterVerificationCodeRepository = voterVerificationCodeRepository;
        _emailService = emailService;
        _passwordHasher = passwordHasher;
        _electiveOfficeRepository = electiveOfficeRepository;
        _anonymousBallotRepository = anonymousBallotRepository;
        _voteRepository = voteRepository;
        _candidateOfficeAssignmentRepository = candidateOfficeAssignmentRepository;
        _candidateRepository = candidateRepository;
        _politicalPartyRepository = politicalPartyRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<CitizenDto>> VerifyElectorDocumentAsync(string identityDocumentNumber)
    {
        // 1. Verificar si existe una elección activa en el sistema
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result<CitizenDto>.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        // 2. Buscar ciudadano
        var citizen = await _citizenRepository.GetByIdentDocumentAsync(identityDocumentNumber.Trim());
        if (citizen == null)
        {
            return Result<CitizenDto>.Failure("El número de documento ingresado no pertenece a un ciudadano registrado en el padrón.");
        }

        // 3. Verificar si está activo
        if (!citizen.IsActive)
        {
            return Result<CitizenDto>.Failure("El ciudadano se encuentra inactivo y no puede participar en la votación.");
        }

        // 4. Verificar si ya votó en la elección activa
        var participations = await _electionParticipationRepository.GetAllAsync();
        var participation = participations.FirstOrDefault(p => p.CitizenId == citizen.Id && p.ElectionId == activeElection.Id);

        if (participation != null && participation.VotingCompleted)
        {
            return Result<CitizenDto>.Failure("Usted ya ha completado su votación para este proceso electoral.");
        }

        // 5. Si no existe registro de participación, creamos uno nuevo
        if (participation == null)
        {
            participation = new ElectionParticipation
            {
                CitizenId = citizen.Id,
                ElectionId = activeElection.Id,
                OcrValidated = false,
                CodeValidated = false,
                VotingCompleted = false,
                SummarySent = false,
                StartedAt = DateTime.UtcNow
            };
            await _electionParticipationRepository.AddAsync(participation);
            await _unitOfWork.SaveChangesAsync();
        }

        var dto = new CitizenDto
        {
            Id = citizen.Id,
            FirstName = citizen.FirstName,
            LastName = citizen.LastName,
            Email = citizen.Email,
            IdentityDocumentNumber = citizen.IdentityDocumentNumber,
            IsActive = citizen.IsActive,
            CreatedAt = citizen.CreatedAt,
            UpdatedAt = citizen.UpdatedAt
        };

        return Result<CitizenDto>.Success(dto);
    }

    public async Task<Result> ValidateOcrAsync(int citizenId, byte[] imageBytes)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        var citizen = await _citizenRepository.GetByIdAsync(citizenId);
        if (citizen == null)
        {
            return Result.Failure("El ciudadano no existe.");
        }

        string ocrText;
        try
        {
            ocrText = await _tesseractOcrService.ExtractTextFromImageAsync(imageBytes);
        }
        catch (Exception ex)
        {
            return Result.Failure($"Error al procesar la imagen mediante OCR: {ex.Message}");
        }

        if (string.IsNullOrWhiteSpace(ocrText))
        {
            return Result.Failure("No se pudo extraer ningún texto de la imagen provista.");
        }

        string cleanOcrText = NormalizeText(ocrText);
        string cleanDoc = NormalizeText(citizen.IdentityDocumentNumber);
        string cleanFirstName = NormalizeText(citizen.FirstName);
        string cleanLastName = NormalizeText(citizen.LastName);

        bool docMatched = cleanOcrText.Contains(cleanDoc);
        bool firstNameMatched = cleanOcrText.Contains(cleanFirstName);
        bool lastNameMatched = cleanOcrText.Contains(cleanLastName);

        if (docMatched && firstNameMatched && lastNameMatched)
        {
            var participations = await _electionParticipationRepository.GetAllAsync();
            var participation = participations.FirstOrDefault(p => p.CitizenId == citizenId && p.ElectionId == activeElection.Id);
            if (participation == null)
            {
                return Result.Failure("No se encontró registro de participación iniciado para este ciudadano.");
            }

            participation.OcrValidated = true;
            await _electionParticipationRepository.UpdateAsync(participation.Id, participation);
            await _unitOfWork.SaveChangesAsync();

            return Result.Success();
        }

        double docSimilarity = GetBestSubstringSimilarity(cleanOcrText, cleanDoc);
        double firstNameSimilarity = GetBestSubstringSimilarity(cleanOcrText, cleanFirstName);
        double lastNameSimilarity = GetBestSubstringSimilarity(cleanOcrText, cleanLastName);

        double overallSimilarity = (docSimilarity + firstNameSimilarity + lastNameSimilarity) / 3.0;

        if (overallSimilarity < 80.0)
        {
            return Result.Failure($"La identidad no coincide con los datos del padrón electoral (Similitud: {overallSimilarity:F1}%). Se requiere un mínimo de 80%.");
        }

        var allParts = await _electionParticipationRepository.GetAllAsync();
        var part = allParts.FirstOrDefault(p => p.CitizenId == citizenId && p.ElectionId == activeElection.Id);
        if (part == null)
        {
            return Result.Failure("No se encontró registro de participación iniciado para este ciudadano.");
        }

        part.OcrValidated = true;
        await _electionParticipationRepository.UpdateAsync(part.Id, part);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> SendOtpAsync(int citizenId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        var citizen = await _citizenRepository.GetByIdAsync(citizenId);
        if (citizen == null)
        {
            return Result.Failure("El ciudadano no existe.");
        }

        if (string.IsNullOrWhiteSpace(citizen.Email))
        {
            return Result.Failure("Este ciudadano no tiene un correo electrónico registrado. No es posible continuar con la verificación de identidad.");
        }

        // Generar código numérico de 6 dígitos
        var random = new Random();
        var code = random.Next(100000, 999999).ToString();

        // Hashear el código
        var codeHash = _passwordHasher.HashPassword(code);

        var verificationCode = new VoterVerificationCode
        {
            CitizenId = citizen.Id,
            ElectionId = activeElection.Id,
            CodeHash = codeHash,
            GeneratedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5),
            IsUsed = false
        };

        try
        {
            await _emailService.SendOtpEmailAsync(new Application.Dtos.Email.OtpEmailDto
            {
                Email = citizen.Email,
                Name = $"{citizen.FirstName} {citizen.LastName}",
                Code = code
            });
        }
        catch (Exception)
        {
            return Result.Failure("No fue posible enviar el código de verificación. Intente nuevamente más tarde.");
        }

        await _voterVerificationCodeRepository.AddAsync(verificationCode);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> ValidateOtpAsync(int citizenId, string code)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return Result.Failure("Debe ingresar el código de verificación enviado a su correo electrónico.");
        }

        // Obtener el último código generado para el ciudadano y la elección activa
        var codes = await _voterVerificationCodeRepository.GetAllAsync();
        var latestCode = codes
            .Where(vvc => vvc.CitizenId == citizenId && vvc.ElectionId == activeElection.Id)
            .OrderByDescending(vvc => vvc.GeneratedAt)
            .FirstOrDefault();

        if (latestCode == null)
        {
            return Result.Failure("El código de verificación ingresado no es válido.");
        }

        if (latestCode.IsUsed)
        {
            return Result.Failure("Este código de verificación ya fue utilizado.");
        }

        if (latestCode.ExpiresAt <= DateTime.UtcNow)
        {
            return Result.Failure("El código de verificación ha expirado. Solicite un nuevo código para continuar.");
        }

        // Verificar el código
        if (!_passwordHasher.VerifyPassword(code, latestCode.CodeHash!))
        {
            return Result.Failure("El código de verificación ingresado no es válido.");
        }

        // Marcar como usado
        latestCode.IsUsed = true;
        latestCode.UsedAt = DateTime.UtcNow;
        await _voterVerificationCodeRepository.UpdateAsync(latestCode.Id, latestCode);

        // Actualizar la participación
        var participations = await _electionParticipationRepository.GetAllAsync();
        var participation = participations.FirstOrDefault(p => p.CitizenId == citizenId && p.ElectionId == activeElection.Id);
        if (participation == null)
        {
            return Result.Failure("No se encontró registro de participación iniciado para este ciudadano.");
        }

        participation.CodeValidated = true;
        await _electionParticipationRepository.UpdateAsync(participation.Id, participation);

        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result<List<ElectorOfficeDto>>> GetAvailableOfficesAsync(int citizenId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result<List<ElectorOfficeDto>>.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        // Obtener todos los puestos electivos activos
        var allOffices = await _electiveOfficeRepository.GetAllAsync();
        var activeOffices = allOffices.Where(o => o.IsActive).ToList();

        // Obtener todas las asignaciones activas
        var allAssignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var activeAssignments = allAssignments.Where(a => a.IsActive).ToList();

        // Obtener candidatos y partidos activos para verificar integridad
        var allCandidates = await _candidateRepository.GetAllAsync();
        var activeCandidates = allCandidates.Where(c => c.IsActive).ToDictionary(c => c.Id);

        var allParties = await _politicalPartyRepository.GetAllAsync();
        var activeParties = allParties.Where(p => p.IsActive).ToDictionary(p => p.Id);

        // Generar token hash de la boleta de manera determinística para permitir reanudar
        var tokenHash = GetAnonymousTokenHash(citizenId, activeElection.Id);

        // Buscar o crear la boleta anónima en estado Pendiente
        var ballots = await _anonymousBallotRepository.GetAllAsync();
        var ballot = ballots.FirstOrDefault(b => b.AnonymousTokenHash == tokenHash && b.ElectionId == activeElection.Id);

        if (ballot == null)
        {
            ballot = new AnonymousBallot
            {
                Id = Guid.NewGuid().ToString(),
                ElectionId = activeElection.Id,
                AnonymousTokenHash = tokenHash,
                Status = BallotStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };
            await _anonymousBallotRepository.AddAsync(ballot);
            await _unitOfWork.SaveChangesAsync();
        }

        // Obtener los votos registrados para esta boleta
        var allVotes = await _voteRepository.GetAllAsync();
        var ballotVotes = allVotes.Where(v => v.AnonymousBallotId == ballot.Id).ToList();

        var result = new List<ElectorOfficeDto>();

        foreach (var office in activeOffices)
        {
            // Filtrar asignaciones activas para el puesto electivo actual donde candidato y partido también estén activos
            var officeAssignments = activeAssignments
                .Where(a => a.ElectiveOfficeId == office.Id && 
                            activeCandidates.ContainsKey(a.CandidateId) && 
                            activeParties.ContainsKey(a.NominatingPartyId))
                .ToList();

            var partiesCount = officeAssignments.Select(a => a.NominatingPartyId).Distinct().Count();
            var candidatesCount = officeAssignments.Select(a => a.CandidateId).Distinct().Count();

            // Verificar si el elector ya votó en este puesto
            var hasVoted = ballotVotes.Any(v => v.ElectiveOfficeId == office.Id);

            result.Add(new ElectorOfficeDto
            {
                Id = office.Id,
                Name = office.Name,
                Description = office.Description,
                PartiesCount = partiesCount,
                CandidatesCount = candidatesCount,
                IsVoted = hasVoted
            });
        }

        return Result<List<ElectorOfficeDto>>.Success(result);
    }

    public async Task<Result<ElectorOfficeDetailsDto>> GetOfficeDetailsForVotingAsync(int citizenId, int officeId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result<ElectorOfficeDetailsDto>.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        var office = await _electiveOfficeRepository.GetByIdAsync(officeId);
        if (office == null || !office.IsActive)
        {
            return Result<ElectorOfficeDetailsDto>.Failure("El puesto electivo seleccionado no existe o no se encuentra activo.");
        }

        // Generar token hash de la boleta de manera determinística para permitir reanudar
        var tokenHash = GetAnonymousTokenHash(citizenId, activeElection.Id);

        // Buscar la boleta anónima en estado Pendiente
        var ballots = await _anonymousBallotRepository.GetAllAsync();
        var ballot = ballots.FirstOrDefault(b => b.AnonymousTokenHash == tokenHash && b.ElectionId == activeElection.Id);

        if (ballot == null)
        {
            return Result<ElectorOfficeDetailsDto>.Failure("No se encontró una boleta electoral iniciada para este ciudadano.");
        }

        // Obtener todas las asignaciones activas para este puesto
        var allAssignments = await _candidateOfficeAssignmentRepository.GetAllAsync();
        var officeAssignments = allAssignments.Where(a => a.ElectiveOfficeId == officeId && a.IsActive).ToList();

        // Obtener candidatos y partidos activos
        var allCandidates = await _candidateRepository.GetAllAsync();
        var activeCandidates = allCandidates.Where(c => c.IsActive).ToDictionary(c => c.Id);

        var allParties = await _politicalPartyRepository.GetAllAsync();
        var activeParties = allParties.Where(p => p.IsActive).ToDictionary(p => p.Id);

        // Filtrar y mapear candidatos de la boleta
        var candidatesList = new List<ElectorCandidateDto>();
        foreach (var assignment in officeAssignments)
        {
            if (activeCandidates.TryGetValue(assignment.CandidateId, out var candidate) && 
                activeParties.TryGetValue(assignment.NominatingPartyId, out var party))
            {
                candidatesList.Add(new ElectorCandidateDto
                {
                    AssignmentId = assignment.Id,
                    CandidateId = candidate.Id,
                    CandidateName = $"{candidate.FirstName} {candidate.LastName}",
                    PhotoUrl = candidate.PhotoUrl,
                    PartyId = party.Id,
                    PartyName = party.Name,
                    PartyLogoUrl = party.LogoUrl
                });
            }
        }

        // Buscar si existe un voto previo para este puesto electivo y boleta
        var allVotes = await _voteRepository.GetAllAsync();
        var existingVote = allVotes.FirstOrDefault(v => v.AnonymousBallotId == ballot.Id && v.ElectiveOfficeId == officeId);

        int? selectedAssignmentId = null;
        if (existingVote != null)
        {
            if (existingVote.IsNoneOption)
            {
                selectedAssignmentId = -1;
            }
            else
            {
                // Buscar el ID de asignación correspondiente al candidato y partido del voto
                var matchedAssignment = officeAssignments.FirstOrDefault(a => 
                    a.CandidateId == existingVote.CandidateId && 
                    a.NominatingPartyId == existingVote.PoliticalPartyId);

                if (matchedAssignment != null)
                {
                    selectedAssignmentId = matchedAssignment.Id;
                }
            }
        }

        var detailsDto = new ElectorOfficeDetailsDto
        {
            OfficeId = office.Id,
            OfficeName = office.Name,
            OfficeDescription = office.Description,
            Candidates = candidatesList,
            SelectedAssignmentId = selectedAssignmentId
        };

        return Result<ElectorOfficeDetailsDto>.Success(detailsDto);
    }

    public async Task<Result> SaveVoteAsync(int citizenId, int officeId, int? selectedAssignmentId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        // Validar que el elector no tenga la participación finalizada
        var participations = await _electionParticipationRepository.GetAllAsync();
        var participation = participations.FirstOrDefault(p => p.CitizenId == citizenId && p.ElectionId == activeElection.Id);
        if (participation == null)
        {
            return Result.Failure("No se encontró registro de participación iniciado para este ciudadano.");
        }

        if (participation.VotingCompleted)
        {
            return Result.Failure("Usted ya ha completado su votación para este proceso electoral y no puede modificar sus selecciones.");
        }

        // Generar token hash de la boleta
        var tokenHash = GetAnonymousTokenHash(citizenId, activeElection.Id);

        // Buscar la boleta anónima en estado Pendiente
        var ballots = await _anonymousBallotRepository.GetAllAsync();
        var ballot = ballots.FirstOrDefault(b => b.AnonymousTokenHash == tokenHash && b.ElectionId == activeElection.Id);

        if (ballot == null)
        {
            return Result.Failure("No se encontró una boleta electoral iniciada para este ciudadano.");
        }

        // Buscar si ya existe un voto registrado para este puesto electivo y boleta
        var allVotes = await _voteRepository.GetAllAsync();
        var existingVote = allVotes.FirstOrDefault(v => v.AnonymousBallotId == ballot.Id && v.ElectiveOfficeId == officeId);

        if (selectedAssignmentId == -1) // Opción "Ninguno"
        {
            if (existingVote != null)
            {
                existingVote.CandidateId = null;
                existingVote.PoliticalPartyId = null;
                existingVote.IsNoneOption = true;
                existingVote.SelectedAt = DateTime.UtcNow;
                await _voteRepository.UpdateAsync(existingVote.Id, existingVote);
            }
            else
            {
                var newVote = new Vote
                {
                    AnonymousBallotId = ballot.Id,
                    ElectionId = activeElection.Id,
                    ElectiveOfficeId = officeId,
                    CandidateId = null,
                    PoliticalPartyId = null,
                    IsNoneOption = true,
                    SelectedAt = DateTime.UtcNow
                };
                await _voteRepository.AddAsync(newVote);
            }
        }
        else if (selectedAssignmentId.HasValue) // Opción de un candidato específico
        {
            var assignment = await _candidateOfficeAssignmentRepository.GetByIdAsync(selectedAssignmentId.Value);
            if (assignment == null || !assignment.IsActive || assignment.ElectiveOfficeId != officeId)
            {
                return Result.Failure("La postulación del candidato seleccionado no es válida.");
            }

            if (existingVote != null)
            {
                existingVote.CandidateId = assignment.CandidateId;
                existingVote.PoliticalPartyId = assignment.NominatingPartyId;
                existingVote.IsNoneOption = false;
                existingVote.SelectedAt = DateTime.UtcNow;
                await _voteRepository.UpdateAsync(existingVote.Id, existingVote);
            }
            else
            {
                var newVote = new Vote
                {
                    AnonymousBallotId = ballot.Id,
                    ElectionId = activeElection.Id,
                    ElectiveOfficeId = officeId,
                    CandidateId = assignment.CandidateId,
                    PoliticalPartyId = assignment.NominatingPartyId,
                    IsNoneOption = false,
                    SelectedAt = DateTime.UtcNow
                };
                await _voteRepository.AddAsync(newVote);
            }
        }
        else
        {
            return Result.Failure("Debe seleccionar un candidato antes de votar.");
        }

        await _unitOfWork.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> FinalizeVotingAsync(int citizenId)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result.Failure("No hay ningún proceso electoral activo en este momento.");
        }

        var citizen = await _citizenRepository.GetByIdAsync(citizenId);
        if (citizen == null || !citizen.IsActive)
        {
            return Result.Failure("El ciudadano no existe o se encuentra inactivo.");
        }

        // Obtener participación
        var participations = await _electionParticipationRepository.GetAllAsync();
        var participation = participations.FirstOrDefault(p => p.CitizenId == citizenId && p.ElectionId == activeElection.Id);
        if (participation == null)
        {
            return Result.Failure("No se encontró registro de participación iniciado para este ciudadano.");
        }

        if (participation.VotingCompleted)
        {
            return Result.Failure("Usted ya ha completado su votación para este proceso electoral.");
        }

        // Generar token hash y obtener boleta
        var tokenHash = GetAnonymousTokenHash(citizenId, activeElection.Id);
        var ballots = await _anonymousBallotRepository.GetAllAsync();
        var ballot = ballots.FirstOrDefault(b => b.AnonymousTokenHash == tokenHash && b.ElectionId == activeElection.Id);
        if (ballot == null)
        {
            return Result.Failure("No se encontró una boleta electoral iniciada para este ciudadano.");
        }

        // Obtener todos los puestos electivos activos
        var allOffices = await _electiveOfficeRepository.GetAllAsync();
        var activeOffices = allOffices.Where(o => o.IsActive).ToList();

        // Obtener los votos registrados
        var allVotes = await _voteRepository.GetAllAsync();
        var ballotVotes = allVotes.Where(v => v.AnonymousBallotId == ballot.Id).ToList();

        // Verificar completitud
        var unvotedOffices = activeOffices.Where(o => !ballotVotes.Any(v => v.ElectiveOfficeId == o.Id)).ToList();
        if (unvotedOffices.Any())
        {
            var listText = string.Join(", ", unvotedOffices.Select(o => o.Name));
            return Result.Failure($"Debe completar su selección para los siguientes puestos electivos: {listText}.");
        }

        // Construir el cuerpo del correo de resumen
        var allCandidates = await _candidateRepository.GetAllAsync();
        var activeCandidates = allCandidates.ToDictionary(c => c.Id);

        var allParties = await _politicalPartyRepository.GetAllAsync();
        var activeParties = allParties.ToDictionary(p => p.Id);

        var sb = new StringBuilder();
        sb.AppendLine("Su proceso de votación ha sido completado correctamente.");
        sb.AppendLine();
        sb.AppendLine("Resumen de selección:");
        sb.AppendLine();
        sb.AppendLine($"Elección: {activeElection.Name}");
        sb.AppendLine();

        foreach (var office in activeOffices)
        {
            var vote = ballotVotes.FirstOrDefault(v => v.ElectiveOfficeId == office.Id);
            sb.AppendLine($"Puesto: {office.Name}");
            if (vote == null || vote.IsNoneOption)
            {
                sb.AppendLine("Selección: Ninguno");
            }
            else
            {
                var candidate = activeCandidates.GetValueOrDefault(vote.CandidateId ?? 0);
                var party = activeParties.GetValueOrDefault(vote.PoliticalPartyId ?? 0);

                sb.AppendLine($"Selección: {candidate?.FirstName} {candidate?.LastName}");
                if (party != null)
                {
                    sb.AppendLine($"Partido: {party.Name}");
                }
            }
            sb.AppendLine();
        }

        sb.AppendLine("Gracias por ejercer su derecho al voto.");

        bool emailSent = false;
        try
        {
            await _emailService.SendVotingSummaryEmailAsync(new Application.Dtos.Email.VotingSummaryEmailDto
            {
                Email = citizen.Email,
                Name = $"{citizen.FirstName} {citizen.LastName}",
                SummaryText = sb.ToString()
            });
            emailSent = true;
        }
        catch (Exception)
        {
            // Marcamos como no enviado, pero permitimos guardar el voto en la base de datos
            emailSent = false;
        }

        // Finalizar boleta
        ballot.Status = BallotStatus.Finished;
        ballot.FinalizedAt = DateTime.UtcNow;
        await _anonymousBallotRepository.UpdateAsync(ballot.Id, ballot);

        // Finalizar participación del elector
        participation.VotingCompleted = true;
        participation.CompletedAt = DateTime.UtcNow;
        participation.SummarySent = emailSent;
        await _electionParticipationRepository.UpdateAsync(participation.Id, participation);

        await _unitOfWork.SaveChangesAsync();

        return Result.Success();
    }

    private string GetAnonymousTokenHash(int citizenId, int electionId)
    {
        using var sha256 = SHA256.Create();
        var rawData = $"{citizenId}-{electionId}-eVote360-Secret-Salt-Deterministic-Key";
        var bytes = Encoding.UTF8.GetBytes(rawData);
        var hashBytes = sha256.ComputeHash(bytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    private static string NormalizeText(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        
        var normalized = text.ToLowerInvariant();
        normalized = normalized.Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u").Replace("ñ", "n");
        
        var chars = normalized.Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c)).ToArray();
        return new string(chars).Trim();
    }

    private static double GetBestSubstringSimilarity(string text, string search)
    {
        if (string.IsNullOrEmpty(search)) return 100.0;
        if (string.IsNullOrEmpty(text)) return 0.0;

        if (text.Contains(search)) return 100.0;

        double bestSim = 0.0;
        int len = search.Length;

        for (int i = 0; i <= text.Length - len; i++)
        {
            var sub = text.Substring(i, len);
            double sim = GetSimilarityPercentage(sub, search);
            if (sim > bestSim)
            {
                bestSim = sim;
            }
        }

        return bestSim;
    }

    private static int GetLevenshteinDistance(string source, string target)
    {
        if (string.IsNullOrEmpty(source)) return string.IsNullOrEmpty(target) ? 0 : target.Length;
        if (string.IsNullOrEmpty(target)) return source.Length;

        int[,] distance = new int[source.Length + 1, target.Length + 1];

        for (int i = 0; i <= source.Length; i++) distance[i, 0] = i;
        for (int j = 0; j <= target.Length; j++) distance[0, j] = j;

        for (int i = 1; i <= source.Length; i++)
        {
            for (int j = 1; j <= target.Length; j++)
            {
                int cost = (target[j - 1] == source[i - 1]) ? 0 : 1;
                distance[i, j] = Math.Min(
                    Math.Min(distance[i - 1, j] + 1, distance[i, j - 1] + 1),
                    distance[i - 1, j - 1] + cost);
            }
        }

        return distance[source.Length, target.Length];
    }

    private static double GetSimilarityPercentage(string s1, string s2)
    {
        if (string.IsNullOrEmpty(s1) && string.IsNullOrEmpty(s2)) return 100.0;
        if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2)) return 0.0;

        s1 = s1.ToLowerInvariant().Trim();
        s2 = s2.ToLowerInvariant().Trim();

        int distance = GetLevenshteinDistance(s1, s2);
        int maxLength = Math.Max(s1.Length, s2.Length);

        return (1.0 - (double)distance / maxLength) * 100.0;
    }
}
