#pragma once

#include "CoreMinimal.h"
#include "FriendActionParams.generated.h"

USTRUCT(BlueprintType)
struct FFriendActionParams
{
	GENERATED_BODY()

	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString gameid;
	
	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString userid;

	UPROPERTY(BlueprintReadWrite, Category = "RpcRequest | Params")
	FString OtherUser;

	FString ToJsonString(bool bPretty = false) const
	{
		TSharedRef<FJsonObject> Root = MakeShared<FJsonObject>();
		Root->SetStringField(TEXT("jsonrpc"), userid);
		Root->SetStringField(TEXT("method"), gameid);
		Root->SetStringField(TEXT("friend"), OtherUser);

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