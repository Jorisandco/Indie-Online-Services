#include "Subsystems/FriendSubsystem.h"
#include "Subsystems/IndieOnlineCoreSubsystem.h"
#include "Dom/JsonObject.h"
#include "Serialization/JsonReader.h"
#include "Serialization/JsonSerializer.h"
#include "IndieOnlineServicesSettings.h"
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

	FriendsCallback.BindUObject(SubSystemHandlers, &UFriendsSubSystemHandlers::HandleFriendsResponse);

	Helper->GETRequest(Endpoint, FriendsCallback);
}