using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Update;

public class UpdateLinkedInPublishLinkHandler(ApplicationDbContext dbContext)
    : IRequestHandler<UpdateLinkedInPublishLinkCommand, IResult>
{
    public async Task<IResult> OnHandle(UpdateLinkedInPublishLinkCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
            return Results.BadRequest("URL is required");

        var link = await dbContext.LinkedInPublishLinks
            .FirstOrDefaultAsync(l => l.Id == request.Id && l.ConfigurationId == request.ConfigurationId, cancellationToken);

        if (link is null)
            return Results.NotFound($"Link with id {request.Id} not found");

        // Cannot update a published link
        if (link.IsPublished)
            return Results.BadRequest("Cannot update a published link");

        // Check for duplicate URL in this configuration (excluding current link)
        var urlExists = await dbContext.LinkedInPublishLinks
            .AnyAsync(l => l.ConfigurationId == request.ConfigurationId && l.Url == request.Url.Trim() && l.Id != request.Id, cancellationToken);

        if (urlExists)
            return Results.BadRequest("This URL already exists in the configuration");

        link.Url = request.Url.Trim();
        link.Title = request.Title?.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new UpdateLinkedInPublishLinkResponse(
            link.Id,
            link.Url,
            link.Title,
            link.IsPublished,
            link.PublishedAt,
            link.LinkedInPostUrl,
            link.CreatedAt);

        return Results.Ok(response);
    }
}
