using System.Text.Json;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.RequestModels
{
	public sealed record JsonRpcRequest(
		[property: JsonPropertyName("jsonrpc")] string JsonRpc,
		[property: JsonPropertyName("method")] string Method,
		[property: JsonPropertyName("params")] JsonElement? Params,
		[property: JsonPropertyName("id")] JsonElement? Id
	);

    public sealed record JsonRpcResponse
    {
        [JsonPropertyName("jsonrpc")]
        public string JsonRpc { get; init; } = "2.0";

        [JsonPropertyName("id")]
        public JsonElement? Id { get; init; }

        [JsonPropertyName("result")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public object? Result { get; init; }

        [JsonPropertyName("error")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public JsonRpcError? Error { get; init; }

        public static JsonRpcResponse Success(JsonElement? id, object? result) =>
            new() { Id = id, Result = result };

        public static JsonRpcResponse Failure(JsonElement? id, JsonRpcError error) =>
            new() { Id = id, Error = error };
    }

    public sealed record JsonRpcNotification(
		[property: JsonPropertyName("jsonrpc")] string JsonRpc,
		[property: JsonPropertyName("method")] string Method,
		[property: JsonPropertyName("params")] object? Params
	);

	public sealed record JsonRpcError(
		[property: JsonPropertyName("code")] int Code,
		[property: JsonPropertyName("message")] string Message,
		[property: JsonPropertyName("data")] object? Data = null
	);

	// Example method-specific params & push payload
	public sealed record SendChatParams(string Channel, string Message, Guid? ReceiverId);

	public sealed record ChatMessageReceivedParams(
		string Channel,
		Guid SenderId,
		string SenderName,
		string Message
	);

	public sealed record SetPartyGameModeParams(Guid PartyId, string GameMode);

	public sealed record PartyGameModeChangedParams(
		Guid PartyId,
		string GameMode,
		Guid ChangedByUserId
	);

	public sealed record PresenceChangedParams(Guid UserId, string DisplayName, bool IsOnline);

	public static class RpcErrorCodes
	{
		public const int ParseError = -32700;
		public const int InvalidRequest = -32600;
		public const int MethodNotFound = -32601;
		public const int InvalidParams = -32602;
		public const int InternalError = -32603;
		public const int Forbidden = -32001;
	}

    public sealed record RpcHandlerDescriptor(string MethodName, Type HandlerType);

    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class RpcMethodAttribute(string name) : Attribute
    {
        public string Name { get; } = name;
    }
}
