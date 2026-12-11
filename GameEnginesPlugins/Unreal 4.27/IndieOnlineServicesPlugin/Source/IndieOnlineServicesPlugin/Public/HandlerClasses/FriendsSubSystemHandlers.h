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
	void HandleGetFriendsResponse(bool bSuccess, const FString& ResponseBody);
	void HandleGetFriendRequestResponse(bool bSuccess, const FString& ResponseBody);
	void HandleFriendRequestResponse(bool bSuccess, const FString& ResponseBody);
	void HandleFriendRequestRespondedResponse(bool bSuccess, const FString& ResponseBody);
	void HandleFriendBlockActionResponse(bool bSuccess, const FString& ResponseBody);
	void HandleFriendDeletedResponse(bool bSuccess, const FString& ResponseBody);
	void HandleSearchUserResponse(bool bSuccess, const FString& ResponseBody);
private:
	UPROPERTY()
	UFriendSubsystem* OwnerSubsystem = nullptr;

	FUserInfoStruct ParseToUserDataHandler(const TSharedPtr<FJsonObject>& FriendObj) const;
	FAPIDefaultResponseStructure ParseToDefaultResponse(const TSharedPtr<FJsonObject>& InfoObject) const;
	TArray<FUserInfoStruct> ParseToUserDataArrayHandler(const FString& ResponseBody, const TArray<FUserInfoStruct>& FallbackList);
};