using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.TestFiltering;

public record TestJobAlertFilteringCommand(
    string JobPostingText,
    string AiFilteringPrompt,
    int Threshold = 70) : IRequest<IResult>;
