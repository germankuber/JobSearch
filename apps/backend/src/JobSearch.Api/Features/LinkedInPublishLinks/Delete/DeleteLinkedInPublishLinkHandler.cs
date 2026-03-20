using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Delete;

public class DeleteLinkedInPublishLinkHandler(ApplicationDbContext dbContext)
    : IRequestHandler<DeleteLinkedInPublishLinkCommand, IResult>
{
    public async Task<IResult> OnHandle(DeleteLinkedInPublishLinkCommand request, CancellationToken cancellationToken)
    {
        var link = await dbContext.LinkedInPublishLinks
            .FirstOrDefaultAsync(l => l.Id == request.Id && l.ConfigurationId == request.ConfigurationId, cancellationToken);

        if (link is null)
            return Results.NotFound($"Link with id {request.Id} not found");

        dbContext.LinkedInPublishLinks.Remove(link);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }
}
