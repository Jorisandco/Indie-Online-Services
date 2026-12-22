#pragma once

#include "CoreMinimal.h"
#include "Enums/WebSocketFunction.h"
#include "WebSocketStructure.generated.h"


USTRUCT(BlueprintType)
struct FWebSocketStructure
{
	GENERATED_BODY()

	UPROPERTY(BlueprintReadWrite, Category = "Websocket | Data")
	FString Channel;
	UPROPERTY(BlueprintReadWrite, Category = "Websocket | Data")
	FString RecieverId;
	UPROPERTY(BlueprintReadWrite, Category = "Websocket | Data")
	FString SenderId;
	UPROPERTY(BlueprintReadWrite, Category = "Websocket | Data")
	EWebSocketFunction Method;
	UPROPERTY(BlueprintReadWrite, Category = "Websocket | Data")
	FString MessageData;
};
