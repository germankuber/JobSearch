using SlimMessageBus;

namespace JobSearch.Api.Interfaces;

public class MediatorDispatcher(IMessageBus messageBus) : IDispatcher
{
    public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default) =>
        messageBus.Send<TResponse, SlimMessageBus.IRequest<TResponse>>(request, cancellationToken: cancellationToken);
}
