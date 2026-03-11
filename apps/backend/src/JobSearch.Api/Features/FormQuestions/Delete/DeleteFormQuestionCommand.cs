using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.FormQuestions.Delete;

public record DeleteFormQuestionCommand(Guid Id) : IRequest<IResult>;
