#pragma once

#include "CoreMinimal.h"
#include "Dom/JsonObject.h"
#include "Serialization/JsonSerializer.h"
#include "JsonRpc.generated.h"

USTRUCT()
struct FJsonRpc
{
	GENERATED_BODY()

	FString JsonRpc = TEXT("2.0");

	UPROPERTY()
	FString Method;
	
	TSharedPtr<FJsonObject> Params;
	TOptional<int32> Id;           

	FString ToJsonString(bool bPretty = false) const
	{
		TSharedRef<FJsonObject> Root = MakeShared<FJsonObject>();
		Root->SetStringField(TEXT("jsonrpc"), JsonRpc);
		Root->SetStringField(TEXT("method"), Method);

		if (Params.IsValid())
		{
			Root->SetObjectField(TEXT("params"), Params.ToSharedRef());
		}

		if (Id.IsSet())
		{
			Root->SetNumberField(TEXT("id"), Id.GetValue());
		}

		FString Output;
		if (bPretty)
		{
			auto Writer = TJsonWriterFactory<TCHAR, TPrettyJsonPrintPolicy<TCHAR>>::Create(&Output);
			FJsonSerializer::Serialize(Root, Writer);
		}
		else
		{
			auto Writer = TJsonWriterFactory<TCHAR, TCondensedJsonPrintPolicy<TCHAR>>::Create(&Output);
			FJsonSerializer::Serialize(Root, Writer);
		}
		return Output;
	}
};