using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.FormQuestions.Delete;

public class DeleteFormQuestionHandler(ApplicationDbContext dbContext)
    : IRequestHandler<DeleteFormQuestionCommand, IResult>
{
    public async Task<IResult> OnHandle(DeleteFormQuestionCommand request, CancellationToken cancellationToken)
    {
        var question = await dbContext.FormQuestions
            .FirstOrDefaultAsync(q => q.Id == request.Id, cancellationToken);

        if (question is null)
            return Results.NotFound(new { Message = $"FormQuestion {request.Id} not found" });

        // Delete related AppliedJobQuestions first (the link table)
        var relatedLinks = await dbContext.AppliedJobQuestions
            .Where(ajq => ajq.FormQuestionId == request.Id)
            .ToListAsync(cancellationToken);

        dbContext.AppliedJobQuestions.RemoveRange(relatedLinks);
        dbContext.FormQuestions.Remove(question);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}
