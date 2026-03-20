using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Reorder;

public class ReorderLinkedInPublishLinksHandler(ApplicationDbContext dbContext)
    : IRequestHandler<ReorderLinkedInPublishLinksCommand, IResult>
{
    public async Task<IResult> OnHandle(ReorderLinkedInPublishLinksCommand request, CancellationToken cancellationToken)
    {
        if (request.LinkIds is null || request.LinkIds.Count == 0)
            return Results.BadRequest("Link IDs are required");

        var configurationExists = await dbContext.LinkedInPublishConfigurations
            .AnyAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (!configurationExists)
            return Results.NotFound($"Configuration with id {request.ConfigurationId} not found");

        // Get all links for this configuration
        var links = await dbContext.LinkedInPublishLinks
            .Where(l => l.ConfigurationId == request.ConfigurationId && request.LinkIds.Contains(l.Id))
            .ToListAsync(cancellationToken);

        if (links.Count != request.LinkIds.Count)
            return Results.BadRequest("Some link IDs were not found in this configuration");

        // Update the order based on the position in the array
        for (var i = 0; i < request.LinkIds.Count; i++)
        {
            var link = links.First(l => l.Id == request.LinkIds[i]);
            link.Order = i + 1;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(new { Message = "Links reordered successfully" });
    }
}
