using JobSearch.Api.Interfaces;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedinConfigurations.GetById;

public class GetLinkedinConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetLinkedinConfigurationQuery, IResult>
{
    public async Task<IResult> OnHandle(GetLinkedinConfigurationQuery request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .Include(c => c.LinkedinConfiguration)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration?.LinkedinConfiguration == null)
        {
            return Results.NotFound();
        }

        var linkedinConfig = configuration.LinkedinConfiguration;

        var response = new GetLinkedinConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            linkedinConfig.Title,
            linkedinConfig.Skill,
            linkedinConfig.Company,
            linkedinConfig.City,
            linkedinConfig.Country,
            linkedinConfig.EasyApply,
            linkedinConfig.MaxNeedsAnswersBeforeStop,
            configuration.CreatedAt);

        return Results.Ok(response);
    }
}
