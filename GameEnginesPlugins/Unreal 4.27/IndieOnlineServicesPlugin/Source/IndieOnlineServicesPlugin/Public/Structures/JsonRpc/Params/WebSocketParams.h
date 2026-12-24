#pragma once

#include "CoreMinimal.h"
#include "WebSocketParams.generated.h"

USTRUCT(BlueprintType)
struct FWebSocketParams
{
	GENERATED_BODY()

	UPROPERTY()
	FString Channel;
	UPROPERTY()
	FString RecieverId;
	UPROPERTY()
	FString SenderId;
	UPROPERTY()
	FString Message;
};