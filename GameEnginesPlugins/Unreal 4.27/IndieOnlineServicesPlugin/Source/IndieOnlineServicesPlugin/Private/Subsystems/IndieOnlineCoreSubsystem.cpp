#include "Subsystems/IndieOnlineCoreSubsystem.h"

void UIndieOnlineCoreSubsystem::Initialize(FSubsystemCollectionBase& Collection) 
{
	Super::Initialize(Collection);

	if (!RequestHelper)
	{
		RequestHelper = NewObject<UIndieOnlineServices_RequestClass>(this); // adds request helper on initialize
	}
}

void UIndieOnlineCoreSubsystem::Deinitialize()
{
	RequestHelper = nullptr; // unloads Requesthelper
	Super::Deinitialize();
}

void UIndieOnlineCoreSubsystem::SetCurrentUserId(const FString& InUserId) // use when logging in to remember user
{
	CurrentUserId = InUserId;
}

FString UIndieOnlineCoreSubsystem::GetCurrentUserId() const // returns userId so it can be used in other subsystems 
{
	return CurrentUserId;
}

UIndieOnlineServices_RequestClass* UIndieOnlineCoreSubsystem::GetRequestHelper() // returns the request helper object so that other subsystems can make requests 
{
	if (!RequestHelper)
	{
		RequestHelper = NewObject<UIndieOnlineServices_RequestClass>(this);
	}
	return RequestHelper;
}