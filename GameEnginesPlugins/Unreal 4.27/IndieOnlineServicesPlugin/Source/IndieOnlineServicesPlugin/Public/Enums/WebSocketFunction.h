#pragma once

#include "CoreMinimal.h"
#include "WebSocketFunction.generated.h"

UENUM(BlueprintType)
enum class EWebSocketFunction : uint8
{
	None     UMETA(DisplayName = "None"),
	N_ChatNotification  UMETA(DisplayName = "chat notification"),
	N_FriendRequest     UMETA(DisplayName = "friend request"),
	N_PartyInvite    UMETA(DisplayName = "party invite"),
	N_Offline UMETA(DisplayName = "offline notification"),
	N_Online UMETA(DisplayName = "online notification")
};