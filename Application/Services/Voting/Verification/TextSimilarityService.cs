using Application.Interfaces.Voting.Verification;

namespace Application.Services.Voting.Verification;

public class TextSimilarityService : ITextSimilarityService
{
    public string NormalizeText(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        
        var normalized = text.ToLowerInvariant();
        normalized = normalized.Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u").Replace("ñ", "n");
        
        var chars = normalized.Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c)).ToArray();
        return new string(chars).Trim();
    }

    public double GetBestSubstringSimilarity(string text, string search)
    {
        if (string.IsNullOrEmpty(search)) return 100.0;
        if (string.IsNullOrEmpty(text)) return 0.0;

        if (text.Contains(search)) return 100.0;

        double bestSim = 0.0;
        int len = search.Length;

        for (int i = 0; i <= text.Length - len; i++)
        {
            var sub = text.Substring(i, len);
            double sim = GetSimilarityPercentage(sub, search);
            if (sim > bestSim)
            {
                bestSim = sim;
            }
        }

        return bestSim;
    }

    public int GetLevenshteinDistance(string source, string target)
    {
        if (string.IsNullOrEmpty(source)) return string.IsNullOrEmpty(target) ? 0 : target.Length;
        if (string.IsNullOrEmpty(target)) return source.Length;

        int[,] distance = new int[source.Length + 1, target.Length + 1];

        for (int i = 0; i <= source.Length; i++) distance[i, 0] = i;
        for (int j = 0; j <= target.Length; j++) distance[0, j] = j;

        for (int i = 1; i <= source.Length; i++)
        {
            for (int j = 1; j <= target.Length; j++)
            {
                int cost = (target[j - 1] == source[i - 1]) ? 0 : 1;
                distance[i, j] = Math.Min(
                    Math.Min(distance[i - 1, j] + 1, distance[i, j - 1] + 1),
                    distance[i - 1, j - 1] + cost);
            }
        }

        return distance[source.Length, target.Length];
    }

    public double GetSimilarityPercentage(string s1, string s2)
    {
        if (string.IsNullOrEmpty(s1) && string.IsNullOrEmpty(s2)) return 100.0;
        if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2)) return 0.0;

        s1 = s1.ToLowerInvariant().Trim();
        s2 = s2.ToLowerInvariant().Trim();

        int distance = GetLevenshteinDistance(s1, s2);
        int maxLength = Math.Max(s1.Length, s2.Length);

        return (1.0 - (double)distance / maxLength) * 100.0;
    }
}
