#include "RequestClass/IndieOnlineServices_JsonRpc.h"
#include "Http.h"
#include "Structures/JsonRpc/JsonRpc.h"
#include "IndieOnlineServicesSettings.h"

// add package to params here
int32 UIndieOnlineServices_JsonRpc::RequestId = 0;

void UIndieOnlineServices_JsonRpc::CreateRequestObject(FJsonRpc& Object, const TSharedPtr<FJsonObject>& JSONData, const FString& RpcMethod) {
	Object.Method = *RpcMethod;
	Object.Params = JSONData;
	Object.Id = RequestId++;
}

void UIndieOnlineServices_JsonRpc::GetMethod(FString& method, const FWebSocketStructure& message) {
	switch (message.Method)
	{
	case EWebSocketFunction::None:
		method = TEXT("Chat.send");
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