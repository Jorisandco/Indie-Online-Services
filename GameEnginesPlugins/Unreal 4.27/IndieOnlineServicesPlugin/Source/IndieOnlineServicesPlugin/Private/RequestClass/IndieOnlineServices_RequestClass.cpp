#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "Http.h"
#include "Structures/JsonRpc/JsonRpc.h"
#include "IndieOnlineServicesSettings.h"

void UIndieOnlineServices_RequestClass::JsonRpcRequest(
	const FString& Method,
	const TSharedPtr<FJsonObject>& JSONData,
	const FOnHttpRequestCompleted& OnComplete
) {
	FString BaseEndPoint = *GetDefault<UIndieOnlineServicesSettings>()->BackendBaseUrl;

	const FString& RequestEndPoint = FString::Printf(TEXT("%s/rpc"), *BaseEndPoint); // endpoint for json-rpc calls

	// add package to params here
	FJsonRpc RpcRequest;

	RpcRequest.Method = *Method;
	RpcRequest.Params = JSONData;
	RpcRequest.Id = RequestId++;

	TSharedRef<IHttpRequest, ESPMode::ThreadSafe> HttpRequest= FHttpModule::Get().CreateRequest();
	FString& JsonString = RpcRequest.ToJsonString();

	const FString& FullUrl = *CreateRequestWithJSON(RequestEndPoint, "POST", HttpRequest, OnComplete, JsonString);
	ExecuteRequest(HttpRequest, OnComplete, FullUrl);
}

void UIndieOnlineServices_RequestClass::OnGetRequestComplete(FHttpRequestPtr Request, FHttpResponsePtr Response, bool bWasSuccessful, FOnHttpRequestCompleted OnComplete)
{
	if (!bWasSuccessful || !Response.IsValid())
	{
		UE_LOG(LogTemp, Warning, TEXT("HTTP request failed before receiving a valid response."));
		if (OnComplete.IsBound())
		{
			OnComplete.Execute(false, FString());
		}
		return;
	}

	const int32 StatusCode = Response->GetResponseCode();
	const FString ResponseBody = Response->GetContentAsString();
	const bool bIsHttpSuccess = (StatusCode >= 200 && StatusCode < 300);

	UE_LOG(LogTemp, Log, TEXT("HTTP %d: %s"), StatusCode, *ResponseBody);

	if (OnComplete.IsBound())
	{
		OnComplete.Execute(bIsHttpSuccess, ResponseBody);
	}
}

const FString UIndieOnlineServices_RequestClass::CreateRequest(
	const FString& RequestEndPoint,
	const FString& Method,
	TSharedRef<IHttpRequest, ESPMode::ThreadSafe>& HttpRequest,
	const FOnHttpRequestCompleted& OnComplete
) {
	const UIndieOnlineServicesSettings* Settings = GetDefault<UIndieOnlineServicesSettings>();

	if (!Settings || Settings->BackendBaseUrl.IsEmpty())
	{
		UE_LOG(LogTemp, Warning, TEXT("Request failed: BackendBaseUrl is not configured."));
		OnComplete.ExecuteIfBound(false, TEXT("BackendBaseUrl is not configured."));
		return FString();
	}

	FString CleanBaseUrl = Settings->BackendBaseUrl;
	CleanBaseUrl.RemoveFromEnd(TEXT("/"));

	FString CleanEndpoint = RequestEndPoint;
	CleanEndpoint.RemoveFromStart(TEXT("/"));

	const FString FullUrl = FString::Printf(TEXT("%s/%s"), *CleanBaseUrl, *CleanEndpoint);

	HttpRequest->SetURL(FullUrl);
	HttpRequest->SetVerb(*Method); // declares request type

	return FullUrl;
}

const FString UIndieOnlineServices_RequestClass::CreateRequestWithJSON(
	const FString& RequestEndPoint,
	const FString& Method,
	TSharedRef<IHttpRequest, ESPMode::ThreadSafe>& HttpRequest,
	const FOnHttpRequestCompleted& OnComplete,
	const FString& JSONData
) {
	const FString& FullUrl = *CreateRequest(RequestEndPoint, Method, HttpRequest, OnComplete);
	HttpRequest->SetContentAsString(JSONData);
	HttpRequest->SetHeader(TEXT("Content-Type"), TEXT("application/json"));

	return FullUrl;
}

void UIndieOnlineServices_RequestClass::ExecuteRequest(
	TSharedRef<IHttpRequest, ESPMode::ThreadSafe>& HttpRequest,
	const FOnHttpRequestCompleted& OnComplete,
	const FString& FullUrl
)
{
	TWeakObjectPtr<UIndieOnlineServices_RequestClass> WeakThis(this);
	HttpRequest->OnProcessRequestComplete().BindLambda(
		[WeakThis, OnComplete](FHttpRequestPtr Req, FHttpResponsePtr Resp, bool bSuccess)
		{
			if (!WeakThis.IsValid())
			{
				UE_LOG(LogTemp, Verbose, TEXT("JsonRpcRequest completed after RequestClass was destroyed."));
				return;
			}

			WeakThis->OnGetRequestComplete(Req, Resp, bSuccess, OnComplete);
		});

	if (!HttpRequest->ProcessRequest())
	{
		UE_LOG(LogTemp, Warning, TEXT("Request failed to start for URL: %s"), *FullUrl);
		OnComplete.ExecuteIfBound(false, TEXT("Failed to start HTTP request."));
	}
}