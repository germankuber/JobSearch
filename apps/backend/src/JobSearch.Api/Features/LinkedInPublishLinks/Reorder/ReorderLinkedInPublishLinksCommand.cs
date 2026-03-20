using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Reorder;

public record ReorderLinkedInPublishLinksCommand(
    Guid ConfigurationId,
    List<Guid> LinkIds) : IRequest<IResult>;
