#pragma once

#include "CoreMinimal.h"
#include "WebSocketChannels.generated.h"

UENUM(BlueprintType)
enum class EWebSocketChannels : uint8
{
	All     UMETA(DisplayName = "All"),
	Party  UMETA(DisplayName = "Party"),
	DirectMessage     UMETA(DisplayName = "Directmessage"),
	Team    UMETA(DisplayName = "Team"),
};