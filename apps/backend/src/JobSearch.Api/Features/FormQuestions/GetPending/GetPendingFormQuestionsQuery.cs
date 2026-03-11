using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.FormQuestions.GetPending;

public record GetPendingFormQuestionsQuery() : IRequest<IResult>;
