#pragma once

#include "CoreMinimal.h"
#include "UObject/NoExportTypes.h"
#include "Structures/UserInfoStruct.h"
#include "Structures/APIDefaultResponseStructure.h"
#include "FriendsSubSystemHandlers.generated.h"

class UFriendSubsystem;

UCLASS()
class UFriendsSubSystemHandlers : public UObject {
	GENERATED_BODY()
public:
	void Init(UFriendSubsystem* InOwnerSubsystem);
	void GetFriendsListHandler(bool bSuccess, const FString& ResponseBody);
	void GetFriendRequestsHandler(bool bSuccess, const FString& ResponseBody);
	void SendFriendRequestResponseHandler(bool bSuccess, const FString& ResponseBody);
	void FriendRequestActionResponseHandler(bool bSuccess, const FString& ResponseBody);
	void BlockFriendResponseHandler(bool bSuccess, const FString& ResponseBody);
	void DeleteFriendResponseHandler(bool bSuccess, const FString& ResponseBody);
	void SearchUsersResponseHandler(bool bSuccess, const FString& ResponseBody);
private:
	UPROPERTY()
	UFriendSubsystem* OwnerSubsystem = nullptr;

	FUserInfoStruct ParseToUserDataHandler(const TSharedPtr<FJsonObject>& FriendObj) const;
	TArray<FUserInfoStruct> ParseToUserDataArrayHandler(const FString& ResponseBody, const TArray<FUserInfoStruct>& FallbackList);

	void ValidateDefaultResponse(bool bSuccess, const FString& ResponseBody, TFunction<void(bool bOk, const FString& Message)> BroadcastResult);
	void ValidateUserArrayDataResponse(bool bSuccess, const FString& ResponseBody, TFunction<void(bool bOk, const TArray<FUserInfoStruct>& Message)> BroadcastResult);
};