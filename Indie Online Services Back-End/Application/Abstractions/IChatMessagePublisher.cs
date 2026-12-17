namespace Indie_Online_Services_Back_End.Application.Abstractions;

public interface IChatMessagePublisher
{
    Task PublishAsync(
        RpcCallContext sender,
        string channel,
        Guid? receiverId,
        string message,
        CancellationToken ct);
}
