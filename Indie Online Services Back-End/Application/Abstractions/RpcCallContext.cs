using Indie_Online_Services_Back_End.Settings;

namespace Indie_Online_Services_Back_End.Application.Abstractions;

public sealed record RpcCallContext(
    Guid UserId,
    string DisplayName,
    GameSpecificSettings Game,
    Guid SessionId,
    Guid PartyId,
    string? Team);
