using Application.Interfaces.Voting.Verification;
using Domain.Interfaces;

namespace Application.Services.Voting.Verification;

public class DocumentVerificationService : IDocumentVerificationService
{
    private readonly ICitizenRepository _citizenRepository;
    private readonly IElectionRepository _electionRepository;
    private readonly IElectionParticipationRepository _electionParticipationRepository;
    private readonly ITesseractOcrService _tesseractOcrService;
    private readonly ITextSimilarityService _textSimilarityService;
    private readonly IUnitOfWork _unitOfWork;

    public DocumentVerificationService(
        ICitizenRepository citizenRepository,
        IElectionRepository electionRepository,
        IElectionParticipationRepository electionParticipationRepository,
        ITesseractOcrService tesseractOcrService,
        ITextSimilarityService textSimilarityService,
        IUnitOfWork unitOfWork)
    {
        _citizenRepository = citizenRepository;
        _electionRepository = electionRepository;
        _electionParticipationRepository = electionParticipationRepository;
        _tesseractOcrService = tesseractOcrService;
        _textSimilarityService = textSimilarityService;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> ValidateOcrAsync(int citizenId, byte[] imageBytes)
    {
        var activeElection = await _electionRepository.GetActiveElectionAsync();
        if (activeElection == null)
        {
            return Result.Failure("No hay ningún proceso electoral en estos momentos.");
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
            return Result.Failure("No fue posible leer correctamente el número de documento en la imagen cargada. Por favor, suba una imagen más clara.");
        }

        var cleanedTextForOcr = System.Text.RegularExpressions.Regex.Replace(ocrText, @"[-\s]", "");
        var ocrMatch = System.Text.RegularExpressions.Regex.Match(cleanedTextForOcr, @"\d{11}");
        if (!ocrMatch.Success)
        {
            return Result.Failure("No fue posible leer correctamente el número de documento en la imagen cargada. Por favor, suba una imagen más clara.");
        }

        string extractedDocNumber = ocrMatch.Value;
        string expectedDocNumber = citizen.IdentityDocumentNumber.Replace("-", "").Replace(" ", "");

        string cleanOcrText = _textSimilarityService.NormalizeText(ocrText);
        string cleanFirstName = _textSimilarityService.NormalizeText(citizen.FirstName);
        string cleanLastName = _textSimilarityService.NormalizeText(citizen.LastName);

        bool firstNameMatched = cleanOcrText.Contains(cleanFirstName) || _textSimilarityService.GetBestSubstringSimilarity(cleanOcrText, cleanFirstName) >= 80.0;
        bool lastNameMatched = cleanOcrText.Contains(cleanLastName) || _textSimilarityService.GetBestSubstringSimilarity(cleanOcrText, cleanLastName) >= 80.0;

        if (extractedDocNumber != expectedDocNumber || !firstNameMatched || !lastNameMatched)
        {
            return Result.Failure("Los datos extraídos de la foto no coinciden con los datos previamente ingresados por el elector.");
        }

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
}
