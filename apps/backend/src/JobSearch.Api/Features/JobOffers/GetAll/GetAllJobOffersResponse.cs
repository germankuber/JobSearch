using JobSearch.Data.Models;

namespace JobSearch.Api.Features.JobOffers.GetAll;

public record GetAllJobOffersResponse(
    List<JobOfferDto> JobOffers,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);

public record JobOfferDto(
    Guid Id,
    string Title,
    string Url,
    string? RawContent,
    string Source,
    JobOfferStatus Status,
    int? ScorePercentage,
    string? AiReasoning,
    DateTime FetchedAt,
    DateTime? ProcessedAt,
    Guid ConfigurationId,
    string ConfigurationName,
    Guid ProviderId,
    string ProviderName);
