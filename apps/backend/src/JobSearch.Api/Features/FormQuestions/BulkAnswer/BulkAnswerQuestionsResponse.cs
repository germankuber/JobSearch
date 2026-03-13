namespace JobSearch.Api.Features.FormQuestions.BulkAnswer;

public record BulkAnswerQuestionsResponse(
    int TotalRequested,
    int TotalUpdated,
    List<Guid> UpdatedQuestionIds);
