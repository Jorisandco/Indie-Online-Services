#pragma once

#include "CoreMinimal.h"
#include "JsonRpcSuccess.generated.h"

USTRUCT()
struct FJsonRpcSuccess
{
	GENERATED_BODY()

	FString JsonRpc;
	TSharedPtr<FJsonObject> Result;
	TOptional<int32> Id;
};