#include "Subsystems/FriendSubsystem.h"
#include "Subsystems/IndieOnlineCoreSubsystem.h"
#include "Dom/JsonObject.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"
#include "IndieOnlineServicesSettings.h"
#include "Structures/UserInfoStruct.h"

// requests 
void UFriendSubsystem::GetFriends()
{
	FString UserId;
	const FString GameID = *GetDefault<UIndieOnlineServicesSettings>()->GameId;
	UIndieOnlineServices_RequestClass* Helper = CommonHandlers.GetRequestHelper(this);

	if (!Helper || !CommonHandlers.TryGetActiveUserId(UserId, this))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	FOnHttpRequestCompleted FriendsCallback;
	const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/get-friends-list/%s"), *GameID  ,*UserId);

	FriendsCallback.BindUObject(this, &UFriendSubsystem::HandleFriendsResponse);

	Helper->GETRequest(Endpoint, FriendsCallback);
}


// handlers 
void UFriendSubsystem::HandleFriendsResponse(bool bSuccess, const FString& ResponseBody)
{
	TArray<FUserInfoStruct> FriendsList;

	if (!bSuccess)
	{
		UE_LOG(LogTemp, Warning, TEXT("GetFriends HTTP request failed."));
		OnFriendsListReceived.Broadcast(false, FriendsList);
		return;
	}

	FriendsList = ParseToUserDataArrayHandler(ResponseBody, FriendsList);

	OnFriendsListReceived.Broadcast(true, FriendsList);
}

FUserInfoStruct UFriendSubsystem::ParseToUserDataHandler(const TSharedPtr<FJsonObject>& FriendObj) {
	FUserInfoStruct FriendInfo;

	if (!FriendObj.IsValid())
	{
		return FriendInfo;
	}

	FriendObj->TryGetStringField(TEXT("playerid"), FriendInfo.UserId); // adds id to entry 
	FriendObj->TryGetStringField(TEXT("displayName"), FriendInfo.DisplayName); // adds name to entry
	FriendObj->TryGetBoolField(TEXT("isOnline"), FriendInfo.IsOnline); // adds online status to entry

	return FriendInfo;
}

TArray<FUserInfoStruct> UFriendSubsystem::ParseToUserDataArrayHandler(const FString& ResponseBody, TArray<FUserInfoStruct>& FriendslistReference) {
	TArray<FUserInfoStruct> ParsedFriends;

	TSharedRef<TJsonReader<>> Reader = TJsonReaderFactory<>::Create(ResponseBody);
	TArray<TSharedPtr<FJsonValue>> JsonArray;

	if (!FJsonSerializer::Deserialize(Reader, JsonArray))
	{
		UE_LOG(LogTemp, Warning, TEXT("Failed to parse friends JSON array: %s"), *ResponseBody);
		OnFriendsListReceived.Broadcast(false, FriendslistReference);
		return;
	}

	for (const TSharedPtr<FJsonValue>& Entry : JsonArray)
	{
		TSharedPtr<FJsonObject>& friendObject = CommonHandlers.ValidateJSONValueArray(Entry);
		ParsedFriends.Add(ParseToUserDataHandler()); // adds entry into array 
	}

	return ParsedFriends;
}