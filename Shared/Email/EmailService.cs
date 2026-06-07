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

    public EmailService(IEmailSender _emailSender)
    {
        this._emailSender = _emailSender;
    }

    public Task SendOtpEmailAsync(OtpEmailDto dto)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                var template = LoadTemplate("OtpEmailTemplate.html");
                var bodyHtml = template
                    .Replace("{Name}", dto.Name)
                    .Replace("{Code}", dto.Code);

                await _emailSender.SendEmailAsync(dto.Email, "eVote360 Pro - Código de Verificación OTP", bodyHtml);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending OTP email: {ex.Message}");
            }
        });

        return Task.CompletedTask;
    }

    public Task SendVotingSummaryEmailAsync(VotingSummaryEmailDto dto)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                var template = LoadTemplate("VotingSummaryEmailTemplate.html");
                var bodyHtml = template
                    .Replace("{Name}", dto.Name)
                    .Replace("{SummaryText}", dto.SummaryText.Replace("\n", "<br/>"));

                await _emailSender.SendEmailAsync(dto.Email, "eVote360 Pro - Resumen de Voto Registrado", bodyHtml);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending voting summary email: {ex.Message}");
            }
        });

        return Task.CompletedTask;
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
