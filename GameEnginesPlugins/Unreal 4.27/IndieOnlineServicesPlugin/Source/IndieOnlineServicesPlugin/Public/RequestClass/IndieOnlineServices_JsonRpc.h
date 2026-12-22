#pragma once

#include "CoreMinimal.h"
#include "UObject/NoExportTypes.h"
#include "Interfaces/IHttpRequest.h"
#include "Structures/JsonRpc/JsonRpc.h"
#include "Interfaces/IHttpResponse.h"
#include "Structures/WebSocketStructure.h"
#include "Templates/SharedPointer.h"
#include "Containers/UnrealString.h"
#include "IndieOnlineServices_JsonRpc.generated.h"

UCLASS()
class UIndieOnlineServices_JsonRpc : public UObject
{
    GENERATED_BODY()
public:
    static void CreateRequestObject(FJsonRpc& Object, const TSharedPtr<FJsonObject>& JSONData, const FString& RpcMethod);
    static void GetMethod(FString& method, const FWebSocketStructure& message);
private:
    static int32 RequestId;
};