using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.Providers.GetAll;

public class GetAllProvidersHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAllProvidersQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAllProvidersQuery request, CancellationToken cancellationToken)
    {
        var providers = await dbContext.Providers
            .OrderBy(p => p.Name)
            .Select(p => new ProviderDto(
                p.Id,
                p.Name,
                p.Description,
                p.CreatedAt))
            .ToListAsync(cancellationToken);

        return Results.Ok(new GetAllProvidersResponse(providers));
    }
}
