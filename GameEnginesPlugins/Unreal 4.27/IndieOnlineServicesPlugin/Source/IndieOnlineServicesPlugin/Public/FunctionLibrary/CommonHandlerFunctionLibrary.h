#pragma once

#include "CoreMinimal.h"
#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "Structures/UserInfoStruct.h"
#include "CommonHandlerFunctionLibrary.generated.h"

UCLASS()
class UCommonHandlerFunctionLibrary : public UObject
{
	GENERATED_BODY()

public:
	static bool TryGetActiveUserId(FString& OutUserId, UGameInstanceSubsystem* currentSubSystem);
	static UIndieOnlineServices_RequestClass* GetRequestHelper(UGameInstanceSubsystem* currentSubSystem);
	static TSharedPtr<FJsonObject> ValidateJSONString(const FString& JSON_String);
	static TSharedPtr<FJsonObject> ValidateJSONValueArray(const TSharedPtr<FJsonValue>& JsonValue);
	static bool isValidReponseDefault(bool bSuccess, const FString& ResponseBody, UGameInstanceSubsystem* OwnerSubsystem);

	UFUNCTION(BlueprintPure, BlueprintCallable, Category = "UserData")
	static FUserInfoStruct ParseJSONStringToUserInfo(const FString& dataString);
};