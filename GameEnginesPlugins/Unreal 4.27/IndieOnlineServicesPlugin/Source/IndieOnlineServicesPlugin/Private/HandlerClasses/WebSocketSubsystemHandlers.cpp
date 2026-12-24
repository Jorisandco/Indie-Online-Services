#include "HandlerClasses/WebSocketSubSystemHandlers.h"
#include "Subsystems/WebSocketSubsystem.h"
#include "Structures/WebSocketStructure.h"
#include "FunctionLibrary/CommonHandlerFunctionLibrary.h"
#include "IndieOnlineServicesSettings.h"
#include "Structures/JsonRpc/Params/WebSocketParams.h"
#include "FunctionLibrary/JsonParserFunctions.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"

void UWebSocketSubSystemHandlers::Init(UWebSocketSubSystem* InOwnerSubsystem)
{
	OwnerSubsystem = InOwnerSubsystem;
}

FString UWebSocketSubSystemHandlers::GetWebSocketAdress() const
{
	if (!OwnerSubsystem)
	{
		return TEXT("");
	}

	FString ConnectionStringAdress = GetDefault<UIndieOnlineServicesSettings>()->BackendBaseUrl;
	const FString GameId = GetDefault<UIndieOnlineServicesSettings>()->GameId;
	FString PlayerId;

	if (!UCommonHandlerFunctionLibrary::TryGetActiveUserId(PlayerId, OwnerSubsystem))
	{
		return TEXT("");
	}

	const bool bRemovedHttps = ConnectionStringAdress.RemoveFromStart(TEXT("https://"), ESearchCase::IgnoreCase);
	const bool bRemovedHttp = ConnectionStringAdress.RemoveFromStart(TEXT("http://"), ESearchCase::IgnoreCase);
	ConnectionStringAdress.RemoveFromStart(TEXT("/"), ESearchCase::IgnoreCase);

	if (!bRemovedHttp && !bRemovedHttps)
	{
		return TEXT("");
	}

	const TCHAR* WsService = bRemovedHttps ? TEXT("wss") : TEXT("ws");
	return FString::Printf(TEXT("%s://%s/ws/%s/%s"), WsService, *ConnectionStringAdress, *GameId, *PlayerId);
}

void UWebSocketSubSystemHandlers::DisconnectFromServer()
{
	if (!OwnerSubsystem)
	{
		return;
	}

	OwnerSubsystem->Disconnect();
}

void UWebSocketSubSystemHandlers::HandleConnected()
{
	UE_LOG(LogTemp, Log, TEXT("WebSocket connected."));
}

void UWebSocketSubSystemHandlers::HandleConnectionError(const FString& Error)
{
	UE_LOG(LogTemp, Error, TEXT("WebSocket connection error: %s"), *Error);
}

void UWebSocketSubSystemHandlers::HandleClosed(int32 StatusCode, const FString& Reason, bool bWasClean)
{
	UE_LOG(LogTemp, Warning, TEXT("WebSocket closed (Code: %d, Clean: %s, Reason: %s)"),
		StatusCode, bWasClean ? TEXT("true") : TEXT("false"), *Reason);
}

void UWebSocketSubSystemHandlers::BroadCastMessage(const FString& MessageString)
{
	if (!OwnerSubsystem)
	{
		return;
	}

	FString rpc;
	bool IsValidRpc = UJsonParserFunctions::ValidateJsonRpc(*MessageString, rpc);
	if (!IsValidRpc) {
		UE_LOG(LogTemp, Warning, TEXT("Failed to validate Websocket JsonRpc: %s"), *MessageString);
		return;
	}

	const TSharedPtr<FJsonObject> MessageValues = UCommonHandlerFunctionLibrary::ValidateJSONString(*rpc);
	if (!MessageValues.IsValid())
	{
		return;
	}

	FWebSocketStructure Message;
	MessageValues->TryGetStringField(TEXT("Message"), Message.MessageData);

	int32 RawType = 0;

	int32 RawFunction = 0;
	if (MessageValues->TryGetNumberField(TEXT("Function"), RawFunction))
	{
		Message.Method = static_cast<EWebSocketFunction>(RawFunction);
	}

	OwnerSubsystem->OnMessage.Broadcast(Message);
}

FString UWebSocketSubSystemHandlers::GetChannel(const EWebSocketChannels& Channel) {
	switch (Channel)
	{
	case EWebSocketChannels::All:
		return "all";
	case EWebSocketChannels::Team:
		return "team";
	case EWebSocketChannels::Party:
		return "party";
	case EWebSocketChannels::DirectMessage:
		return "directmessage";
	default:
		return "all";
	}
}