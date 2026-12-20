namespace ECommerceSaaS.Shared.Constants;

public static class RequestHeaders
{
    public const string BranchId = "X-Branch-Id";

    public const string ShopCode = "X-Shop-Code";

    public const string CorrelationId = "X-Correlation-Id";

    // Sent by a client that seals its JSON bodies with the shared payload key; the reply is sealed the same way.
    public const string PayloadEncryption = "X-Payload-Encryption";
}
