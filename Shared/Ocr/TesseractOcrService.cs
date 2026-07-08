using Application.Interfaces.Voting.Verification;

namespace Shared.Ocr;

public class TesseractOcrService : ITesseractOcrService
{
    private readonly IOcrEngine _ocrEngine;

    public TesseractOcrService(IOcrEngine ocrEngine)
    {
        _ocrEngine = ocrEngine;
    }

    public async Task<string> ExtractTextFromImageAsync(byte[] imageBytes)
    {
        if (imageBytes == null || imageBytes.Length == 0)
        {
            throw new ArgumentException("Los bytes de la imagen no pueden ser nulos o estar vacíos.", nameof(imageBytes));
        }

        return await _ocrEngine.ExtractTextAsync(imageBytes);
    }
}
