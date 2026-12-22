#pragma once

#include "CoreMinimal.h"
#include "AcceptFriendRequestParams.generated.h"

USTRUCT(BlueprintType)
struct FAcceptFriendRequestParams
{
	GENERATED_BODY()

	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString gameid;
	
	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString userid;

	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString requesterid;
};