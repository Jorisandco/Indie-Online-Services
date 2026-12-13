#include "RequestClass/IndieOnlineServices_RequestClass.h"
#include "Http.h"
#include "IndieOnlineServicesSettings.h"

// Get Request
void UIndieOnlineServices_RequestClass::GETRequest(const FString& RequestEndPoint, const FOnHttpRequestCompleted& OnComplete)
{
	TSharedRef<IHttpRequest, ESPMode::ThreadSafe> HttpRequest = FHttpModule::Get().CreateRequest();

	const FString& FullUrl = CreateRequest(RequestEndPoint, "GET", HttpRequest, OnComplete);
	ExecuteRequest(HttpRequest, OnComplete, FullUrl);
}

void UIndieOnlineServices_RequestClass::PUTRequest(const FString& RequestEndPoint, const FOnHttpRequestCompleted& OnComplete)
{
	TSharedRef<IHttpRequest, ESPMode::ThreadSafe> HttpRequest = FHttpModule::Get().CreateRequest();

	const FString& FullUrl = CreateRequest(RequestEndPoint, "PUT", HttpRequest, OnComplete);
	ExecuteRequest(HttpRequest, OnComplete, FullUrl);
}

void UIndieOnlineServices_RequestClass::DELETERequest(const FString& RequestEndPoint, const FOnHttpRequestCompleted& OnComplete)
{
	TSharedRef<IHttpRequest, ESPMode::ThreadSafe> HttpRequest = FHttpModule::Get().CreateRequest();

	const FString& FullUrl = CreateRequest(RequestEndPoint, "DELETE", HttpRequest, OnComplete);
	ExecuteRequest(HttpRequest, OnComplete, FullUrl);
}

void UIndieOnlineServices_RequestClass::POSTRequest(
	const FString& RequestEndPoint,
	const FString& JSONData,
	const FOnHttpRequestCompleted& OnComplete
) {
	TSharedRef<IHttpRequest, ESPMode::ThreadSafe> HttpRequest= FHttpModule::Get().CreateRequest();

	const FString& FullUrl = *CreateRequestWithJSON(RequestEndPoint, "POST", HttpRequest, OnComplete, JSONData);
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
		UE_LOG(LogTemp, Warning, TEXT("POSTRequest failed: BackendBaseUrl is not configured."));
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
				UE_LOG(LogTemp, Verbose, TEXT("POSTRequest completed after RequestClass was destroyed."));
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