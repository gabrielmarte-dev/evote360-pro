using Application.Dtos.Email;
using Application.Interfaces;
using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;

namespace Shared.Email;

public class EmailService : IEmailService
{
    private readonly IEmailSender _emailSender;

    public EmailService(IEmailSender emailSender)
    {
       _emailSender = emailSender;
    }

    public async Task SendOtpEmailAsync(OtpEmailDto dto)
    {
        var template = LoadTemplate("OtpEmailTemplate.html");
        var bodyHtml = template
            .Replace("{Name}", System.Net.WebUtility.HtmlEncode(dto.Name))
            .Replace("{Code}", System.Net.WebUtility.HtmlEncode(dto.Code));

        await _emailSender.SendEmailAsync(dto.Email, "eVote360 Pro - Código de Verificación OTP", bodyHtml);
    }

    public async Task SendVotingSummaryEmailAsync(VotingSummaryEmailDto dto)
    {
        var template = LoadTemplate("VotingSummaryEmailTemplate.html");
        var encodedSummary = System.Net.WebUtility.HtmlEncode(dto.SummaryText)
            .Replace("\r\n", "\n")
            .Replace("\r", "\n")
            .Replace("\n", "<br/>");

        var bodyHtml = template
            .Replace("{Name}", System.Net.WebUtility.HtmlEncode(dto.Name))
            .Replace("{SummaryText}", encodedSummary);

        await _emailSender.SendEmailAsync(dto.Email, "eVote360 Pro - Resumen de Voto Registrado", bodyHtml);
    }

    private string LoadTemplate(string templateName)
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourcePath = $"Shared.Email.Templates.{templateName}";
        
        using var stream = assembly.GetManifestResourceStream(resourcePath);
        if (stream == null)
        {
            throw new FileNotFoundException($"No se pudo encontrar la plantilla embebida: '{resourcePath}'");
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
