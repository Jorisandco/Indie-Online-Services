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

FString UJsonParserFunctions::SerializeJsonValue(const TSharedPtr<FJsonValue>& Value)
{
	FString OutputString;
	if (!Value.IsValid())
	{
		return OutputString;
	}

	switch (Value->Type)
	{
	case EJson::Array:
	{
		const TArray<TSharedPtr<FJsonValue>>& Arr = Value->AsArray();
		TSharedRef<TJsonWriter<>> Writer = TJsonWriterFactory<>::Create(&OutputString);
		FJsonSerializer::Serialize(Arr, Writer);
		Writer->Close();
		return OutputString;
	}
	case EJson::Object:
	{
		const TSharedPtr<FJsonObject>& Obj = Value->AsObject();
		return Obj.IsValid() ? TurnJsonObjectToString(Obj) : FString();
	}
	case EJson::String:
		return Value->AsString();
	case EJson::Boolean:
		return Value->AsBool() ? TEXT("true") : TEXT("false");
	case EJson::Number:
		return FString::SanitizeFloat(Value->AsNumber());
	case EJson::Null:
	case EJson::None:
	default:
		return FString();
	}
}

bool UJsonParserFunctions::ValidateJsonRpc(const FString& ResponseBody, FString& Params) {
	TSharedPtr<FJsonObject> JsonRpc = UCommonHandlerFunctionLibrary::ValidateJSONString(ResponseBody);
	const TSharedPtr<FJsonObject>* ResultObject = nullptr;

	if (!JsonRpc.IsValid())
	{
		return false;
	}

	TSharedPtr<FJsonValue> ResultValue = JsonRpc->TryGetField(TEXT("result"));
	if (ResultValue.IsValid() && ResultValue->Type != EJson::Null && ResultValue->Type != EJson::None)
	{
		Params = SerializeJsonValue(ResultValue);
		UE_LOG(LogTemp, Display, TEXT("conversion: %s"), *Params);
		return true;
	}

	TSharedPtr<FJsonValue> ErrorObject = JsonRpc->TryGetField(TEXT("error"));
	if (ErrorObject.IsValid() && ErrorObject->Type != EJson::Null && ErrorObject->Type != EJson::None)
	{
			Params = SerializeJsonValue(ErrorObject);
			UE_LOG(LogTemp, Warning, TEXT("Something Went Wrong During Request %s"), *Params);
	}

	return false;
}

FErrorParams UJsonParserFunctions::GetErrorObjectFromString(const FString& JsonString) {
	TSharedPtr<FJsonObject> ErrorObject = UCommonHandlerFunctionLibrary::ValidateJSONString(JsonString);
	FErrorParams error;

	ErrorObject->TryGetNumberField("code", error.Code);
	ErrorObject->TryGetStringField("error", error.Message);

	return error;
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