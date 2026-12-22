#pragma once

#include "CoreMinimal.h"

struct FJsonRpcSuccess
{
	FString JsonRpc;
	TSharedPtr<FJsonObject> Result;
	TOptional<int32> Id;
};