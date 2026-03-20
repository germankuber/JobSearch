using FuzzySharp;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.FuzzyMatching.Test;

public class TestFuzzyMatchingHandler(ApplicationDbContext dbContext)
    : IRequestHandler<TestFuzzyMatchingQuery, IResult>
{
    public async Task<IResult> OnHandle(TestFuzzyMatchingQuery request, CancellationToken cancellationToken)
    {
        var questions = await dbContext.FormQuestions
            .Select(q => new
            {
                q.Id,
                q.QuestionText,
                q.Answer,
                Status = q.Status.ToString()
            })
            .ToListAsync(cancellationToken);

        var matches = questions
            .Select(q => new FuzzyMatchResult(
                QuestionId: q.Id,
                QuestionText: q.QuestionText,
                Answer: q.Answer,
                Status: q.Status,
                Score: Fuzz.Ratio(request.InputText.ToLower(), q.QuestionText.ToLower()),
                TokenSetScore: Fuzz.TokenSetRatio(request.InputText.ToLower(), q.QuestionText.ToLower()),
                TokenSortScore: Fuzz.TokenSortRatio(request.InputText.ToLower(), q.QuestionText.ToLower()),
                PartialScore: Fuzz.PartialRatio(request.InputText.ToLower(), q.QuestionText.ToLower())
            ))
            .Where(m => m.TokenSetScore >= request.Threshold || m.TokenSortScore >= request.Threshold)
            .OrderByDescending(m => m.TokenSetScore)
            .ThenByDescending(m => m.TokenSortScore)
            .Take(20)
            .ToList();

        var response = new TestFuzzyMatchingResponse(
            InputText: request.InputText,
            Threshold: request.Threshold,
            Matches: matches);

        return Results.Ok(response);
    }
}
