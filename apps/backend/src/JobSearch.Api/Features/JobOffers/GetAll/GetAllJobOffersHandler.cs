using JobSearch.Api.Interfaces;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.JobOffers.GetAll;

public class GetAllJobOffersHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAllJobOffersQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAllJobOffersQuery request, CancellationToken cancellationToken)
    {
        var query = dbContext.JobOffers
            .Include(j => j.JobAlertConfiguration)
            .Include(j => j.JobAlertProvider)
            .AsQueryable();

        // Apply filters
        if (request.ConfigurationId.HasValue)
        {
            query = query.Where(j => j.JobAlertConfigurationId == request.ConfigurationId.Value);
        }

        if (request.Status.HasValue)
        {
            query = query.Where(j => j.Status == request.Status.Value);
        }

        if (request.MinScore.HasValue)
        {
            query = query.Where(j => j.ScorePercentage >= request.MinScore.Value);
        }

        if (request.MaxScore.HasValue)
        {
            query = query.Where(j => j.ScorePercentage <= request.MaxScore.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.TitleFilter))
        {
            query = query.Where(j => j.Title.ToLower().Contains(request.TitleFilter.ToLower()));
        }

        // Get total count for pagination
        var totalCount = await query.CountAsync(cancellationToken);

        // Apply pagination
        var jobOffers = await query
            .OrderByDescending(j => j.FetchedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(j => new JobOfferDto(
                j.Id,
                j.Title,
                j.Url,
                j.RawContent,
                j.Source,
                j.Status,
                j.ScorePercentage,
                j.AiReasoning,
                j.FetchedAt,
                j.ProcessedAt,
                j.JobAlertConfigurationId,
                j.JobAlertConfiguration.Name,
                j.JobAlertProviderId,
                j.JobAlertProvider.Name.ToString()))
            .ToListAsync(cancellationToken);

        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

        var response = new GetAllJobOffersResponse(
            jobOffers,
            totalCount,
            request.Page,
            request.PageSize,
            totalPages);

        return Results.Ok(response);
    }
}
