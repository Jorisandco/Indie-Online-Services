#pragma once

#include "CoreMinimal.h"
#include "Enums/WebSocketType.h"
#include "Enums/WebSocketFunction.h"
#include "WebSocketStructure.generated.h"


USTRUCT(BlueprintType)
struct FWebSocketStructure
{
	GENERATED_BODY()

	UPROPERTY(BlueprintReadWrite, Category = "Websocket | Data")
	FString currentChannel;
	UPROPERTY(BlueprintReadWrite, Category = "Websocket | Data")
	FString RecieverId;
	UPROPERTY(BlueprintReadWrite, Category = "Websocket | Data")
	EWebSocketType Type;
	UPROPERTY(BlueprintReadWrite, Category = "Websocket | Data")
	EWebSocketFunction Function;
	UPROPERTY(BlueprintReadWrite, Category = "Websocket | Data")
	FString MessageData;
};
