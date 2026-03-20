using FuzzySharp;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.TextProcessing;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.FormQuestions.GetSimilar;

public class GetSimilarQuestionsHandler(
    ApplicationDbContext dbContext,
    IKeywordExtractor keywordExtractor,
    IStructuredLogger<GetSimilarQuestionsHandler> logger)
    : IRequestHandler<GetSimilarQuestionsQuery, IResult>
{
    private const string ModuleName = "FormQuestions";

    public async Task<IResult> OnHandle(GetSimilarQuestionsQuery request, CancellationToken cancellationToken)
    {
        var sourceQuestion = await dbContext.FormQuestions
            .FirstOrDefaultAsync(q => q.Id == request.QuestionId, cancellationToken);

        if (sourceQuestion is null)
        {
            logger.LogWarningEvent(ModuleName, "QuestionNotFound",
                ("QuestionId", request.QuestionId));
            return Results.NotFound("Question not found");
        }

        // Extract keywords from source question using the library
        var sourceKeywords = keywordExtractor.ExtractKeywords(sourceQuestion.QuestionText);

        logger.LogInformationEvent(ModuleName, "SearchingSimilarQuestions",
            ("QuestionText", sourceQuestion.QuestionText),
            ("Keywords", sourceKeywords),
            ("Threshold", request.Threshold));

        // Get all pending questions except the source
        var pendingQuestions = await dbContext.FormQuestions
            .Where(q => q.Id != request.QuestionId)
            .Where(q => q.Status == FormQuestionStatus.Pending)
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
                // Compare keywords, not full question text
                var targetKeywords = keywordExtractor.ExtractKeywords(q.QuestionText);
                var score = Fuzz.TokenSetRatio(sourceKeywords, targetKeywords);
                return new SimilarQuestionDto(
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

        var response = new GetSimilarQuestionsResponse(
            SourceQuestionId: sourceQuestion.Id,
            SourceQuestionText: sourceQuestion.QuestionText,
            SourceAnswer: sourceQuestion.Answer,
            Threshold: request.Threshold,
            SimilarQuestions: similarQuestions);

        return Results.Ok(response);
    }
}
