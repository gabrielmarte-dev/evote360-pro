namespace Application.Interfaces.Voting.Verification;

public interface ITextSimilarityService
{
    string NormalizeText(string text);
    double GetBestSubstringSimilarity(string text, string search);
    int GetLevenshteinDistance(string source, string target);
    double GetSimilarityPercentage(string s1, string s2);
}
