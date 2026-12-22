#include "Subsystems/FriendSubsystem.h"
#include "Subsystems/IndieOnlineCoreSubsystem.h"
#include "Dom/JsonObject.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"
#include "JsonObjectConverter.h"
#include "IndieOnlineServicesSettings.h"
#include "GenericPlatform/GenericPlatformHttp.h"
#include "Structures/JsonRpc/Params/DefaultParams.h"
#include "Structures/JsonRpc/Params/SendFriendRequestParams.h"
#include "Structures/JsonRpc/Params/AcceptFriendRequestParams.h"
#include "Structures/JsonRpc/Params/FriendActionParams.h"
#include "Structures/JsonRpc/Params/SearchUsersParams.h"
#include "Structures/UserInfoStruct.h"

void UFriendSubsystem::Initialize(FSubsystemCollectionBase& Collection)
{
	Super::Initialize(Collection);

	SubSystemHandlers = NewObject<UFriendsSubSystemHandlers>(this);
	SubSystemHandlers->Init(this);
}

// requests 
void UFriendSubsystem::GetFriends()
{
	FString UserId;
	const UIndieOnlineServicesSettings* Settings = GetDefault<UIndieOnlineServicesSettings>();
	UIndieOnlineServices_RequestClass* Helper = UCommonHandlerFunctionLibrary::GetRequestHelper(this);

	if (!Settings || !Helper || !SubSystemHandlers || !UCommonHandlerFunctionLibrary::TryGetActiveUserId(UserId, this))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	FDefaultParams Params;
	Params.gameid = Settings->GameId;
	Params.userid = UserId;

	TSharedRef<FJsonObject> Json = MakeShared<FJsonObject>();
	if (!FJsonObjectConverter::UStructToJsonObject(
		FDefaultParams::StaticStruct(),
		&Params,
		Json,
		/*CheckFlags=*/0,
		/*SkipFlags=*/0))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	FOnHttpRequestCompleted CallBack;
	CallBack.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::GetFriendsListHandler);

	Helper->JsonRpcRequest(TEXT("Friends.Get"), Json, CallBack);
}

void UFriendSubsystem::GetFriendRequests()
{
	FString UserId;
	const FString GameID = *GetDefault<UIndieOnlineServicesSettings>()->GameId;
	UIndieOnlineServices_RequestClass* Helper = UCommonHandlerFunctionLibrary::GetRequestHelper(this);

	if (!Helper || !SubSystemHandlers || !UCommonHandlerFunctionLibrary::TryGetActiveUserId(UserId, this))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	FDefaultParams Params;
	Params.gameid = GameID;
	Params.userid = UserId;
	FString ParamsJson;

	TSharedRef<FJsonObject> Json = MakeShared<FJsonObject>();
	if (!FJsonObjectConverter::UStructToJsonObject(
		FDefaultParams::StaticStruct(),
		&Params,
		Json,
		/*CheckFlags=*/0,
		/*SkipFlags=*/0))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	FOnHttpRequestCompleted CallBack;
	CallBack.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::GetFriendRequestsHandler);

	Helper->JsonRpcRequest("Friends.GetRequests", Json, CallBack);
}

void UFriendSubsystem::SendFriendRequest(const FString& newFriendId) {
	if (newFriendId.IsEmpty())
	{
		UE_LOG(LogTemp, Warning, TEXT("SendFriendRequest called with empty NewFriendId."));
		return;
	}

	FString UserId;

	const UIndieOnlineServicesSettings* Settings = GetDefault<UIndieOnlineServicesSettings>();
	UIndieOnlineServices_RequestClass* Helper = UCommonHandlerFunctionLibrary::GetRequestHelper(this);
	FString GameID = Settings->GameId;
	if (!Helper || !SubSystemHandlers || !UCommonHandlerFunctionLibrary::TryGetActiveUserId(UserId, this))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	FSendFriendRequestParams Params;
	Params.gameid = GameID;
	Params.userid = UserId;
	Params.adresseeid = newFriendId;
	FString ParamsJson;

	TSharedRef<FJsonObject> Json = MakeShared<FJsonObject>();
	if (!FJsonObjectConverter::UStructToJsonObject(
		FDefaultParams::StaticStruct(),
		&Params,
		Json,
		/*CheckFlags=*/0,
		/*SkipFlags=*/0))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	FOnHttpRequestCompleted CallBack;
	CallBack.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::SendFriendRequestResponseHandler);

	Helper->JsonRpcRequest("Friends.SendRequest", Json, CallBack);
}

void UFriendSubsystem::FriendRequestAction(const bool accept, const FString& FriendId) {
	FString UserId;
	const FString GameID = *GetDefault<UIndieOnlineServicesSettings>()->GameId;
	UIndieOnlineServices_RequestClass* Helper = UCommonHandlerFunctionLibrary::GetRequestHelper(this);

	if (!Helper || !SubSystemHandlers || !UCommonHandlerFunctionLibrary::TryGetActiveUserId(UserId, this))
	{
		OnFriendRequestResponded.Broadcast(false, "Couldn't accept or deny friend request");
		return;
	}

	if (FriendId == FString()) {
		OnFriendRequestResponded.Broadcast(false, "Couldn't accept or deny friend request");
		return;
	}

	FOnHttpRequestCompleted Callback;
	Callback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::FriendRequestActionResponseHandler);

	if (accept)
	{
		FAcceptFriendRequestParams Params;

		Params.gameid = GameID;
		Params.requesterid = FriendId;
		Params.userid = UserId;

		TSharedRef<FJsonObject> Json = MakeShared<FJsonObject>();
		if (!FJsonObjectConverter::UStructToJsonObject(
			FDefaultParams::StaticStruct(),
			&Params,
			Json,
			/*CheckFlags=*/0,
			/*SkipFlags=*/0))
		{
			OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
			return;
		}

		Helper->JsonRpcRequest("Friends.AcceptRequest", Json, Callback);
		return;
	}

	FFriendActionParams Params;

	Params.gameid = GameID;
	Params.userid = UserId;
	Params.OtherUser = FriendId;
	FString JsonString = Params.ToJsonString();

	TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(JsonString);

	Helper->JsonRpcRequest("Friends.Delete", Json, Callback);
}

void UFriendSubsystem::DeleteFriend(const FString& FriendId) {
	FString UserId;
	const FString GameID = *GetDefault<UIndieOnlineServicesSettings>()->GameId;
	UIndieOnlineServices_RequestClass* Helper = UCommonHandlerFunctionLibrary::GetRequestHelper(this);

	if (!Helper || !SubSystemHandlers || !UCommonHandlerFunctionLibrary::TryGetActiveUserId(UserId, this))
	{
		OnFriendDeletedResponded.Broadcast(false, "Couldn't send Deletion Request");
		return;
	}

	if (FriendId == FString()) {
		OnFriendDeletedResponded.Broadcast(false, "Couldn't send Deletion Request");
		return;
	}

	FFriendActionParams Params;

	Params.gameid = GameID;
	Params.userid = UserId;
	Params.OtherUser = FriendId;
	FString JsonString = Params.ToJsonString();

	TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(JsonString);
			
	FOnHttpRequestCompleted Callback;
	Callback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::DeleteFriendResponseHandler);

	Helper->JsonRpcRequest("Friends.Delete", Json, Callback);
}

void UFriendSubsystem::SearchUsers(const FString& SearchString) {
	FString UserId;
	const FString GameID = *GetDefault<UIndieOnlineServicesSettings>()->GameId;
	UIndieOnlineServices_RequestClass* Helper = UCommonHandlerFunctionLibrary::GetRequestHelper(this);

	if (!Helper || !SubSystemHandlers)
	{
		OnFriendDeletedResponded.Broadcast(false, "Couldn't send Request");
		return;
	}

	if (!UCommonHandlerFunctionLibrary::TryGetActiveUserId(UserId, this))
	{
		OnFriendDeletedResponded.Broadcast(false, "Couldn't send Deletion Request");
		return;
	}
	if (SearchString == FString()) {
		OnFriendDeletedResponded.Broadcast(false, "Couldn't send Request");
		return;
	}

	FSearchUsersParams Params;
	Params.gameid = GameID;
	Params.userid = UserId;
	Params.searchusersparams = *SearchString;
	FString ParamsJson;

	TSharedRef<FJsonObject> Json = MakeShared<FJsonObject>();
	if (!FJsonObjectConverter::UStructToJsonObject(
		FDefaultParams::StaticStruct(),
		&Params,
		Json,
		/*CheckFlags=*/0,
		/*SkipFlags=*/0))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	FOnHttpRequestCompleted Callback;
	Callback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::SearchUsersResponseHandler);

	Helper->JsonRpcRequest("Friends.SendRequest", Json, Callback);
}

void UFriendSubsystem::BlockAction(const bool blocking, const FString & FriendId) {
	FString UserId;
	const FString GameID = *GetDefault<UIndieOnlineServicesSettings>()->GameId;
	UIndieOnlineServices_RequestClass* Helper = UCommonHandlerFunctionLibrary::GetRequestHelper(this);

	if (!Helper || !SubSystemHandlers || !UCommonHandlerFunctionLibrary::TryGetActiveUserId(UserId, this))
	{
		OnFriendRequestResponded.Broadcast(false, "Couldn't block or unblock friend");
		return;
	}

	if (FriendId == FString()) {
		OnFriendRequestResponded.Broadcast(false, "FriendId not Given");
		return;
	}

	FOnHttpRequestCompleted Callback;
	Callback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::BlockFriendResponseHandler);

	FFriendActionParams Params;

	Params.gameid = GameID;
	Params.userid = UserId;
	Params.OtherUser = FriendId;
	FString JsonString = Params.ToJsonString();

	TSharedPtr<FJsonObject> Json = UCommonHandlerFunctionLibrary::ValidateJSONString(JsonString);

	if (blocking)
	{
		Helper->JsonRpcRequest("Friends.Block", Json, Callback);
		return;
	}

	Helper->JsonRpcRequest("Friends.Unblock", Json, Callback);
}