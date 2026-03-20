using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.TextProcessing;

namespace JobSearch.Api.Features.FuzzyMatching.ExtractKeywords;

public class ExtractKeywordsHandler(IKeywordExtractor keywordExtractor)
    : IRequestHandler<ExtractKeywordsQuery, IResult>
{
    public Task<IResult> OnHandle(ExtractKeywordsQuery request, CancellationToken cancellationToken)
    {
        var keywords = keywordExtractor.ExtractKeywords(request.Text, request.Language);

        var response = new ExtractKeywordsResponse(
            OriginalText: request.Text,
            Keywords: keywords,
            Language: request.Language);

        return Task.FromResult(Results.Ok(response));
    }
}
