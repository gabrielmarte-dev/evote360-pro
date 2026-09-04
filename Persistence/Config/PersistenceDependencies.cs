using Domain.Interfaces;
using Domain.Interfaces.Generic;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Persistence.Context;
using Persistence.Repositories;
using Persistence.Repositories.Generic;

namespace Persistence.Config;

public static class PersistenceDependencies
{
    public static void AddPersistenceRepository(this IServiceCollection services, IConfiguration config)
    {
        #region DbContext
        services.AddDbContext<ApplicationDbContext>(opt =>
            opt.UseSqlServer(config.GetConnectionString("DefaultConnection")));
        #endregion

        #region Services IOC
        // Generic Repository & Unit of Work
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
        services.AddScoped(typeof(ILogicalDeleteRepository<>), typeof(LogicalDeleteRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Specific Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICitizenRepository, CitizenRepository>();
        services.AddScoped<IPoliticalPartyRepository, PoliticalPartyRepository>();
        services.AddScoped<IElectiveOfficeRepository, ElectiveOfficeRepository>();
        services.AddScoped<ICandidateRepository, CandidateRepository>();
        services.AddScoped<IPoliticalAllianceRepository, PoliticalAllianceRepository>();
        services.AddScoped<ICandidateOfficeAssignmentRepository, CandidateOfficeAssignmentRepository>();
        services.AddScoped<IElectionRepository, ElectionRepository>();
        services.AddScoped<IVoterVerificationCodeRepository, VoterVerificationCodeRepository>();
        services.AddScoped<IElectionParticipationRepository, ElectionParticipationRepository>();
        services.AddScoped<IAnonymousBallotRepository, AnonymousBallotRepository>();
        services.AddScoped<IVoteRepository, VoteRepository>();
        #endregion
    }
}