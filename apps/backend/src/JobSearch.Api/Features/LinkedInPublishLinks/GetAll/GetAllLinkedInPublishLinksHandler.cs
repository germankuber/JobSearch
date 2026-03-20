using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishLinks.GetAll;

public class GetAllLinkedInPublishLinksHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAllLinkedInPublishLinksQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAllLinkedInPublishLinksQuery request, CancellationToken cancellationToken)
    {
        var configurationExists = await dbContext.LinkedInPublishConfigurations
            .AnyAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (!configurationExists)
            return Results.NotFound($"Configuration with id {request.ConfigurationId} not found");

        var links = await dbContext.LinkedInPublishLinks
            .Where(l => l.ConfigurationId == request.ConfigurationId)
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new LinkedInPublishLinkListDto(
                l.Id,
                l.Url,
                l.Title,
                l.IsPublished,
                l.PublishedAt,
                l.LinkedInPostUrl,
                l.PublishedContent,
                l.CreatedAt))
            .ToListAsync(cancellationToken);

        return Results.Ok(new GetAllLinkedInPublishLinksResponse(links));
    }
}
