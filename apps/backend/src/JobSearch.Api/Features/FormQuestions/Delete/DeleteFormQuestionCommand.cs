using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.Delete;

public record DeleteFormQuestionCommand(Guid Id) : IRequest<IResult>;
