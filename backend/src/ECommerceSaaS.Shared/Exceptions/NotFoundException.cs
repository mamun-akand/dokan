namespace ECommerceSaaS.Shared.Exceptions;

public sealed class NotFoundException : AppException
{
    public NotFoundException(string resource) : base($"{resource} not found")
    {
    }
}
