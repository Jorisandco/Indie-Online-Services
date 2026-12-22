#pragma once

#include "CoreMinimal.h"
#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "Structures/APIDefaultResponseStructure.h"
#include "Structures/UserInfoStruct.h"
#include "JsonParserFunctions.generated.h"

UCLASS()
class UJsonParserFunctions : public UObject
{
	GENERATED_BODY()

public:
	static FAPIDefaultResponseStructure ParseToDefaultResponse(const TSharedPtr<FJsonObject>& InfoObject);
	static TArray<FUserInfoStruct> ParseToUserDataArrayHandler(const FString& ResponseBody);
	static FString ValidateJsonRpc(const FString& ResponseBody);
	static FString TurnJsonObjectToString(const TSharedPtr<FJsonObject>& object);

	UFUNCTION(BlueprintPure, BlueprintCallable, Category = "UserData")
	static FUserInfoStruct ParseJSONStringToUserInfo(const FString& dataString);

private:
	static FUserInfoStruct ParseJSONObjectToUserInfo(const TSharedPtr<FJsonObject>& DataObject);
	static FString SerializeJsonValue(const TSharedPtr<FJsonValue>& Value);
};