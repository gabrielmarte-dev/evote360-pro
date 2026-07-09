using Application.Interfaces.Voting;
using Domain.Entities;
using System.Text;

namespace Application.Services.Voting;

public class VotingSummaryBuilder : IVotingSummaryBuilder
{
    public string BuildSummary(Election election, List<ElectiveOffice> activeOffices, List<Vote> ballotVotes, Dictionary<int, Candidate> candidates, Dictionary<int, PoliticalParty> parties)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Su proceso de votación ha sido completado correctamente.");
        sb.AppendLine();
        sb.AppendLine("Resumen de selección:");
        sb.AppendLine();
        sb.AppendLine($"Elección: {election.Name}");
        sb.AppendLine($"Fecha de la Elección: {election.ElectionDate.ToString("dd/MM/yyyy")}");
        sb.AppendLine();

        foreach (var office in activeOffices)
        {
            var vote = ballotVotes.FirstOrDefault(v => v.ElectiveOfficeId == office.Id);
            sb.AppendLine($"Puesto: {office.Name}");
            if (vote == null || vote.IsNoneOption)
            {
                sb.AppendLine("Selección: Ninguno");
            }
            else
            {
                var candidate = candidates.GetValueOrDefault(vote.CandidateId ?? 0);
                var party = parties.GetValueOrDefault(vote.PoliticalPartyId ?? 0);

                sb.AppendLine($"Selección: {candidate?.FirstName} {candidate?.LastName}");
                if (party != null)
                {
                    sb.AppendLine($"Partido: {party.Name}");
                }
            }
            sb.AppendLine();
        }

        sb.AppendLine("Gracias por ejercer su derecho al voto.");

        return sb.ToString();
    }
}
