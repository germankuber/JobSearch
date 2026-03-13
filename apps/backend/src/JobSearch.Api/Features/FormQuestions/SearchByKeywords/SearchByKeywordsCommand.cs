using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.FormQuestions.SearchByKeywords;

public record SearchByKeywordsCommand(
    List<string> Keywords,
    Guid? ExcludeQuestionId = null,
    int Threshold = 70) : IRequest<IResult>;
