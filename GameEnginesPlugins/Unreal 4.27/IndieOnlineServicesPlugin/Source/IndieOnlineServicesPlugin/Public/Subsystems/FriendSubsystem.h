#pragma once

#include "CoreMinimal.h"
#include "Structures/UserInfoStruct.h"
#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "Subsystems/GameInstanceSubsystem.h"
#include "FunctionLibrary/CommonHandlerFunctionLibrary.h"
#include "HandlerClasses/FriendsSubSystemHandlers.h"
#include "FriendSubsystem.generated.h"

DECLARE_DYNAMIC_MULTICAST_DELEGATE_TwoParams(FOnUserListReceived, bool, bSuccess, const TArray<FUserInfoStruct>&, UserInfo);
DECLARE_DYNAMIC_MULTICAST_DELEGATE_TwoParams(FOnRecieveGenericResponse, bool, bSuccess, const FString&, message);

UCLASS(Blueprintable)
class UFriendSubsystem : public UGameInstanceSubsystem {
	GENERATED_BODY()
	
public:
	virtual void Initialize(FSubsystemCollectionBase& Collection) override;

	UFUNCTION(BlueprintCallable, Category = "IndieOnlineServices|Friends")
	void GetFriends();
	UFUNCTION(Blueprintcallable, Category = "IndieOnlineServices|Friends")
	void SendFriendRequest(const FString& userId);
	UFUNCTION(Blueprintcallable, Category = "IndieOnlineServices|Friends")
	void GetFriendRequests();
	UFUNCTION(Blueprintcallable, Category = "IndieOnlineServices|Friends")
	void FriendRequestAction(const bool accept, const FString& FriendId);
	UFUNCTION(Blueprintcallable, Category = "IndieOnlineServices|Friends")
	void DeleteFriend(const FString& FriendId);
	UFUNCTION(Blueprintcallable, Category = "IndieOnlineServices|Friends")
	void SearchUsers(const FString& SearchString);
	UFUNCTION(Blueprintcallable, Category = "IndieOnlineServices|Friends")
	void BlockAction(const bool blocking, const FString& FriendId);
	
	// Blueprints bind to this event pin to receive FUserInfoStruct asynchronously
	UPROPERTY(BlueprintAssignable, Category = "IndieOnlineServices|Friends")
	FOnUserListReceived OnFriendsListReceived;
	UPROPERTY(BlueprintAssignable, Category = "IndieOnlineServices|Friends")
	FOnUserListReceived OnUserListReceived;
	UPROPERTY(BlueprintAssignable, Category = "IndieOnlineServices|Friends")
	FOnUserListReceived OnFriendRequestsReceived;
	UPROPERTY(BlueprintAssignable, Category = "IndieOnlineServices|Friends") 
	FOnRecieveGenericResponse OnFriendsRequestSent;
	UPROPERTY(BlueprintAssignable, Category = "IndieOnlineServices|Friends")
	FOnRecieveGenericResponse OnFriendRequestResponded;
	UPROPERTY(BlueprintAssignable, Category = "IndieOnlineServices|Friends")
	FOnRecieveGenericResponse OnFriendDeletedResponded;
	UPROPERTY(BlueprintAssignable, Category = "IndieOnlineServices|Friends")
	FOnRecieveGenericResponse OnFriendBlockActionResponse;
private:
	UPROPERTY()
	UFriendsSubSystemHandlers* SubSystemHandlers = nullptr;
};