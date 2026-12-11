#include "FunctionLibrary/CommonHandlerFunctionLibrary.h"
#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "Subsystems/IndieOnlineCoreSubsystem.h"

 bool UCommonHandlerFunctionLibrary::TryGetActiveUserId(FString& OutUserId, UGameInstanceSubsystem* currentSubSystem) {
	OutUserId.Reset();

	const UGameInstance* GameInstance = currentSubSystem->GetGameInstance();
	const UIndieOnlineCoreSubsystem* CoreSubsystem = GameInstance
		? GameInstance->GetSubsystem<UIndieOnlineCoreSubsystem>()
		: nullptr;

	if (!CoreSubsystem)
	{
		UE_LOG(LogTemp, Warning, TEXT("FriendSubsystem: CoreSubsystem is null."));
		return false;
	}

	OutUserId = CoreSubsystem->GetCurrentUserId();
	if (OutUserId.IsEmpty())
	{
		UE_LOG(LogTemp, Warning, TEXT("FriendSubsystem: CurrentUserId is empty."));
		return false;
	}

	return true;
}

 UIndieOnlineServices_RequestClass* UCommonHandlerFunctionLibrary::GetRequestHelper(UGameInstanceSubsystem* currentSubSystem) {
	UGameInstance* GameInstance = currentSubSystem->GetGameInstance();
	UIndieOnlineCoreSubsystem* CoreSubsystem = GameInstance
		? GameInstance->GetSubsystem<UIndieOnlineCoreSubsystem>()
		: nullptr;

	if (!CoreSubsystem)
	{
		UE_LOG(LogTemp, Warning, TEXT("FriendSubsystem: CoreSubsystem is null."));
		return nullptr;
	}

	UIndieOnlineServices_RequestClass* Helper = CoreSubsystem->GetRequestHelper();
	if (!Helper)
	{
		UE_LOG(LogTemp, Warning, TEXT("FriendSubsystem: RequestHelper is null."));
	}

	return Helper;
}

TSharedPtr<FJsonObject> UCommonHandlerFunctionLibrary::ValidateJSONString(const FString& JSON_String) {
	const TSharedRef<TJsonReader<>> Reader = TJsonReaderFactory<>::Create(JSON_String);
	TSharedPtr<FJsonValue> JsonValue;

	if (!FJsonSerializer::Deserialize(Reader, JsonValue) || !JsonValue.IsValid())
	{
		UE_LOG(LogTemp, Warning, TEXT("Failed to deserialize JSONValue JSON: %s"), *JSON_String);
		return NULL;
	}

	if (!JsonValue.IsValid() || JsonValue->Type != EJson::Object)
	{
		UE_LOG(LogTemp, Warning, TEXT("JSONValue root is not an object: %s"), *JSON_String);
		return NULL;
	}

	const TSharedPtr<FJsonObject> JSONObj = JsonValue->AsObject();
	if (!JSONObj.IsValid())
	{
		UE_LOG(LogTemp, Warning, TEXT("Failed to convert WebSocket JSON value to FJsonObject: %s"), *JSON_String);
		return NULL;
	}

	return JSONObj;
}

TSharedPtr<FJsonObject> UCommonHandlerFunctionLibrary::ValidateJSONValueArray(const TSharedPtr<FJsonValue>& JsonValue) {
	if (!JsonValue.IsValid() || JsonValue->Type != EJson::Object)
	{
		UE_LOG(LogTemp, Warning, TEXT("JSONValue root is not an object"));
		return NULL;
	}

	const TSharedPtr<FJsonObject> JSONObj = JsonValue->AsObject();
	if (!JSONObj.IsValid())
	{
		UE_LOG(LogTemp, Warning, TEXT("Failed to convert JSONValue value"),);
		return NULL;
	}

	return JSONObj;
}

FUserInfoStruct UCommonHandlerFunctionLibrary::ParseJSONStringToUserInfo(const FString& dataString) {
	FUserInfoStruct infoStruct;
	TSharedPtr<FJsonObject> DataObject = ValidateJSONString(*dataString);

	if (DataObject == NULL) return infoStruct;

	DataObject->TryGetStringField(TEXT("playerid"), infoStruct.UserId);
	DataObject->TryGetStringField(TEXT("displayName"), infoStruct.DisplayName);
	DataObject->TryGetBoolField(TEXT("isOnline"), infoStruct.IsOnline);

	return infoStruct;
}

bool UCommonHandlerFunctionLibrary::isValidReponseDefault(bool bSuccess, const FString& ResponseBody, UGameInstanceSubsystem* OwnerSubsystem) {
	if (!OwnerSubsystem)
	{
		UE_LOG(LogTemp, Warning, TEXT("HTTP request failed."));
		return false;
	}

	if (!bSuccess)
	{
		UE_LOG(LogTemp, Warning, TEXT("HTTP request failed."));
		return false;
	}

	return true;
}