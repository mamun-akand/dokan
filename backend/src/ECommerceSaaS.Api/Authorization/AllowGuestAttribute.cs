using Microsoft.AspNetCore.Authorization;

namespace ECommerceSaaS.Api.Authorization;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false, Inherited = true)]
public sealed class AllowGuestAttribute : Attribute, IAllowAnonymous
{
}
