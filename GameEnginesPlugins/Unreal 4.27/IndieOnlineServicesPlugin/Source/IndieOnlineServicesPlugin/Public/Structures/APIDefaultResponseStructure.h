#pragma once

#include "CoreMinimal.h"
#include "APIDefaultResponseStructure.generated.h"

USTRUCT(BlueprintType)
struct FAPIDefaultResponseStructure
{
	GENERATED_BODY()

	UPROPERTY(BlueprintReadOnly, Category = "Response")
	FString Message;

	UPROPERTY(BlueprintReadOnly, Category = "Response")
	bool bSuccess = false;
};