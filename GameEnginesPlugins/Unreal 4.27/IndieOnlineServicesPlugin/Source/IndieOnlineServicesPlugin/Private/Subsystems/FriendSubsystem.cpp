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

	TSharedRef<FJsonObject> ParamsObject = MakeShared<FJsonObject>();
	if (!FJsonObjectConverter::UStructToJsonObject(
		FDefaultParams::StaticStruct(),
		&Params,
		ParamsObject,
		/*CheckFlags=*/0,
		/*SkipFlags=*/0))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	FOnHttpRequestCompleted CallBack;
	CallBack.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::GetFriendsListHandler);

	Helper->JsonRpcRequest(TEXT("Friends.Get"), ParamsObject, CallBack);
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

	FDefaultParams params;
	params.gameid = GameID;
	params.userid = UserId;
	FString ParamsJson;

	FJsonObjectConverter::UStructToJsonObjectString(params, ParamsJson);
	TSharedPtr<FJsonObject> json = UCommonHandlerFunctionLibrary::ValidateJSONString(ParamsJson);

	FOnHttpRequestCompleted CallBack;
	CallBack.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::GetFriendRequestsHandler);

	Helper->JsonRpcRequest("Friends.GetRequests", json, CallBack);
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

	FSendFriendRequestParams params;
	params.gameid = GameID;
	params.userid = UserId;
	params.adresseeid = newFriendId;
	FString ParamsJson;

	FJsonObjectConverter::UStructToJsonObjectString(params, ParamsJson);
	TSharedPtr<FJsonObject> json = UCommonHandlerFunctionLibrary::ValidateJSONString(ParamsJson);

	FOnHttpRequestCompleted CallBack;
	CallBack.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::SendFriendRequestResponseHandler);

	Helper->JsonRpcRequest("Friends.SendRequest", json, CallBack);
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
		const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/accept-friend-request/%s"), *GameID, *UserId);
		const FString EndpointWithQuery = FString::Printf(TEXT("%s?RequesterId=%s"), *Endpoint, *FriendId);

		Helper->PUTRequest(*EndpointWithQuery, Callback);
		return;
	}

	const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/delete-friend/%s"), *GameID, *UserId);
	const FString EndpointWithQuery = FString::Printf(TEXT("%s?DeletingFriend=%s"), *Endpoint, *FriendId);

	Helper->DELETERequest(*EndpointWithQuery, Callback);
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

	FOnHttpRequestCompleted Callback;
	Callback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::DeleteFriendResponseHandler);

	const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/delete-friend/%s"), *GameID, *UserId);
	const FString EndpointWithQuery = FString::Printf(TEXT("%s?DeletingFriend=%s"), *Endpoint, *FriendId);

	Helper->DELETERequest(*EndpointWithQuery, Callback);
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

	FSearchUsersParams params;
	params.gameid = GameID;
	params.userid = UserId;
	params.searchusersparams = *SearchString;
	FString ParamsJson;

	FJsonObjectConverter::UStructToJsonObjectString(params, ParamsJson);
	TSharedPtr<FJsonObject> json = UCommonHandlerFunctionLibrary::ValidateJSONString(ParamsJson);

	FOnHttpRequestCompleted Callback;
	Callback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::SearchUsersResponseHandler);

	Helper->JsonRpcRequest("Friends.SendRequest", json, Callback);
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

	if (blocking)
	{
		const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/block-friend/%s"), *GameID, *UserId);
		const FString EndpointWithQuery = FString::Printf(TEXT("%s?Friend=%s"), *Endpoint, *FriendId);

		Helper->PUTRequest(*EndpointWithQuery, Callback);
		return;
	}

	const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/unblock-friend/%s"), *GameID, *UserId);
	const FString EndpointWithQuery = FString::Printf(TEXT("%s?Friend=%s"), *Endpoint, *FriendId);

	Helper->DELETERequest(*EndpointWithQuery, Callback);
}