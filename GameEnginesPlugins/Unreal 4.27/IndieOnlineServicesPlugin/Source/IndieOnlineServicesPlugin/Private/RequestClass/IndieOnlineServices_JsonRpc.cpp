#include "RequestClass/IndieOnlineServices_JsonRpc.h"
#include "Http.h"
#include "Structures/JsonRpc/JsonRpc.h"
#include "IndieOnlineServicesSettings.h"

int32 UIndieOnlineServices_JsonRpc::RequestId = 1;

void UIndieOnlineServices_JsonRpc::CreateRequestObject(FJsonRpc& Object, const TSharedPtr<FJsonObject>& JSONData, const FString& RpcMethod) {
	checkf(JSONData.IsValid(), TEXT("CreateRequestObject received null JSONData for method %s"), *RpcMethod);

	Object.Method = RpcMethod;
	Object.Params = JSONData;
	Object.Id = RequestId++;

	UE_LOG(LogTemp, Warning, TEXT("Rpc Params ptr: %p"), Object.Params.Get());
}

void UIndieOnlineServices_JsonRpc::GetMethod(FString& method, const EWebSocketFunction& Function) {
	switch (Function)
	{
	case EWebSocketFunction::None:
		method = TEXT("Chat.Send");
		break;
	case EWebSocketFunction::N_PartyInvite:
		method = TEXT("Party.Invite");
		break;
	default:
		method = TEXT("Chat.Send");
		break;
	}

	return;
}