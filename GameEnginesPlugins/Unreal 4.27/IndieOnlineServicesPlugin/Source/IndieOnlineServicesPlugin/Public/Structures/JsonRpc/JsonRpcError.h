#pragma once

#include "CoreMinimal.h"
#include "JsonRpcError.generated.h"

USTRUCT()
struct FJsonRpcError
{
	GENERATED_BODY()

	FString JsonRpc;
	TSharedPtr<FJsonObject> Result;
	TOptional<int32> Id;
};