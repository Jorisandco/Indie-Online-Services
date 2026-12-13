#include "FunctionLibrary/JsonParserFunctions.h"
#include "FunctionLibrary/CommonHandlerFunctionLibrary.h"
#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "Subsystems/IndieOnlineCoreSubsystem.h"

FUserInfoStruct UJsonParserFunctions::ParseJSONStringToUserInfo(const FString& dataString) {
	TSharedPtr<FJsonObject> DataObject = UCommonHandlerFunctionLibrary::ValidateJSONString(*dataString);
	return ParseJSONObjectToUserInfo(DataObject);
}

FUserInfoStruct UJsonParserFunctions::ParseJSONObjectToUserInfo(const TSharedPtr<FJsonObject>& DataObject) {
	FUserInfoStruct infoStruct;

	if (DataObject == NULL) return infoStruct;

	DataObject->TryGetStringField(TEXT("playerid"), infoStruct.UserId);
	DataObject->TryGetStringField(TEXT("displayName"), infoStruct.DisplayName);
	DataObject->TryGetBoolField(TEXT("isOnline"), infoStruct.IsOnline);

	return infoStruct;
}

TArray<FUserInfoStruct> UJsonParserFunctions::ParseToUserDataArrayHandler(const FString& ResponseBody)
{
	TArray<FUserInfoStruct> ParsedUsers;

	TSharedRef<TJsonReader<>> Reader = TJsonReaderFactory<>::Create(ResponseBody);
	TArray<TSharedPtr<FJsonValue>> JsonArray;

	if (!FJsonSerializer::Deserialize(Reader, JsonArray))
	{
		UE_LOG(LogTemp, Warning, TEXT("Failed to parse friends JSON array: %s"), *ResponseBody);
		return ParsedUsers;
	}

	for (const TSharedPtr<FJsonValue>& Entry : JsonArray)
	{
		TSharedPtr<FJsonObject> Object = UCommonHandlerFunctionLibrary::ValidateJSONValueArray(Entry);
		ParsedUsers.Add(ParseJSONObjectToUserInfo(Object));
	}

	return ParsedUsers;
}

FAPIDefaultResponseStructure UJsonParserFunctions::ParseToDefaultResponse(const TSharedPtr<FJsonObject>& InfoObject)
{
	FAPIDefaultResponseStructure Info;

	if (!InfoObject.IsValid())
	{
		return Info;
	}

	InfoObject->TryGetStringField(TEXT("message"), Info.Message);
	InfoObject->TryGetBoolField(TEXT("data"), Info.bSuccess);

	return Info;
}