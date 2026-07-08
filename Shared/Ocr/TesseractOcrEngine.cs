using Application.Interfaces.Voting.Verification;
using Domain.Settings;
using Microsoft.Extensions.Options;
using Tesseract;

namespace Shared.Ocr;

public class TesseractOcrEngine : IOcrEngine
{
    private readonly OcrSettings _ocrSettings;

    public TesseractOcrEngine(IOptions<OcrSettings> ocrSettings)
    {
        _ocrSettings = ocrSettings.Value;
    }

    public async Task<string> ExtractTextAsync(byte[] imageBytes)
    {
        var tessDataPath = _ocrSettings.TessDataPath ?? "./tessdata";
        var language = _ocrSettings.Language ?? "spa";

        return await Task.Run(() =>
        {
            try
            {
                using var engine = new TesseractEngine(tessDataPath, language, EngineMode.Default);
                using var img = Pix.LoadFromMemory(imageBytes);
                using var page = engine.Process(img);
                return page.GetText() ?? string.Empty;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error processing image with Tesseract OCR: {ex.Message}", ex);
            }
        });
    }
}
