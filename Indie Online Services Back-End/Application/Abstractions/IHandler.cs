namespace Indie_Online_Services_Back_End.Application.Abstractions;

public interface IHandler<TRequest, TResponse>
{
    Task<TResponse> HandleAsync(
        TRequest request,
        RpcCallContext context,
        CancellationToken ct);
}
