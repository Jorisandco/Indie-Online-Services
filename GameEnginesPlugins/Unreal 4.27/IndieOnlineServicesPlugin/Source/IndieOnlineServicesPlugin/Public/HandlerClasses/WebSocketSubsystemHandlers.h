#pragma once

#include "CoreMinimal.h"
#include "UObject/NoExportTypes.h"
#include "Enums/WebSocketChannels.h"
#include "WebSocketSubSystemHandlers.generated.h"

class UWebSocketSubSystem;

UCLASS()
class UWebSocketSubSystemHandlers : public UObject
{
	GENERATED_BODY()

public:
	void Init(UWebSocketSubSystem* InOwnerSubsystem);
	FString GetWebSocketAdress() const;

	void BroadCastMessage(const FString& MessageString);
	void HandleConnected();
	void HandleConnectionError(const FString& Error);
	void HandleClosed(int32 StatusCode, const FString& Reason, bool bWasClean);
	void DisconnectFromServer();
	FString GetChannel(const EWebSocketChannels& Channel);

private:
	UPROPERTY()
	UWebSocketSubSystem* OwnerSubsystem = nullptr;
};