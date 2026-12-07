#include "Subsystems/WebSocketSubsystem.h"
#include "Subsystems/IndieOnlineCoreSubsystem.h"
#include "Structures/WebSocketStructure.h"
#include "WebSocketsModule.h"
#include "IndieOnlineServicesSettings.h"
#include "JsonUtilities.h"
#include "Modules/ModuleManager.h"

void UWebSocketSubSystem::Initialize(FSubsystemCollectionBase& Collection) {
	Super::Initialize(Collection);

	SubSystemHandlers = NewObject<UWebSocketSubSystemHandlers>(this);
	SubSystemHandlers->Init(this);
}

void UWebSocketSubSystem::Deinitialize()
{
	Disconnect();
	Super::Deinitialize();
}

void UWebSocketSubSystem::Connect() {
	const FString& ConnectionString = SubSystemHandlers->GetWebSocketAdress();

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
						WeakThis->SubSystemHandlers->HandleConnected();
					}
				});
		});

	WebSocket->OnConnectionError().AddLambda([WeakThis](const FString& Error)
		{
			AsyncTask(ENamedThreads::GameThread, [WeakThis, Error]()
				{
					if (WeakThis.IsValid())
					{
						WeakThis->SubSystemHandlers->HandleConnectionError(Error);
					}
				});
		});

	WebSocket->OnClosed().AddLambda([WeakThis](int32 StatusCode, const FString& Reason, bool bWasClean)
		{
			AsyncTask(ENamedThreads::GameThread, [WeakThis, StatusCode, Reason, bWasClean]()
				{
					if (WeakThis.IsValid())
					{
						WeakThis->SubSystemHandlers->HandleClosed(StatusCode, Reason, bWasClean);
					}
				});
		});

	WebSocket->OnMessage().AddLambda([WeakThis](const FString& MessageString)
		{
			AsyncTask(ENamedThreads::GameThread, [WeakThis, MessageString]()
				{
					if (WeakThis.IsValid())
					{
						WeakThis->SubSystemHandlers->BroadCastMessage(MessageString);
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
