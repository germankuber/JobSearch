using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.GetByConfiguration;

public static class Endpoint
{
    public static void MapGetProcessesByConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations/{configurationId:guid}/processes",
            async (
                Guid configurationId,
                ProcessStatus? status,
                int? pageNumber,
                int? pageSize,
                IDispatcher dispatcher) =>
                await dispatcher.Send(new GetProcessesByConfigurationQuery(
                    configurationId,
                    status,
                    pageNumber ?? 1,
                    pageSize ?? 10)))
            .WithName(nameof(ProcessesEndpointNames.GetProcessesByConfiguration))
            .WithTags(nameof(ProcessesTags.Processes))
            .Produces<GetProcessesByConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}
