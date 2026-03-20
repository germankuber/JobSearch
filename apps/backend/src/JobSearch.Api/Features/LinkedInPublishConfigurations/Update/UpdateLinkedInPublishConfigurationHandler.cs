using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Update;

public class UpdateLinkedInPublishConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<UpdateLinkedInPublishConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(UpdateLinkedInPublishConfigurationCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Results.BadRequest("Name is required");

        if (string.IsNullOrWhiteSpace(request.Instructions))
            return Results.BadRequest("Instructions are required");

        var configuration = await dbContext.LinkedInPublishConfigurations
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration is null)
            return Results.NotFound($"Configuration with id {request.Id} not found");

        configuration.Name = request.Name.Trim();
        configuration.Comments = request.Comments?.Trim();
        configuration.Instructions = request.Instructions.Trim();
        configuration.PublishTime = request.PublishTime;
        configuration.IsActive = request.IsActive;
        configuration.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new UpdateLinkedInPublishConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Comments,
            configuration.Instructions,
            configuration.PublishTime,
            configuration.IsActive,
            configuration.CreatedAt,
            configuration.UpdatedAt);

        return Results.Ok(response);
    }
}
