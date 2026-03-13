namespace JobSearch.Api.Services.TextProcessing;

public interface IKeywordExtractor
{
    string ExtractKeywords(string text, string language = "en");
    string[] GetStopWords(string language = "en");
}
