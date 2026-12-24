#pragma once

#include "CoreMinimal.h"
#include "ErrorParams.generated.h"

USTRUCT(BlueprintType)
struct FErrorParams
{
	GENERATED_BODY()

	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	int32 Code;
	
	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString Message;
};