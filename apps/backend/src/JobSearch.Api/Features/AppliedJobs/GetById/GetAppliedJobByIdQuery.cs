using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.AppliedJobs.GetById;

public record GetAppliedJobByIdQuery(Guid Id) : IRequest<IResult>;
