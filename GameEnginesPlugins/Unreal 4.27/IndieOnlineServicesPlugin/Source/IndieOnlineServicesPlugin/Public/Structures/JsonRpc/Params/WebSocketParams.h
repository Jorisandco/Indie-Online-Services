#pragma once

#include "CoreMinimal.h"
#include "WebSocketParams.generated.h"

USTRUCT(BlueprintType)
struct FWebSocketParams
{
	GENERATED_BODY()

	FString Channel;
	FString RecieverId;
	FString userid;
	FString MessageData;
};