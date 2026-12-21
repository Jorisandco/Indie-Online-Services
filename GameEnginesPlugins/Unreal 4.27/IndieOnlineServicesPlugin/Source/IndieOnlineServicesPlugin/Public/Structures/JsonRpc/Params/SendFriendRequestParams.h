#pragma once

#include "CoreMinimal.h"
#include "SendFriendRequestParams.generated.h"

USTRUCT(BlueprintType)
struct FSendFriendRequestParams
{
	GENERATED_BODY()

	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString gameid;
	
	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString userid;

	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString adresseeid;
};