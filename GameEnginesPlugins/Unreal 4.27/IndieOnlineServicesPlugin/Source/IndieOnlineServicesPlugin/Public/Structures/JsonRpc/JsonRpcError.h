#pragma once

#include "CoreMinimal.h"

struct FJsonRpcError
{
	FString JsonRpc;
	TSharedPtr<FJsonObject> Result;
	TOptional<int32> Id;
};