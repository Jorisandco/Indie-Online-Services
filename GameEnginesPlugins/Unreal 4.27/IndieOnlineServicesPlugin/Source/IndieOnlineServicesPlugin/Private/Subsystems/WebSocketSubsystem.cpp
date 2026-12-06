#include "Subsystems/WebSocketSubsystem.h"
#include "Subsystems/IndieOnlineCoreSubsystem.h"
#include "Structures/WebSocketStructure.h"
#include "WebSocketsModule.h"
#include "IndieOnlineServicesSettings.h"
#include "JsonUtilities.h"
#include "Modules/ModuleManager.h"

FString UWebSocketSubSystem::GetWebSocketAdress() {
	FString ConnectionStringAdress = GetDefault<UIndieOnlineServicesSettings>()->BackendBaseUrl;
	FString GameId = GetDefault<UIndieOnlineServicesSettings>()->GameId;
	FString PlayerId = FString();

	if (!TryGetActiveUserId(PlayerId)) return "";

	ConnectionStringAdress.RemoveFromStart(TEXT("/"), ESearchCase::IgnoreCase);
	bool removedhttps = ConnectionStringAdress.RemoveFromStart(TEXT("https://"), ESearchCase::IgnoreCase);
	bool removedhttp = ConnectionStringAdress.RemoveFromStart(TEXT("http://"), ESearchCase::IgnoreCase);

	if (!removedhttp && !removedhttps) return "";

	FString wsService = removedhttps ? "wss" :"ws";

	return FString::Printf(TEXT("%s://%s/ws/%s/%s"), *wsService, *ConnectionStringAdress, *GameId, *PlayerId);
}

void UWebSocketSubSystem::SendChatMessage(const FWebSocketStructure& message) {
	if (!WebSocket.IsValid()) return;
	if (!WebSocket->IsConnected()) return;

	FString JsonString;
	if (!FJsonObjectConverter::UStructToJsonObjectString(message, JsonString))
	{
		UE_LOG(LogTemp, Error, TEXT("Failed to serialize FWebSocketStructure to JSON."));
		return;
	}

	WebSocket->Send(JsonString);
}

void UWebSocketSubSystem::Connect() {
	const FString& ConnectionString = GetWebSocketAdress();

	if (ConnectionString == "") {
		UE_LOG(LogTemp, Error, TEXT("Connection String Doesn't exist"));
		return;
	}

	if (!FModuleManager::Get().IsModuleLoaded(TEXT("WebSockets"))) {
		FModuleManager::Get().LoadModule(TEXT("WebSockets"));
	}

	// Close any existing socket before opening a new one
	if (WebSocket.IsValid() && WebSocket->IsConnected())
	{
		WebSocket->Close();
	}

	const FString ServerProtocol = TEXT("ws"); // Use "wss" for TLS/WSS
	WebSocket = FWebSocketsModule::Get().CreateWebSocket(ConnectionString, ServerProtocol);

	if (!WebSocket.IsValid())
	{
		UE_LOG(LogTemp, Error, TEXT("Failed to create WebSocket for URL: %s"), *ConnectionString);
		return;
	}

	TWeakObjectPtr<UWebSocketSubSystem> WeakThis(this);

	WebSocket->OnConnected().AddLambda([WeakThis]()
		{
			AsyncTask(ENamedThreads::GameThread, [WeakThis]()
				{
					if (WeakThis.IsValid())
					{
						WeakThis->HandleConnected();
					}
				});
		});

	WebSocket->OnConnectionError().AddLambda([WeakThis](const FString& Error)
		{
			AsyncTask(ENamedThreads::GameThread, [WeakThis, Error]()
				{
					if (WeakThis.IsValid())
					{
						WeakThis->HandleConnectionError(Error);
					}
				});
		});

	WebSocket->OnClosed().AddLambda([WeakThis](int32 StatusCode, const FString& Reason, bool bWasClean)
		{
			AsyncTask(ENamedThreads::GameThread, [WeakThis, StatusCode, Reason, bWasClean]()
				{
					if (WeakThis.IsValid())
					{
						WeakThis->HandleClosed(StatusCode, Reason, bWasClean);
					}
				});
		});

	WebSocket->OnMessage().AddLambda([WeakThis](const FString& MessageString)
		{
			AsyncTask(ENamedThreads::GameThread, [WeakThis, MessageString]()
				{
					if (WeakThis.IsValid())
					{
						WeakThis->ValidateMessage(MessageString);
					}
				});
		});

	WebSocket->Connect();
}

void UWebSocketSubSystem::Disconnect() {
	if (!WebSocket.IsValid())
	{
		return;
	}

	if (WebSocket->IsConnected())
	{
		WebSocket->Close(1000, TEXT("Client disconnecting"));
	}

	WebSocket.Reset();
}

// ConnectionHandlers

void UWebSocketSubSystem::DisconnectFromServer()
{
	if (WebSocket.IsValid())
	{
		WebSocket->Close();
		WebSocket.Reset();
	}
}

void UWebSocketSubSystem::HandleConnected()
{
	UE_LOG(LogTemp, Log, TEXT("WebSocket connected."));
}

void UWebSocketSubSystem::HandleConnectionError(const FString& Error)
{
	UE_LOG(LogTemp, Error, TEXT("WebSocket connection error: %s"), *Error);
}

void UWebSocketSubSystem::HandleClosed(int32 StatusCode, const FString& Reason, bool bWasClean)
{
	UE_LOG(LogTemp, Warning, TEXT("WebSocket closed (Code: %d, Clean: %s, Reason: %s)"),
		StatusCode, bWasClean ? TEXT("true") : TEXT("false"), *Reason);
}

// handle messages 
void UWebSocketSubSystem::ValidateMessage(const FString& MessageString) {
	const TSharedRef<TJsonReader<>> Reader = TJsonReaderFactory<>::Create(MessageString);
	TSharedPtr<FJsonValue> JsonValue;

	if (!FJsonSerializer::Deserialize(Reader, JsonValue) || !JsonValue.IsValid())
	{
		UE_LOG(LogTemp, Warning, TEXT("Failed to deserialize WebSocket JSON: %s"), *MessageString);
		return;
	}

	if (JsonValue->Type != EJson::Object)
	{
		UE_LOG(LogTemp, Warning, TEXT("WebSocket JSON root is not an object: %s"), *MessageString);
		return;
	}

	const TSharedPtr<FJsonObject> MessageObj = JsonValue->AsObject();
	if (!MessageObj.IsValid())
	{
		UE_LOG(LogTemp, Warning, TEXT("Failed to convert WebSocket JSON value to FJsonObject: %s"), *MessageString);
		return;
	}

	const FWebSocketStructure ParsedMessage = ParseMessage(MessageObj);

	OnMessage.Broadcast(ParsedMessage);
}

FWebSocketStructure UWebSocketSubSystem::ParseMessage(const TSharedPtr<FJsonObject>& MessageValues) {
	FWebSocketStructure Message;

	if (!MessageValues.IsValid()) {
		return Message;
	}

	MessageValues->TryGetStringField(TEXT("currentChannel"), Message.currentChannel);
	MessageValues->TryGetStringField(TEXT("MessageData"), Message.MessageData);

	int32 RawType = 0;
	if (MessageValues->TryGetNumberField(TEXT("Type"), RawType))
	{
		Message.Type = static_cast<EWebSocketType>(RawType);
	}

	int32 RawFunction = 0;
	if (MessageValues->TryGetNumberField(TEXT("Function"), RawFunction))
	{
		Message.Function = static_cast<EWebSocketFunction>(RawFunction);
	}

	return Message;
}

bool UWebSocketSubSystem::TryGetActiveUserId(FString& OutUserId) const
{
	OutUserId.Reset();

	const UGameInstance* GameInstance = GetGameInstance();
	const UIndieOnlineCoreSubsystem* CoreSubsystem = GameInstance
		? GameInstance->GetSubsystem<UIndieOnlineCoreSubsystem>()
		: nullptr;

	if (!CoreSubsystem)
	{
		UE_LOG(LogTemp, Warning, TEXT("WebSocketSubSystem: CoreSubsystem is null."));
		return false;
	}

	OutUserId = CoreSubsystem->GetCurrentUserId();
	if (OutUserId.IsEmpty())
	{
		UE_LOG(LogTemp, Warning, TEXT("WebSocketSubSystem: CurrentUserId is empty."));
		return false;
	}

	return true;
}



void UWebSocketSubSystem::Deinitialize()
{
	Disconnect();
	Super::Deinitialize();
}