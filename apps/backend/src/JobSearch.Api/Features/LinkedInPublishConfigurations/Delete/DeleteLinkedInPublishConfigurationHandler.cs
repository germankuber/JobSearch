using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Delete;

public class DeleteLinkedInPublishConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<DeleteLinkedInPublishConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(DeleteLinkedInPublishConfigurationCommand request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.LinkedInPublishConfigurations
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration is null)
            return Results.NotFound($"Configuration with id {request.Id} not found");

        dbContext.LinkedInPublishConfigurations.Remove(configuration);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}
