namespace ECommerceSaaS.Shared.Exceptions;

public sealed class UnauthorizedException : AppException
{
    public UnauthorizedException(string message = "Invalid credentials") : base(message)
    {
    }
}
