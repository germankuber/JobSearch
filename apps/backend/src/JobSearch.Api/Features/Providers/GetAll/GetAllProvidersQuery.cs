using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.Providers.GetAll;

public record GetAllProvidersQuery : IRequest<IResult>;
