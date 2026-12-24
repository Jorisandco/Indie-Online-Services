#pragma once

#include "CoreMinimal.h"
#include "Subsystems/GameInstanceSubsystem.h"
#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "IWebSocket.h"
#include "Structures/WebSocketStructure.h"
#include "FunctionLibrary/CommonHandlerFunctionLibrary.h"
#include "Enums/WebSocketChannels.h"
#include "Enums/WebSocketFunction.h"
#include "HandlerClasses/WebSocketSubSystemHandlers.h"
#include "WebSocketSubsystem.generated.h"

DECLARE_DYNAMIC_MULTICAST_DELEGATE_OneParam(FOnWebSocketMessage, const FWebSocketStructure&, Message);

UCLASS(Blueprintable)
class UWebSocketSubSystem : public UGameInstanceSubsystem
{
	GENERATED_BODY()

public:
	virtual void Initialize(FSubsystemCollectionBase& Collection) override;
	virtual void Deinitialize() override;

	UFUNCTION(BlueprintCallable, Category = "Websockets | Connection")
	void Connect();
	UFUNCTION(BlueprintCallable, Category = "Websockets | Connection")
	void Disconnect();

	UFUNCTION(BlueprintCallable, Category = "Websockets | Connection")
	void SendChatMessage(const EWebSocketChannels Channel, const EWebSocketFunction Functionality,const FString& Message, const FString& ReceiverId);

	//delegates 
	UPROPERTY(BlueprintAssignable, Category = "Websockets | Messages")
	FOnWebSocketMessage OnMessage;
private:
	TSharedPtr<IWebSocket> WebSocket;
	
	UPROPERTY()
	UWebSocketSubSystemHandlers* SubSystemHandlers = nullptr;
};