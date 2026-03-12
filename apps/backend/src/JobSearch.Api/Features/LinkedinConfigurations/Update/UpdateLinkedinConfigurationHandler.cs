using JobSearch.Api.Interfaces;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedinConfigurations.Update;

public class UpdateLinkedinConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<UpdateLinkedinConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(UpdateLinkedinConfigurationCommand request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .Include(c => c.LinkedinConfiguration)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration?.LinkedinConfiguration == null)
        {
            return Results.NotFound();
        }

        // Update base configuration
        configuration.Name = request.Name;
        configuration.Description = request.Description;

        // Update LinkedIn-specific configuration
        var linkedinConfig = configuration.LinkedinConfiguration;
        linkedinConfig.Title = request.Title;
        linkedinConfig.Skill = request.Skill;
        linkedinConfig.Company = request.Company;
        linkedinConfig.City = request.City;
        linkedinConfig.Country = request.Country;
        linkedinConfig.EasyApply = request.EasyApply;
        linkedinConfig.MaxNeedsAnswersBeforeStop = request.MaxNeedsAnswersBeforeStop;

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new UpdateLinkedinConfigurationResponse(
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
