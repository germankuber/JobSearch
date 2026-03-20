using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.AppliedJobs.GetById;

public record GetAppliedJobByIdQuery(Guid Id) : IRequest<IResult>;
