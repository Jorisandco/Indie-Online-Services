using Indie_Online_Services_Back_End.Application.Abstractions;
using Indie_Online_Services_Back_End.Application.Errors;

namespace Indie_Online_Services_Back_End.Application.Chat;

public sealed record SendMessage(string Channel, string Message, Guid? ReceiverId);

public sealed record SendMessageResult(bool Delivered);

public sealed class SendMessageHandler(IChatMessagePublisher publisher)
    : IHandler<SendMessage, SendMessageResult>
{
    public async Task<SendMessageResult> HandleAsync(
        SendMessage request,
        RpcCallContext context,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Channel) ||
            string.IsNullOrWhiteSpace(request.Message))
        {
            throw new AppValidationException("channel and message are required");
        }

        if (!context.Game.Gamechat.AllowedChannels.Contains(request.Channel))
        {
            throw new AppValidationException($"Channel '{request.Channel}' is not allowed");
        }

        await publisher.PublishAsync(
            context,
            request.Channel,
            request.ReceiverId,
            request.Message,
            ct);

        return new SendMessageResult(Delivered: true);
    }
}
