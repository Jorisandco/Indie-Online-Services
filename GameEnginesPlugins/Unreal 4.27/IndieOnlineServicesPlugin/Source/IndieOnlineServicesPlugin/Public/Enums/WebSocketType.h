#pragma once

#include "CoreMinimal.h"
#include "WebSocketType.generated.h"

UENUM(BlueprintType)
enum class EWebSocketType : uint8
{
	ChatMessage     UMETA(DisplayName = "chat message"),
	Notification  UMETA(DisplayName = "notification"),
};