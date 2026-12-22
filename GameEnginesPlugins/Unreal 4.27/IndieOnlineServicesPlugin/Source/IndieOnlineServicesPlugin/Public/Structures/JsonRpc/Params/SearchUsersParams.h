#pragma once

#include "CoreMinimal.h"
#include "SearchUsersParams.generated.h"

USTRUCT(BlueprintType)
struct FSearchUsersParams
{
	GENERATED_BODY()

	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString gameid;
	
	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString userid;

	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString searchusersparams;
};