namespace ECommerceSaaS.Application.Interfaces.Repositories;

public sealed record DeviceRecipient(int UserId, string Token, string Language, string Sound, string Platform);

public interface IDeviceTokenRepository
{
    Task UpsertAsync(int accountId, int userId, string token, string platform, string language, string sound, DateTime nowUtc, CancellationToken ct);

    Task RemoveAsync(int accountId, int userId, string token, CancellationToken ct);

    Task RemoveTokensAsync(IReadOnlyList<string> tokens, CancellationToken ct);

    Task<IReadOnlyList<DeviceRecipient>> ForNewOrderAsync(int accountId, int branchId, int excludeUserId, CancellationToken ct);

    Task<IReadOnlyList<DeviceRecipient>> ForUserAsync(int accountId, int userId, CancellationToken ct);
}
