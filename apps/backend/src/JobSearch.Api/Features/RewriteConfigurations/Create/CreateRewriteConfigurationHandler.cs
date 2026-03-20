using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.RewriteConfigurations.Create;

public class CreateRewriteConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CreateRewriteConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(CreateRewriteConfigurationCommand request, CancellationToken cancellationToken)
    {
        var config = new RewriteConfiguration
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            PatternsText = null,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.RewriteConfigurations.Add(config);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CreateRewriteConfigurationResponse(
            config.Id,
            config.Name,
            config.Description,
            config.CreatedAt);

        return Results.Created($"/api/rewrite-configurations/{config.Id}", response);
    }
}
