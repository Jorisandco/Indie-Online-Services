#include "HandlerClasses/FriendsSubSystemHandlers.h"
#include "FunctionLibrary/JsonParserFunctions.h"
#include "Subsystems/FriendSubsystem.h"
#include "FunctionLibrary/CommonHandlerFunctionLibrary.h"

void UFriendsSubSystemHandlers::Init(UFriendSubsystem* InOwnerSubsystem)
{
	OwnerSubsystem = InOwnerSubsystem;
}

void UFriendsSubSystemHandlers::GetFriendRequestsHandler(bool bSuccess, const FString& ResponseBody)
{
	ValidateUserArrayDataResponse(bSuccess, ResponseBody, [this](bool bOk, const TArray<FUserInfoStruct>& Message)
		{
			if (IsValid(OwnerSubsystem))
				OwnerSubsystem->OnFriendRequestsReceived.Broadcast(bOk, Message);
			else
				UE_LOG(LogTemp, Warning, TEXT("OwnerSubsystem invalid"));
		});
}

void UFriendsSubSystemHandlers::GetFriendsListHandler(bool bSuccess, const FString& ResponseBody)
{
	UE_LOG(LogTemp, Warning, TEXT("Response: %s"), *ResponseBody);
	ValidateUserArrayDataResponse(bSuccess, ResponseBody, [this](bool bOk, const TArray<FUserInfoStruct>& Message)
		{
			if (IsValid(OwnerSubsystem))
				OwnerSubsystem->OnFriendsListReceived.Broadcast(bOk, Message);
			else
				UE_LOG(LogTemp, Warning, TEXT("OwnerSubsystem invalid"));
		});
}

void UFriendsSubSystemHandlers::SearchUsersResponseHandler(bool bSuccess, const FString& ResponseBody)
{
	ValidateUserArrayDataResponse(bSuccess, ResponseBody, [this](bool bOk, const TArray<FUserInfoStruct>& Message)
		{
			if (IsValid(OwnerSubsystem))
				OwnerSubsystem->OnUserListReceived.Broadcast(bOk, Message);
			else
				UE_LOG(LogTemp, Warning, TEXT("OwnerSubsystem invalid"));
		});
}

void UFriendsSubSystemHandlers::SendFriendRequestResponseHandler(bool bSuccess, const FString& ResponseBody)
{
	ValidateDefaultResponse(bSuccess, ResponseBody, [this](bool bOk, const FString& Message)
		{
			if (IsValid(OwnerSubsystem))
				OwnerSubsystem->OnFriendsRequestSent.Broadcast(bOk, Message);
			else
				UE_LOG(LogTemp, Warning, TEXT("OwnerSubsystem invalid"));
		});
}

// this handles the response from api when you accept or deny a friend request
void UFriendsSubSystemHandlers::FriendRequestActionResponseHandler(bool bSuccess, const FString& ResponseBody) {
	ValidateDefaultResponse(bSuccess, ResponseBody, [this](bool bOk, const FString& Message)
		{
			if (IsValid(OwnerSubsystem))
				OwnerSubsystem->OnFriendRequestResponded.Broadcast(bOk, Message);
			else
				UE_LOG(LogTemp, Warning, TEXT("OwnerSubsystem invalid"));
		});
}

void UFriendsSubSystemHandlers::BlockFriendResponseHandler(bool bSuccess, const FString& ResponseBody) {
	ValidateDefaultResponse(bSuccess, ResponseBody, [this](bool bOk, const FString& Message)
		{
			if (IsValid(OwnerSubsystem))
				OwnerSubsystem->OnFriendBlockActionResponse.Broadcast(bOk, Message);
			else
				UE_LOG(LogTemp, Warning, TEXT("OwnerSubsystem invalid"));
		});
}

void UFriendsSubSystemHandlers::DeleteFriendResponseHandler(bool bSuccess, const FString& ResponseBody) {
	ValidateDefaultResponse(bSuccess, ResponseBody, [this](bool bOk, const FString& Message)
		{
			if (IsValid(OwnerSubsystem))
				OwnerSubsystem->OnFriendDeletedResponded.Broadcast(bOk, Message);
			else
				UE_LOG(LogTemp, Warning, TEXT("OwnerSubsystem invalid"));
		});
}

void UFriendsSubSystemHandlers::ValidateDefaultResponse(bool bSuccess,const FString& ResponseBody, TFunction<void(bool bOk, const FString& Message)> BroadcastResult)
{
	if (!UCommonHandlerFunctionLibrary::isValidReponseDefault(bSuccess, OwnerSubsystem))
	{
		return;
	}

	if (ResponseBody.IsEmpty())
	{
		UE_LOG(LogTemp, Warning, TEXT("FriendRequest HTTP request failed (empty response body)."));
		if (BroadcastResult)
		{
			BroadcastResult(false, TEXT("omega error"));
		}
		return;
	}

	FString Params = UJsonParserFunctions::ValidateJsonRpc(*ResponseBody);
	if (Params == FString()) {
		UE_LOG(LogTemp, Warning, TEXT("Failed to validate JsonRpc"));
		if (BroadcastResult)
		{
			BroadcastResult(false, "Failed to Parse Response");
		}
		return;
	}

	TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(*Params);

	if (Json.IsValid())
	{
		FAPIDefaultResponseStructure Response = UJsonParserFunctions::ParseToDefaultResponse(Json);
		if (BroadcastResult)
		{
			BroadcastResult(Response.bSuccess, Response.Message);
		}
		return;
	}

	UE_LOG(LogTemp, Warning, TEXT("FriendRequest HTTP request failed (invalid JSON)."));
	if (BroadcastResult)
	{
		BroadcastResult(false, TEXT("omega error"));
	}

	return;
}

void UFriendsSubSystemHandlers::ValidateUserArrayDataResponse(bool bSuccess, const FString& ResponseBody, TFunction<void(bool bOk, const TArray<FUserInfoStruct>& UserData)> BroadcastResult)
{
	TArray<FUserInfoStruct> UserDataArray;

	if (!UCommonHandlerFunctionLibrary::isValidReponseDefault(bSuccess, OwnerSubsystem))
	{
		UE_LOG(LogTemp, Warning, TEXT("UserDataArray HTTP request failed validation."));
		if (BroadcastResult)
		{
			BroadcastResult(false, UserDataArray);
		}
		return;
	}

	if (ResponseBody.IsEmpty())
	{
		UE_LOG(LogTemp, Warning, TEXT("UserDataArray HTTP request failed (empty response body)."));
		if (BroadcastResult)
		{
			BroadcastResult(false, UserDataArray);
		}
		return;
	}

	FString Params = UJsonParserFunctions::ValidateJsonRpc(*ResponseBody);
	if (Params == FString()) {
		UE_LOG(LogTemp, Warning, TEXT("Failed to validate JsonRpc"));
		if (BroadcastResult)
		{
			BroadcastResult(false, UserDataArray);
		}
		return;
	}

	UserDataArray = UJsonParserFunctions::ParseToUserDataArrayHandler(*Params);

	if (UserDataArray.Num() == 0)
	{
		UE_LOG(LogTemp, Warning, TEXT("UserDataArray parsed empty."));
		if (BroadcastResult)
		{
			BroadcastResult(false, UserDataArray);
		}
		return;
	}

	if (BroadcastResult)
	{
		BroadcastResult(true, UserDataArray);
	}
	return;
}