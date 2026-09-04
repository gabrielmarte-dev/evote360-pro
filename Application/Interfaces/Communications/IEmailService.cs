using Application.Dtos.Email;

namespace Application.Interfaces.Communications;

public interface IEmailService
{
    Task SendOtpEmailAsync(OtpEmailDto dto);
    Task SendVotingSummaryEmailAsync(VotingSummaryEmailDto dto);
}