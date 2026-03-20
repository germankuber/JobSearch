using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.SearchByKeywords;

public record SearchByKeywordsCommand(
    List<string> Keywords,
    Guid? ExcludeQuestionId = null,
    int Threshold = 70) : IRequest<IResult>;
