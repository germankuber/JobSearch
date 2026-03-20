using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Create;

public class CreateLinkedInPublishLinkHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CreateLinkedInPublishLinkCommand, IResult>
{
    public async Task<IResult> OnHandle(CreateLinkedInPublishLinkCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
            return Results.BadRequest("URL is required");

        var configurationExists = await dbContext.LinkedInPublishConfigurations
            .AnyAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (!configurationExists)
            return Results.NotFound($"Configuration with id {request.ConfigurationId} not found");

        // Check for duplicate URL in this configuration
        var urlExists = await dbContext.LinkedInPublishLinks
            .AnyAsync(l => l.ConfigurationId == request.ConfigurationId && l.Url == request.Url.Trim(), cancellationToken);

        if (urlExists)
            return Results.BadRequest("This URL already exists in the configuration");

        // Calculate the next order number
        var maxOrder = await dbContext.LinkedInPublishLinks
            .Where(l => l.ConfigurationId == request.ConfigurationId)
            .MaxAsync(l => (int?)l.Order, cancellationToken) ?? 0;

        var link = new LinkedInPublishLink
        {
            Id = Guid.NewGuid(),
            ConfigurationId = request.ConfigurationId,
            Url = request.Url.Trim(),
            Title = request.Title?.Trim(),
            IsPublished = false,
            CreatedAt = DateTime.UtcNow,
            Order = maxOrder + 1
        };

        dbContext.LinkedInPublishLinks.Add(link);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CreateLinkedInPublishLinkResponse(
            link.Id,
            link.Url,
            link.Title,
            link.IsPublished,
            link.CreatedAt,
            link.Order);

        return Results.Created($"/api/linkedin-publish/configurations/{request.ConfigurationId}/links/{link.Id}", response);
    }
}
