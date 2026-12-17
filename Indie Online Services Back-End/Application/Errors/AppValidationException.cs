namespace Indie_Online_Services_Back_End.Application.Errors;

public sealed class AppValidationException(string message) : Exception(message)
{
}
