using Application.Interfaces;
using Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Config;

public static class ApplicationDependencies
{
    public static void AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IElectiveOfficeService, ElectiveOfficeService>();
        services.AddScoped<ICitizenService, CitizenService>();
        services.AddScoped<IPoliticalPartyService, PoliticalPartyService>();
        services.AddScoped<ICandidateService, CandidateService>();
        services.AddScoped<IPoliticalAllianceService, PoliticalAllianceService>();
        services.AddScoped<ICandidateOfficeAssignmentService, CandidateOfficeAssignmentService>();
        services.AddScoped<IElectionService, ElectionService>();
        services.AddScoped<IElectorService, ElectorService>();
    }
}
