using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.Configurations.GetAll;

public record GetAllConfigurationsQuery() : IRequest<IResult>;
