#pragma once

#include "CoreMinimal.h"
#include "JsonRpcError.generated.h"

USTRUCT()
struct FJsonRpcError
{
	GENERATED_BODY()

	FString JsonRpc;
	TSharedPtr<FJsonObject> Error;
	TOptional<int32> Id;
};