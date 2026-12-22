#pragma once

#include "CoreMinimal.h"
#include "UObject/NoExportTypes.h"
#include "Interfaces/IHttpRequest.h"
#include "Interfaces/IHttpResponse.h"
#include "IndieOnlineServices_RequestClass.generated.h"

DECLARE_DELEGATE_TwoParams(FOnHttpRequestCompleted, bool /*bSuccess*/, const FString& /*ResponseBody*/);

UCLASS()
class UIndieOnlineServices_RequestClass : public UObject
{
    GENERATED_BODY()

public:
    void JsonRpcRequest(const FString& Method, const TSharedPtr<FJsonObject>& JSONData, const FOnHttpRequestCompleted& OnComplete);
private:
    int RequestId = 1;

        void OnGetRequestComplete(FHttpRequestPtr Request, FHttpResponsePtr Response, bool bWasSuccessful, FOnHttpRequestCompleted OnComplete);
        const FString CreateRequest(const FString& RequestEndPoint, const FString& Method, TSharedRef<IHttpRequest, ESPMode::ThreadSafe>& HttpRequest, const FOnHttpRequestCompleted& OnComplete);
        const FString CreateRequestWithJSON(const FString& RequestEndPoint, const FString& Method, TSharedRef<IHttpRequest, ESPMode::ThreadSafe>& HttpRequest, const FOnHttpRequestCompleted& OnComplete, const FString& JSONData);
        void ExecuteRequest(TSharedRef<IHttpRequest, ESPMode::ThreadSafe>& HttpRequest, const FOnHttpRequestCompleted& OnComplete, const FString& FullUrl);
};