#pragma once

#include "CoreMinimal.h"
#include "DefaultParams.generated.h"

USTRUCT(BlueprintType)
struct FDefaultParams
{
	GENERATED_BODY()

	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString gameid;
	
	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString userid;
};