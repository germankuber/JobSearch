using JobSearch.Api.Interfaces;
using JobSearch.Data;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.LinkedinConfigurations.Create;

public class CreateLinkedinConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CreateLinkedinConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(CreateLinkedinConfigurationCommand request, CancellationToken cancellationToken)
    {
        var configuration = new LinkedinConfiguration
        {
            Id = Guid.NewGuid(),
            ProviderId = ProviderIds.LinkedIn,
            Name = request.Name,
            Description = request.Description,
            Title = request.Title,
            Skill = request.Skill,
            Company = request.Company,
            City = request.City,
            Country = request.Country,
            EasyApply = request.EasyApply,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.LinkedinConfigurations.Add(configuration);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CreateLinkedinConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            configuration.Title,
            configuration.Skill,
            configuration.Company,
            configuration.City,
            configuration.Country,
            configuration.EasyApply,
            configuration.CreatedAt);

        return Results.Created($"/api/linkedin-configurations/{configuration.Id}", response);
    }
}
