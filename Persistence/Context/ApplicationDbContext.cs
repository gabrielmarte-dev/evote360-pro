using System.Reflection;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Persistence.Context;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Citizen> Citizens { get; set; }
    public DbSet<PoliticalParty> PoliticalParties { get; set; }
    public DbSet<ElectiveOffice> ElectiveOffices { get; set; }
    public DbSet<Candidate> Candidates { get; set; }
    public DbSet<PoliticalAlliance> PoliticalAlliances { get; set; }
    public DbSet<CandidateOfficeAssignment> CandidateOfficeAssignments { get; set; }
    public DbSet<Election> Elections { get; set; }
    public DbSet<VoterVerificationCode> VoterVerificationCodes { get; set; }
    public DbSet<ElectionParticipation> ElectionParticipations { get; set; }
    public DbSet<AnonymousBallot> AnonymousBallots { get; set; }
    public DbSet<Vote> Votes { get; set; }
    public DbSet<ElectionOfficeParticipation> ElectionOfficeParticipations { get; set; }
    public DbSet<ElectionPartyParticipation> ElectionPartyParticipations { get; set; }
    public DbSet<ElectionCandidateParticipation> ElectionCandidateParticipations { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
