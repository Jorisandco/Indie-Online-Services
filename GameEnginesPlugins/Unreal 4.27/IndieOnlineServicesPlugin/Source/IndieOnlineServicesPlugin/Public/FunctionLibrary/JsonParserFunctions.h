#pragma once

#include "CoreMinimal.h"
#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "Structures/APIDefaultResponseStructure.h"
#include "Structures/UserInfoStruct.h"
#include "Structures/JsonRpc/Params/ErrorParams.h"
#include "Structures/JsonRpc/JsonRpcError.h"
#include "JsonParserFunctions.generated.h"

UCLASS()
class UJsonParserFunctions : public UObject
{
	GENERATED_BODY()

public:
	static FAPIDefaultResponseStructure ParseToDefaultResponse(const TSharedPtr<FJsonObject>& InfoObject);
	static TArray<FUserInfoStruct> ParseToUserDataArrayHandler(const FString& ResponseBody);
	static bool ValidateJsonRpc(const FString& ResponseBody, FString& Params);
	static FString TurnJsonObjectToString(const TSharedPtr<FJsonObject>& object);
	static FErrorParams GetErrorObjectFromString(const FString& JsonString);

	UFUNCTION(BlueprintPure, BlueprintCallable, Category = "UserData")
	static FUserInfoStruct ParseJSONStringToUserInfo(const FString& dataString);

private:
	static FUserInfoStruct ParseJSONObjectToUserInfo(const TSharedPtr<FJsonObject>& DataObject);
	static TSharedPtr<FJsonValue> DeserializeJsonValue(const FString& InputString, EJson ExpectedType);
	static FString SerializeJsonValue(const TSharedPtr<FJsonValue>& Value);
};