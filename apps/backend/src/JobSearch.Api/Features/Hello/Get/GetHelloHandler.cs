using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.Hello.Get;

public class GetHelloHandler(IStructuredLogger<GetHelloHandler> logger)
    : IRequestHandler<GetHelloQuery, IResult>
{
    public Task<IResult> OnHandle(GetHelloQuery request, CancellationToken cancellationToken)
    {
        logger.LogInformationEvent(
            "Hello",
            "get_hello_requested",
            ("timestamp", DateTime.UtcNow));

        var response = new GetHelloResponse(
            Message: "Hello World from .NET 10!",
            Timestamp: DateTime.UtcNow);

        logger.LogInformationEvent(
            "Hello",
            "get_hello_completed",
            ("message", response.Message));

        return Task.FromResult(Results.Ok(response));
    }
}
