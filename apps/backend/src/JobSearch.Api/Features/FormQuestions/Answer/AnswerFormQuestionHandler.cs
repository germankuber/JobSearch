using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.FormQuestions.Answer;

public class AnswerFormQuestionHandler(ApplicationDbContext dbContext)
    : IRequestHandler<AnswerFormQuestionCommand, IResult>
{
    public async Task<IResult> OnHandle(AnswerFormQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = await dbContext.FormQuestions
            .FirstOrDefaultAsync(q => q.Id == request.Id, cancellationToken);

        if (question is null)
            return Results.NotFound(new { Message = $"Question with ID {request.Id} not found" });

        // Update the question
        question.Answer = request.Answer;
        question.Status = FormQuestionStatus.Answered;
        question.Scope = request.Scope;
        question.ProviderId = request.ProviderId;
        question.ConfigurationId = request.ConfigurationId;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(new AnswerFormQuestionResponse(
            question.Id,
            question.QuestionText,
            question.Answer,
            question.Status,
            question.Scope,
            question.ProviderId,
            question.ConfigurationId));
    }
}
