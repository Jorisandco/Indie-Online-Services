#pragma once

#include "CoreMinimal.h"
#include "Enums/WebSocketType.h"
#include "Enums/WebSocketFunction.h"
#include "WebSocketStructure.generated.h"


USTRUCT(BlueprintType)
struct FWebSocketStructure
{
	GENERATED_BODY()

	UPROPERTY(BlueprintReadOnly, Category = "Websocket | Data")
	FString currentChannel;
	UPROPERTY(BlueprintReadOnly, Category = "Websocket | Data")
	FString RecieverId;
	UPROPERTY(BlueprintReadOnly, Category = "Websocket | Data")
	EWebSocketType Type;
	UPROPERTY(BlueprintReadOnly, Category = "Websocket | Data")
	EWebSocketFunction Function;
	UPROPERTY(BlueprintReadOnly, Category = "Websocket | Data")
	FString MessageData;
};
