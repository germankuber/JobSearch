using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.AppliedJobs.Cancel;

public record CancelAppliedJobCommand(Guid Id) : IRequest<IResult>;
