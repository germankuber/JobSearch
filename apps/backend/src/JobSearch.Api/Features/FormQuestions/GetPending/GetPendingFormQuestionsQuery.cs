using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.GetPending;

public record GetPendingFormQuestionsQuery() : IRequest<IResult>;
