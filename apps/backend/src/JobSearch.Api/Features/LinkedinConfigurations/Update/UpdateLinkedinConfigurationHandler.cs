using JobSearch.Api.Features.LinkedinConfigurations.Shared;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedinConfigurations.Update;

public class UpdateLinkedinConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<UpdateLinkedinConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(UpdateLinkedinConfigurationCommand request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .Include(c => c.LinkedinConfiguration)
            .Include(c => c.SearchFilter)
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

        // Update or create SearchFilter
        SearchFilterDto? searchFilterDto = null;
        if (request.SearchFilter != null)
        {
            if (configuration.SearchFilter == null)
            {
                configuration.SearchFilter = new SearchFilter
                {
                    Id = Guid.NewGuid(),
                    ConfigurationId = configuration.Id
                };
                dbContext.SearchFilters.Add(configuration.SearchFilter);
            }

            configuration.SearchFilter.IncludeKeywords = request.SearchFilter.IncludeKeywords;
            configuration.SearchFilter.ExcludeKeywords = request.SearchFilter.ExcludeKeywords;
            configuration.SearchFilter.AiFilteringEnabled = request.SearchFilter.AiFilteringEnabled;
            configuration.SearchFilter.AiFilteringInstructions = request.SearchFilter.AiFilteringInstructions;
            configuration.SearchFilter.AiFilteringThreshold = request.SearchFilter.AiFilteringThreshold;

            searchFilterDto = new SearchFilterDto(
                configuration.SearchFilter.IncludeKeywords,
                configuration.SearchFilter.ExcludeKeywords,
                configuration.SearchFilter.AiFilteringEnabled,
                configuration.SearchFilter.AiFilteringInstructions,
                configuration.SearchFilter.AiFilteringThreshold);
        }
        else if (configuration.SearchFilter != null)
        {
            // Remove SearchFilter if null is passed
            dbContext.SearchFilters.Remove(configuration.SearchFilter);
        }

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
            configuration.CreatedAt,
            searchFilterDto);

        return Results.Ok(response);
    }
}
