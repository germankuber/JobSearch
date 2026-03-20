using FuzzySharp;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.TextProcessing;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.FormQuestions.SearchByKeywords;

public class SearchByKeywordsHandler(
    ApplicationDbContext dbContext,
    IKeywordExtractor keywordExtractor,
    IStructuredLogger<SearchByKeywordsHandler> logger)
    : IRequestHandler<SearchByKeywordsCommand, IResult>
{
    private const string ModuleName = "FormQuestions";

    public async Task<IResult> OnHandle(SearchByKeywordsCommand request, CancellationToken cancellationToken)
    {
        if (request.Keywords.Count == 0)
            return Results.BadRequest("No keywords provided");

        var searchKeywords = string.Join(" ", request.Keywords).ToLower();

        logger.LogInformationEvent(ModuleName, "SearchingByKeywords",
            ("Keywords", searchKeywords),
            ("Threshold", request.Threshold),
            ("ExcludeQuestionId", request.ExcludeQuestionId));

        // Get all pending questions, optionally excluding one
        var query = dbContext.FormQuestions
            .Where(q => q.Status == FormQuestionStatus.Pending);

        if (request.ExcludeQuestionId.HasValue)
        {
            query = query.Where(q => q.Id != request.ExcludeQuestionId.Value);
        }

        var pendingQuestions = await query
            .Select(q => new
            {
                q.Id,
                q.QuestionText,
                q.Answer,
                Status = q.Status.ToString()
            })
            .ToListAsync(cancellationToken);

        logger.LogInformationEvent(ModuleName, "PendingQuestionsFound",
            ("Count", pendingQuestions.Count));

        var similarQuestions = pendingQuestions
            .Select(q =>
            {
                // Extract keywords from target question and compare
                var targetKeywords = keywordExtractor.ExtractKeywords(q.QuestionText);
                var score = Fuzz.TokenSetRatio(searchKeywords, targetKeywords);
                return new SimilarQuestionByKeywordsDto(
                    Id: q.Id,
                    QuestionText: q.QuestionText,
                    CurrentAnswer: q.Answer,
                    Status: q.Status,
                    SimilarityScore: score,
                    IsRecommended: score >= 85
                );
            })
            .Where(q => q.SimilarityScore >= request.Threshold)
            .OrderByDescending(q => q.SimilarityScore)
            .Take(20)
            .ToList();

        logger.LogInformationEvent(ModuleName, "SimilarQuestionsFound",
            ("Count", similarQuestions.Count),
            ("Threshold", request.Threshold));

        var response = new SearchByKeywordsResponse(
            SearchKeywords: searchKeywords,
            Threshold: request.Threshold,
            SimilarQuestions: similarQuestions);

        return Results.Ok(response);
    }
}
