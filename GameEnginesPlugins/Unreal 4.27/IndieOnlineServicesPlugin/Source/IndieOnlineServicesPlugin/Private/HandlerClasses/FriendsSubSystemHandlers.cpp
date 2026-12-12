#include "HandlerClasses/FriendsSubSystemHandlers.h"
#include "FunctionLibrary/JsonParserFunctions.h"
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

	FriendRequests = UJsonParserFunctions::ParseToUserDataArrayHandler(ResponseBody);

	if (FriendRequests == TArray<FUserInfoStruct>()) {
		OwnerSubsystem->OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	OwnerSubsystem->OnFriendRequestsReceived.Broadcast(true, TArray<FUserInfoStruct>());
}

void UFriendsSubSystemHandlers::GetFriendsListHandler(bool bSuccess, const FString& ResponseBody)
{
	TArray<FUserInfoStruct> FriendRequests;

	if (!UCommonHandlerFunctionLibrary::isValidReponseDefault(bSuccess, OwnerSubsystem)) {
		OwnerSubsystem->OnFriendsListReceived.Broadcast(false, FriendRequests);
		return;
	}

	FriendRequests = UJsonParserFunctions::ParseToUserDataArrayHandler(ResponseBody);

	if (FriendRequests == TArray<FUserInfoStruct>()) {
		OwnerSubsystem->OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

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

	Users = UJsonParserFunctions::ParseToUserDataArrayHandler(ResponseBody);

	if (Users == TArray<FUserInfoStruct>()) {
		OwnerSubsystem->OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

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
			Response = UJsonParserFunctions::ParseToDefaultResponse(Json);

			OwnerSubsystem->OnFriendsRequestSent.Broadcast(Response.bSuccess, Response.Message);
			return;
		}

		TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(*ResponseBody);

		Response = UJsonParserFunctions::ParseToDefaultResponse(Json);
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
		Response = UJsonParserFunctions::ParseToDefaultResponse(Json);

		if (Json != NULL)
		{
			Response = UJsonParserFunctions::ParseToDefaultResponse(Json);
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
		Response = UJsonParserFunctions::ParseToDefaultResponse(Json);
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
		Response = UJsonParserFunctions::ParseToDefaultResponse(Json);

		if (Json != NULL)
		{
			Response = UJsonParserFunctions::ParseToDefaultResponse(Json);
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
		Response = UJsonParserFunctions::ParseToDefaultResponse(Json);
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
		Response = UJsonParserFunctions::ParseToDefaultResponse(Json);

		if (Json != NULL)
		{
			Response = UJsonParserFunctions::ParseToDefaultResponse(Json);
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
		Response = UJsonParserFunctions::ParseToDefaultResponse(Json);
		OwnerSubsystem->OnFriendDeletedResponded.Broadcast(Response.bSuccess, Response.Message);
		return;
	}

	UE_LOG(LogTemp, Warning, TEXT("GetFriends HTTP request failed."));
	OwnerSubsystem->OnFriendDeletedResponded.Broadcast(false, "omega error");
}