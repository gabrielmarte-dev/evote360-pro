using Application.Interfaces.Administration;
using Application.Interfaces.Candidacies;
using Application.Interfaces.CitizenRegistry;
using Application.Interfaces.Elections;
using Application.Interfaces.IdentityAndAccess;
using Application.Interfaces.PoliticalOrganizations;
using Application.Interfaces.Voting;
using Application.Interfaces.Voting.Verification;
using Application.Services.Administration;
using Application.Services.Candidacies;
using Application.Services.CitizenRegistry;
using Application.Services.Elections;
using Application.Services.IdentityAndAccess;
using Application.Services.PoliticalOrganizations;
using Application.Services.Voting;
using Application.Services.Voting.Verification;
using Microsoft.Extensions.DependencyInjection;

namespace Application.Config;

public static class ApplicationDependencies
{
    public static void AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IUserRedirectService, UserRedirectService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ILeaderAssignmentService, LeaderAssignmentService>();
        services.AddScoped<IElectiveOfficeService, ElectiveOfficeService>();
        services.AddScoped<ICitizenService, CitizenService>();
        services.AddScoped<IPoliticalPartyService, PoliticalPartyService>();
        services.AddScoped<ICandidateService, CandidateService>();
        services.AddScoped<IPoliticalAllianceService, PoliticalAllianceService>();
        services.AddScoped<ICandidateOfficeAssignmentService, CandidateOfficeAssignmentService>();
        services.AddScoped<IElectionService, ElectionService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<ILeadersService, LeadersService>();
        services.AddScoped<ITextSimilarityService, TextSimilarityService>();
        services.AddScoped<IAnonymousTokenProvider, AnonymousTokenProvider>();
        services.AddScoped<IOtpService, OtpService>();
        services.AddScoped<IDocumentVerificationService, DocumentVerificationService>();
        services.AddScoped<IVotingSummaryBuilder, VotingSummaryBuilder>();
        services.AddScoped<IBallotVotingService, BallotVotingService>();
        services.AddScoped<IVotingFinalizationService, VotingFinalizationService>();
        services.AddScoped<IElectorService, ElectorService>();
    }
}
