#include "HandlerClasses/FriendsSubSystemHandlers.h"
#include "Subsystems/FriendSubsystem.h"
#include "FunctionLibrary/CommonHandlerFunctionLibrary.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"

void UFriendsSubSystemHandlers::Init(UFriendSubsystem* InOwnerSubsystem)
{
	OwnerSubsystem = InOwnerSubsystem;
}

void UFriendsSubSystemHandlers::HandleFriendsResponse(bool bSuccess, const FString& ResponseBody)
{
	TArray<FUserInfoStruct> FriendsList;

	if (!OwnerSubsystem)
	{
		return;
	}

	if (!bSuccess)
	{
		UE_LOG(LogTemp, Warning, TEXT("GetFriends HTTP request failed."));
		OwnerSubsystem->OnFriendsListReceived.Broadcast(false, FriendsList);
		return;
	}

	FriendsList = ParseToUserDataArrayHandler(ResponseBody, FriendsList);
	OwnerSubsystem->OnFriendsListReceived.Broadcast(true, FriendsList);
}

FUserInfoStruct UFriendsSubSystemHandlers::ParseToUserDataHandler(const TSharedPtr<FJsonObject>& FriendObj) const
{
	FUserInfoStruct FriendInfo;

	if (!FriendObj.IsValid())
	{
		return FriendInfo;
	}

	FriendObj->TryGetStringField(TEXT("playerid"), FriendInfo.UserId);
	FriendObj->TryGetStringField(TEXT("displayName"), FriendInfo.DisplayName);
	FriendObj->TryGetBoolField(TEXT("isOnline"), FriendInfo.IsOnline);

	return FriendInfo;
}

TArray<FUserInfoStruct> UFriendsSubSystemHandlers::ParseToUserDataArrayHandler(const FString& ResponseBody, const TArray<FUserInfoStruct>& FallbackList)
{
	TArray<FUserInfoStruct> ParsedFriends;

	TSharedRef<TJsonReader<>> Reader = TJsonReaderFactory<>::Create(ResponseBody);
	TArray<TSharedPtr<FJsonValue>> JsonArray;

	if (!FJsonSerializer::Deserialize(Reader, JsonArray))
	{
		UE_LOG(LogTemp, Warning, TEXT("Failed to parse friends JSON array: %s"), *ResponseBody);
		if (OwnerSubsystem)
		{
			OwnerSubsystem->OnFriendsListReceived.Broadcast(false, FallbackList);
		}
		return ParsedFriends;
	}

	for (const TSharedPtr<FJsonValue>& Entry : JsonArray)
	{
		// Adjust to match ValidateJSONValueArray's actual signature/return type
		TSharedPtr<FJsonObject> FriendObject = UCommonHandlerFunctionLibrary::ValidateJSONValueArray(Entry);
		ParsedFriends.Add(ParseToUserDataHandler(FriendObject));
	}

	return ParsedFriends;
}