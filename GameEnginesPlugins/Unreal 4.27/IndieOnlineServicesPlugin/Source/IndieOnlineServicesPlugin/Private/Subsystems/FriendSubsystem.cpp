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

	FOnHttpRequestCompleted FriendsCallback;
	const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/get-friends-list/%s"), *GameID  ,*UserId);

	FriendsCallback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleGetFriendsResponse);

	Helper->GETRequest(Endpoint, FriendsCallback);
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

	FOnHttpRequestCompleted FriendsCallback;
	const FString Endpoint = FString::Printf(TEXT("/api/Friends/%s/get-friends-requests/%s"), *GameID  ,*UserId);

	FriendsCallback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleGetFriendRequestResponse);

	Helper->GETRequest(Endpoint, FriendsCallback);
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
	FJsonSerializer::Serialize(PayloadObject.ToSharedRef(), Writer);

	UE_LOG(LogTemp, Warning, TEXT("RequestBody: %s"), *RequestBody);

	const FString EncodedGameId = FGenericPlatformHttp::UrlEncode(Settings->GameId);
	const FString EncodedUserId = FGenericPlatformHttp::UrlEncode(UserId);
	const FString Endpoint = FString::Printf(
		TEXT("/api/Friends/%s/send-friend-request/%s"),
		*EncodedGameId,
		*EncodedUserId);

	FOnHttpRequestCompleted FriendsCallback;
	FriendsCallback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleFriendRequestResponse);

	Helper->POSTRequest(Endpoint, RequestBody ,FriendsCallback);
}