using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.GetById;

public class GetLinkedInPublishConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetLinkedInPublishConfigurationQuery, IResult>
{
    public async Task<IResult> OnHandle(GetLinkedInPublishConfigurationQuery request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.LinkedInPublishConfigurations
            .Where(c => c.Id == request.Id)
            .Select(c => new GetLinkedInPublishConfigurationResponse(
                c.Id,
                c.Name,
                c.Comments,
                c.Instructions,
                c.PublishTime,
                c.IsActive,
                c.CreatedAt,
                c.UpdatedAt,
                c.LastPublishDate,
                c.Links
                    .OrderBy(l => l.Order)
                    .Select(l => new LinkedInPublishLinkDto(
                        l.Id,
                        l.Url,
                        l.Title,
                        l.IsPublished,
                        l.PublishedAt,
                        l.LinkedInPostUrl,
                        l.PublishedContent,
                        l.CreatedAt,
                        l.Order))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (configuration is null)
            return Results.NotFound($"Configuration with id {request.Id} not found");

        return Results.Ok(configuration);
    }
}
