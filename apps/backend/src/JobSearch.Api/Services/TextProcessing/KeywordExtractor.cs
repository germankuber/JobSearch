using StopWord;

namespace JobSearch.Api.Services.TextProcessing;

public class KeywordExtractor : IKeywordExtractor
{
    public string ExtractKeywords(string text, string language = "en")
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        // Use the dotnet-stop-words library to remove stop words
        var cleaned = text.RemoveStopWords(language);

        // Clean up extra spaces and punctuation
        var words = cleaned
            .ToLower()
            .Split(new[] { ' ', '?', '!', '.', ',', ':', ';', '(', ')', '[', ']', '/', '-', '_', '"', '\'' },
                   StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 2)
            .Distinct();

        return string.Join(" ", words);
    }

    public string[] GetStopWords(string language = "en") =>
        StopWords.GetStopWords(language);
}
