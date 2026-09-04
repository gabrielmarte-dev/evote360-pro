using Application.Interfaces.Communications;
using Application.Interfaces.IdentityAndAccess;
using Application.Interfaces.Voting.Verification;
using Domain.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shared.Email;
using Shared.Ocr;
using Shared.Security;

namespace Shared.Config;

public static class SharedDependencies
{
    public static void AddSharedServices(this IServiceCollection services, IConfiguration config)
    {
        #region Configuration
        services.Configure<EmailSettings>(config.GetSection("EmailSettings"));
        services.Configure<OcrSettings>(config.GetSection("OcrSettings"));
        #endregion

        #region Services IOC

        services.AddTransient<IEmailSender, EmailSender>();
        services.AddScoped<IEmailService, EmailService>();
        services.AddTransient<IOcrEngine, TesseractOcrEngine>();
        services.AddTransient<ITesseractOcrService, TesseractOcrService>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();

        #endregion
    }
}
