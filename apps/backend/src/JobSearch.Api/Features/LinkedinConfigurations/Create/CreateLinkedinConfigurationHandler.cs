using JobSearch.Api.Interfaces;
using JobSearch.Data;
using JobSearch.Data.Models;
using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Features.LinkedinConfigurations.Create;

public class CreateLinkedinConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CreateLinkedinConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(CreateLinkedinConfigurationCommand request, CancellationToken cancellationToken)
    {
        // Create the base Configuration
        var configuration = new ConfigurationEntity
        {
            Id = Guid.NewGuid(),
            ProviderId = ProviderIds.LinkedIn,
            Name = request.Name,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow
        };

        // Create the LinkedIn-specific configuration
        var linkedinConfiguration = new LinkedinConfiguration
        {
            Id = Guid.NewGuid(),
            ConfigurationId = configuration.Id,
            Title = request.Title,
            Skill = request.Skill,
            Company = request.Company,
            City = request.City,
            Country = request.Country,
            EasyApply = request.EasyApply,
            MaxNeedsAnswersBeforeStop = request.MaxNeedsAnswersBeforeStop
        };

        dbContext.Configurations.Add(configuration);
        dbContext.LinkedinConfigurations.Add(linkedinConfiguration);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CreateLinkedinConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            linkedinConfiguration.Title,
            linkedinConfiguration.Skill,
            linkedinConfiguration.Company,
            linkedinConfiguration.City,
            linkedinConfiguration.Country,
            linkedinConfiguration.EasyApply,
            linkedinConfiguration.MaxNeedsAnswersBeforeStop,
            configuration.CreatedAt);

        return Results.Created($"/api/linkedin-configurations/{configuration.Id}", response);
    }
}
