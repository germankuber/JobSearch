using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.FormQuestions.BulkAnswer;

public class BulkAnswerQuestionsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<BulkAnswerQuestionsCommand, IResult>
{
    public async Task<IResult> OnHandle(BulkAnswerQuestionsCommand request, CancellationToken cancellationToken)
    {
        if (request.QuestionIds.Count == 0)
            return Results.BadRequest("No question IDs provided");

        if (string.IsNullOrWhiteSpace(request.Answer))
            return Results.BadRequest("Answer cannot be empty");

        var questions = await dbContext.FormQuestions
            .Where(q => request.QuestionIds.Contains(q.Id))
            .ToListAsync(cancellationToken);

        var updatedIds = new List<Guid>();

        foreach (var question in questions)
        {
            question.Answer = request.Answer;
            question.Status = FormQuestionStatus.Answered;
            question.Scope = request.Scope;
            question.ProviderId = request.ProviderId;
            question.ConfigurationId = request.ConfigurationId;
            updatedIds.Add(question.Id);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new BulkAnswerQuestionsResponse(
            TotalRequested: request.QuestionIds.Count,
            TotalUpdated: updatedIds.Count,
            UpdatedQuestionIds: updatedIds);

        return Results.Ok(response);
    }
}
