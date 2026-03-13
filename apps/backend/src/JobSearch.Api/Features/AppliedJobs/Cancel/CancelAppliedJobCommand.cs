using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.AppliedJobs.Cancel;

public record CancelAppliedJobCommand(Guid Id) : IRequest<IResult>;
