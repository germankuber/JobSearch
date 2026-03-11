using JobSearch.Application.DTOs;
using JobSearch.Application.Interfaces;

namespace JobSearch.Application.Services;

public sealed class HelloService : IHelloService
{
    public HelloWorldResponse GetHelloWorld()
    {
        return new HelloWorldResponse(
            Message: "Hello World from .NET!",
            Timestamp: DateTime.UtcNow
        );
    }
}
