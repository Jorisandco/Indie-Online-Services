#include "FunctionLibrary/JsonParserFunctions.h"
#include "FunctionLibrary/CommonHandlerFunctionLibrary.h"
#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "Structures/JsonRpc/JsonRpcSuccess.h"
#include "Serialization/JsonWriter.h"
#include "Serialization/JsonSerializer.h"
#include "Serialization/JsonReader.h"
#include "Structures/JsonRpc/JsonRpcError.h"
#include "JsonObjectConverter.h"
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

FString UJsonParserFunctions::ValidateJsonRpc(const FString& ResponseBody) {
	TSharedPtr<FJsonObject> JsonRpc = UCommonHandlerFunctionLibrary::ValidateJSONString(ResponseBody);
	if (!JsonRpc.IsValid())
	{
		return;
	}


	const TSharedPtr<FJsonObject>* ResultObject = nullptr;
	if (JsonRpc->TryGetObjectField(TEXT("result"), ResultObject) && ResultObject && ResultObject->IsValid())
	{
		FJsonRpcSuccess Payload;
		if (FJsonObjectConverter::JsonObjectToUStruct(ResultObject->ToSharedRef(), &Payload, 0, 0))
		{
			return TurnJsonObjectToString(Payload.Result);
		}

		return FString();
	}

	const TSharedPtr<FJsonObject>* ErrorObject = nullptr;
	if (JsonRpc->TryGetObjectField(TEXT("error"), ResultObject) && ResultObject && ResultObject->IsValid())
	{
		FJsonRpcError Payload;
		if (FJsonObjectConverter::JsonObjectToUStruct(ResultObject->ToSharedRef(), &Payload, 0, 0))
		{
			UE_LOG(LogTemp, Display, TEXT("Invalid RPC object"));
		}

		return FString();
	}
}

FString UJsonParserFunctions::TurnJsonObjectToString(const TSharedPtr<FJsonObject>& object)
{
	FString OutputString;
	if (!object.IsValid())
	{
		return OutputString;
	}

	TSharedRef<TJsonWriter<>> writer = TJsonWriterFactory<>::Create(&OutputString);
	FJsonSerializer::Serialize(object.ToSharedRef(), writer);
	writer->Close();

	return OutputString;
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