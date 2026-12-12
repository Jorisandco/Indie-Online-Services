#include "HandlerClasses/FriendsSubSystemHandlers.h"
#include "Subsystems/FriendSubsystem.h"
#include "FunctionLibrary/CommonHandlerFunctionLibrary.h"
#include "Serialization/JsonReader.h"

#include "Serialization/JsonSerializer.h"

void UFriendsSubSystemHandlers::Init(UFriendSubsystem* InOwnerSubsystem)
{
	OwnerSubsystem = InOwnerSubsystem;
}

void UFriendsSubSystemHandlers::GetFriendRequestsHandler(bool bSuccess, const FString& ResponseBody)
{
	TArray<FUserInfoStruct> FriendRequests;

	if (!UCommonHandlerFunctionLibrary::isValidReponseDefault(bSuccess, OwnerSubsystem)) {
		OwnerSubsystem->OnFriendRequestsReceived.Broadcast(false, FriendRequests);
		return;
	}

	FriendRequests = ParseToUserDataArrayHandler(ResponseBody, FriendRequests);
	OwnerSubsystem->OnFriendRequestsReceived.Broadcast(true, FriendRequests);
}

void UFriendsSubSystemHandlers::GetFriendsListHandler(bool bSuccess, const FString& ResponseBody)
{
	TArray<FUserInfoStruct> FriendRequests;

	if (!UCommonHandlerFunctionLibrary::isValidReponseDefault(bSuccess, OwnerSubsystem)) {
		OwnerSubsystem->OnFriendsListReceived.Broadcast(false, FriendRequests);
		return;
	}

	FriendRequests = ParseToUserDataArrayHandler(ResponseBody, FriendRequests);
	OwnerSubsystem->OnFriendsListReceived.Broadcast(true, FriendRequests);
}

void UFriendsSubSystemHandlers::SearchUsersResponseHandler(bool bSuccess, const FString& ResponseBody)
{
	TArray<FUserInfoStruct> Users;

	if (!UCommonHandlerFunctionLibrary::isValidReponseDefault(bSuccess, OwnerSubsystem)) {
		UE_LOG(LogTemp, Warning, TEXT("%s"), *ResponseBody)
		OwnerSubsystem->OnUserListReceived.Broadcast(false, Users);
		return;
	}

	Users = ParseToUserDataArrayHandler(ResponseBody, Users);
	OwnerSubsystem->OnUserListReceived.Broadcast(true, Users);
}

void UFriendsSubSystemHandlers::SendFriendRequestResponseHandler(bool bSuccess, const FString& ResponseBody)
{
	FAPIDefaultResponseStructure Response;

	if (!UCommonHandlerFunctionLibrary::isValidReponseDefault(bSuccess, OwnerSubsystem)) {
		{
			if (ResponseBody == FString())
			{
				UE_LOG(LogTemp, Warning, TEXT("GetFriends HTTP request failed."));
				OwnerSubsystem->OnFriendsRequestSent.Broadcast(false, "omega error");
				return;
			}

			TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(*ResponseBody);
			Response = ParseToDefaultResponse(Json);

			OwnerSubsystem->OnFriendsRequestSent.Broadcast(Response.bSuccess, Response.Message);
			return;
		}

		TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(*ResponseBody);

		Response = ParseToDefaultResponse(Json);
		OwnerSubsystem->OnFriendsRequestSent.Broadcast(Response.bSuccess, Response.Message);
	}
}

// this handles the response from api when you accept or deny a friend request
void UFriendsSubSystemHandlers::FriendRequestActionResponseHandler(bool bSuccess, const FString& ResponseBody) {
	FAPIDefaultResponseStructure Response;

	if (!UCommonHandlerFunctionLibrary::isValidReponseDefault(bSuccess, OwnerSubsystem)) {
		if (ResponseBody == FString())
		{
			UE_LOG(LogTemp, Warning, TEXT("FriendRequest HTTP request failed."));
			OwnerSubsystem->OnFriendRequestResponded.Broadcast(false, "omega error");
			return;
		}

		TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(*ResponseBody);
		Response = ParseToDefaultResponse(Json);

		if (Json != NULL)
		{
			Response = ParseToDefaultResponse(Json);
			OwnerSubsystem->OnFriendRequestResponded.Broadcast(Response.bSuccess, Response.Message);
			return;
		}

		UE_LOG(LogTemp, Warning, TEXT("FriendRequest HTTP request failed."));
		OwnerSubsystem->OnFriendRequestResponded.Broadcast(false, "omega error");
		return;
	}

	TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(*ResponseBody);

	if (Json != NULL)
	{
		Response = ParseToDefaultResponse(Json);
		OwnerSubsystem->OnFriendRequestResponded.Broadcast(Response.bSuccess, Response.Message);
		return;
	}

	UE_LOG(LogTemp, Warning, TEXT("GetFriends HTTP request failed."));
	OwnerSubsystem->OnFriendRequestResponded.Broadcast(false, "omega error");
}

void UFriendsSubSystemHandlers::BlockFriendResponseHandler(bool bSuccess, const FString& ResponseBody) {
	FAPIDefaultResponseStructure Response;

	if (!UCommonHandlerFunctionLibrary::isValidReponseDefault(bSuccess, OwnerSubsystem)) {
		if (ResponseBody == FString())
		{
			UE_LOG(LogTemp, Warning, TEXT("FriendRequest HTTP request failed."));
			OwnerSubsystem->OnFriendBlockActionResponse.Broadcast(false, "omega error");
			return;
		}

		TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(*ResponseBody);
		Response = ParseToDefaultResponse(Json);

		if (Json != NULL)
		{
			Response = ParseToDefaultResponse(Json);
			OwnerSubsystem->OnFriendBlockActionResponse.Broadcast(Response.bSuccess, Response.Message);
			return;
		}

		UE_LOG(LogTemp, Warning, TEXT("FriendRequest HTTP request failed."));
		OwnerSubsystem->OnFriendBlockActionResponse.Broadcast(false, "omega error");
		return;
	}

	TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(*ResponseBody);

	if (Json != NULL)
	{
		Response = ParseToDefaultResponse(Json);
		OwnerSubsystem->OnFriendBlockActionResponse.Broadcast(Response.bSuccess, Response.Message);
		return;
	}

	UE_LOG(LogTemp, Warning, TEXT("GetFriends HTTP request failed."));
	OwnerSubsystem->OnFriendBlockActionResponse.Broadcast(false, "omega error");
}

void UFriendsSubSystemHandlers::DeleteFriendResponseHandler(bool bSuccess, const FString& ResponseBody) {
	FAPIDefaultResponseStructure Response;

	if (!UCommonHandlerFunctionLibrary::isValidReponseDefault(bSuccess, OwnerSubsystem)) {
		if (ResponseBody == FString())
		{
			UE_LOG(LogTemp, Warning, TEXT("Friend Deletion HTTP request failed."));
			OwnerSubsystem->OnFriendDeletedResponded.Broadcast(false, "omega error");
			return;
		}

		TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(*ResponseBody);
		Response = ParseToDefaultResponse(Json);

		if (Json != NULL)
		{
			Response = ParseToDefaultResponse(Json);
			OwnerSubsystem->OnFriendDeletedResponded.Broadcast(Response.bSuccess, Response.Message);
			return;
		}

		UE_LOG(LogTemp, Warning, TEXT("Friend Deletion HTTP request failed."));
		OwnerSubsystem->OnFriendDeletedResponded.Broadcast(false, "omega error");
		return;
	}

	TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(*ResponseBody);

	if (Json != NULL)
	{
		Response = ParseToDefaultResponse(Json);
		OwnerSubsystem->OnFriendDeletedResponded.Broadcast(Response.bSuccess, Response.Message);
		return;
	}

	UE_LOG(LogTemp, Warning, TEXT("GetFriends HTTP request failed."));
	OwnerSubsystem->OnFriendDeletedResponded.Broadcast(false, "omega error");
}


// these 3 functions need to be moved to a different object will do so next commit 
FUserInfoStruct UFriendsSubSystemHandlers::ParseToUserDataHandler(const TSharedPtr<FJsonObject>& FriendObj) const
{
	FUserInfoStruct FriendInfo;

	if (!FriendObj.IsValid())
	{
		return FriendInfo;
	}

	FriendObj->TryGetStringField(TEXT("UserId"), FriendInfo.UserId);
	FriendObj->TryGetStringField(TEXT("displayName"), FriendInfo.DisplayName);
	FriendObj->TryGetBoolField(TEXT("isOnline"), FriendInfo.IsOnline);

	return FriendInfo;
}

FAPIDefaultResponseStructure UFriendsSubSystemHandlers::ParseToDefaultResponse(const TSharedPtr<FJsonObject>& InfoObject) const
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