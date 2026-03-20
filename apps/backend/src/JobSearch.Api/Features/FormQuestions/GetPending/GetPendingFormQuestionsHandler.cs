using System.Text.Json;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.FormQuestions.GetPending;

public class GetPendingFormQuestionsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetPendingFormQuestionsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetPendingFormQuestionsQuery request, CancellationToken cancellationToken)
    {
        var questions = await dbContext.FormQuestions
            .Where(q => q.Status == FormQuestionStatus.Pending)
            .OrderByDescending(q => q.FirstSeenAt)
            .ToListAsync(cancellationToken);

        var questionDtos = questions.Select(q => new FormQuestionDto(
            q.Id,
            q.QuestionText,
            q.FieldType,
            ParseOptions(q.Options),
            q.Scope,
            q.ProviderId,
            q.ConfigurationId,
            q.FirstSeenAt
        )).ToList();

        return Results.Ok(new GetPendingFormQuestionsResponse(questionDtos));
    }

    private static List<string>? ParseOptions(string? optionsJson)
    {
        if (string.IsNullOrWhiteSpace(optionsJson))
            return null;

        try
        {
            return JsonSerializer.Deserialize<List<string>>(optionsJson);
        }
        catch
        {
            return null;
        }
    }
}
