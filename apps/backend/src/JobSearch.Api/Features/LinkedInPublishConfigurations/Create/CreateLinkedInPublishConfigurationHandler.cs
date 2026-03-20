using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Create;

public class CreateLinkedInPublishConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CreateLinkedInPublishConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(CreateLinkedInPublishConfigurationCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return Results.BadRequest("Name is required");

        if (string.IsNullOrWhiteSpace(request.Instructions))
            return Results.BadRequest("Instructions are required");

        var configuration = new LinkedInPublishConfiguration
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Comments = request.Comments?.Trim(),
            Instructions = request.Instructions.Trim(),
            PublishTime = request.PublishTime,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.LinkedInPublishConfigurations.Add(configuration);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CreateLinkedInPublishConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Comments,
            configuration.Instructions,
            configuration.PublishTime,
            configuration.IsActive,
            configuration.CreatedAt);

        return Results.Created($"/api/linkedin-publish/configurations/{configuration.Id}", response);
    }
}
