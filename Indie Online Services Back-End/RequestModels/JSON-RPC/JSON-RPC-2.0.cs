using Indie_Online_Services_Back_End.RequestModels.JSON_RPC;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Indie_Online_Services_Back_End.RequestModels
{
	public sealed record JsonRpcResponse<T>(
		[property: JsonPropertyName("jsonrpc")] string JsonRpc = "2.0",
		[property: JsonPropertyName("result")] T? Result = default,
		[property: JsonPropertyName("error")] JsonRpcError? Error = null,
		[property: JsonPropertyName("id")] JsonElement? Id = null)
	{
		public static JsonRpcResponse<T> Ok(T result, JsonElement? id = null) =>
			new(JsonRpc: "2.0", Result: result, Error: null, Id: id);

		public static JsonRpcResponse<object?> Fail(int code, string message, JsonElement? id = null, object? data = null) =>
			new(JsonRpc: "2.0", Result: null, Error: new JsonRpcError(code, message, data), Id: id);
	}
}
