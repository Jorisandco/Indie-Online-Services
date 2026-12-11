#include "Subsystems/FriendSubsystem.h"
#include "Subsystems/IndieOnlineCoreSubsystem.h"
#include "Dom/JsonObject.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"
#include "IndieOnlineServicesSettings.h"
#include "GenericPlatform/GenericPlatformHttp.h"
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
	const FString GameID = *GetDefault<UIndieOnlineServicesSettings>()->GameId;
	UIndieOnlineServices_RequestClass* Helper = UCommonHandlerFunctionLibrary::GetRequestHelper(this);

	if (!Helper || !SubSystemHandlers || !UCommonHandlerFunctionLibrary::TryGetActiveUserId(UserId, this))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	FOnHttpRequestCompleted CallBack;
	const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/get-friends-list/%s"), *GameID  ,*UserId);

	CallBack.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleGetFriendsResponse);

	Helper->GETRequest(*Endpoint, CallBack);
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

	FOnHttpRequestCompleted CallBack;
	const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/get-friends-requests/%s"), *GameID  ,*UserId);

	CallBack.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleGetFriendRequestResponse);

	Helper->GETRequest(*Endpoint, CallBack);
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

	if (!Helper || !SubSystemHandlers || !UCommonHandlerFunctionLibrary::TryGetActiveUserId(UserId, this))
	{
		OnFriendsListReceived.Broadcast(false, TArray<FUserInfoStruct>());
		return;
	}

	TSharedPtr<FJsonObject> PayloadObject = MakeShared<FJsonObject>();
	PayloadObject->SetStringField(TEXT("AdresseeId"), newFriendId); // Verify exact field name with API contract

	FString RequestBody;
	const TSharedRef<TJsonWriter<>> Writer = TJsonWriterFactory<>::Create(&RequestBody);
	FJsonSerializer::Serialize(PayloadObject.ToSharedRef(), *Writer);

	const FString EncodedGameId = FGenericPlatformHttp::UrlEncode(Settings->GameId);
	const FString EncodedUserId = FGenericPlatformHttp::UrlEncode(*UserId);
	const FString Endpoint = FString::Printf(
		TEXT("/api/Friends/%s/send-friend-request/%s"),
		*EncodedGameId,
		*EncodedUserId);

	FOnHttpRequestCompleted CallBack;
	CallBack.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleFriendRequestResponse);

	Helper->POSTRequest(*Endpoint, *RequestBody ,CallBack);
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
	Callback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleFriendRequestRespondedResponse);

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
	Callback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleFriendDeletedResponse);

	const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/delete-friend/%s"), *GameID, *UserId);
	const FString EndpointWithQuery = FString::Printf(TEXT("%s?DeletingFriend=%s"), *Endpoint, *FriendId);

	Helper->DELETERequest(*EndpointWithQuery, Callback);
}

void UFriendSubsystem::SearchUsers(const FString& SearchString) {
	const FString GameID = *GetDefault<UIndieOnlineServicesSettings>()->GameId;
	UIndieOnlineServices_RequestClass* Helper = UCommonHandlerFunctionLibrary::GetRequestHelper(this);

	if (!Helper || !SubSystemHandlers)
	{
		OnFriendDeletedResponded.Broadcast(false, "Couldn't send Request");
		return;
	}

	if (SearchString == FString()) {
		OnFriendDeletedResponded.Broadcast(false, "Couldn't send Request");
		return;
	}

	FOnHttpRequestCompleted Callback;
	Callback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleSearchUserResponse);

	const FString Endpoint = FString::Printf(TEXT("/api/User/%s/get-users-by-name"), *GameID);
	const FString EndpointWithQuery = FString::Printf(TEXT("%s?DisplayName=%s"), *Endpoint, *SearchString);

	Helper->GETRequest(*EndpointWithQuery, Callback);
}

void UFriendSubsystem::BlockAction(const bool blocking, const FString& FriendId) {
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
	Callback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleFriendBlockActionResponse);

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