using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Reorder;

public record ReorderLinkedInPublishLinksCommand(
    Guid ConfigurationId,
    List<Guid> LinkIds) : IRequest<IResult>;
