namespace JobSearch.Api.Interfaces;

public interface IRequest<out TResponse> : SlimMessageBus.IRequest<TResponse>;
