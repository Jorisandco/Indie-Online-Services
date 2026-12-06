#pragma once

#include "CoreMinimal.h"
#include "Subsystems/GameInstanceSubsystem.h"
#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "IWebSocket.h"
#include "Structures/WebSocketStructure.h"
#include "WebSocketSubsystem.generated.h"

DECLARE_DYNAMIC_MULTICAST_DELEGATE_OneParam(FOnWebSocketMessage, const FWebSocketStructure&, Message);

UCLASS(Blueprintable)
class UWebSocketSubSystem : public UGameInstanceSubsystem
{
	GENERATED_BODY()

public:
	UFUNCTION(BlueprintCallable, Category = "Websockets | Connection")
	void Connect();
	UFUNCTION(BlueprintCallable, Category = "Websockets | Connection")
	void Disconnect();

	UFUNCTION(BlueprintCallable, Category = "Websockets | Connection")
	void SendChatMessage(const FWebSocketStructure& message);

	virtual void Deinitialize() override;

	//delegates 
	UPROPERTY(BlueprintAssignable, Category = "Websockets | Messages")
	FOnWebSocketMessage OnMessage;
private:
	TSharedPtr<IWebSocket> WebSocket;

	FString GetWebSocketAdress();

	// handles
	void ValidateMessage(const FString& MessageString);
	FWebSocketStructure ParseMessage(const TSharedPtr<FJsonObject>& MessageValues);

	void HandleConnected();
	void HandleConnectionError(const FString& Error);
	void HandleClosed(int32 StatusCode, const FString& Reason, bool bWasClean);
	void HandleMessageReceived(const FString& MessageString);
	void DisconnectFromServer();
	bool TryGetActiveUserId(FString& OutUserId) const;
};