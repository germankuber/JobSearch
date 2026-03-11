namespace JobSearch.Api.Interfaces;

public interface IRequestHandler<in TRequest, TResponse> : SlimMessageBus.IRequestHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>;
