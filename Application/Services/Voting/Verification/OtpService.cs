using Application.Dtos.Email;
using Application.Interfaces.Communications;
using Application.Interfaces.IdentityAndAccess;
using Application.Interfaces.Voting.Verification;
using Domain.Entities;
using Domain.Interfaces;

namespace Application.Services.Voting.Verification;

public class OtpService : IOtpService
{
    private readonly ICitizenRepository _citizenRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IElectionParticipationRepository _electionParticipationRepository;
    private readonly IVoterVerificationCodeRepository _voterVerificationCodeRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEmailService _emailService;
    private readonly IUnitOfWork _unitOfWork;

    public OtpService(
        ICitizenRepository citizenRepository,
        IElectionRepository electionRepository,
        IElectionParticipationRepository electionParticipationRepository,
        IVoterVerificationCodeRepository voterVerificationCodeRepository,
        IPasswordHasher passwordHasher,
        IEmailService emailService,
        IUnitOfWork unitOfWork)
    {
        _citizenRepository = citizenRepository;
        _electionRepository = electionRepository;
        _electionParticipationRepository = electionParticipationRepository;
        _voterVerificationCodeRepository = voterVerificationCodeRepository;
        _passwordHasher = passwordHasher;
        _emailService = emailService;
        _unitOfWork = unitOfWork;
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

        var random = new Random();
        var code = random.Next(100000, 999999).ToString();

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
            await _emailService.SendOtpEmailAsync(new OtpEmailDto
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

        if (!_passwordHasher.VerifyPassword(code, latestCode.CodeHash!))
        {
            return Result.Failure("El código de verificación ingresado no es válido.");
        }

        latestCode.IsUsed = true;
        latestCode.UsedAt = DateTime.UtcNow;
        await _voterVerificationCodeRepository.UpdateAsync(latestCode.Id, latestCode);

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
}
