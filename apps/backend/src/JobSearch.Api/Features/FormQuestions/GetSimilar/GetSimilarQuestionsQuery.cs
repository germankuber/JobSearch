using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.FormQuestions.GetSimilar;

public record GetSimilarQuestionsQuery(
    Guid QuestionId,
    int Threshold = 70) : IRequest<IResult>;
