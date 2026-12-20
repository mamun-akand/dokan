namespace ECommerceSaaS.Application.Interfaces.Services;

/// <summary>Where the shop's pictures live. The phone sends the photo to the API; the API keeps it here and hands back the address to show it from.</summary>
public interface IImageStore
{
    bool IsConfigured { get; }

    /// <param name="folder">Where under the shop the picture belongs: "items", "categories", "logo".</param>
    /// <param name="name">A stable name for the picture, e.g. the item code; the same name replaces the earlier picture.</param>
    Task<StoredImage> SaveAsync(int accountId, string folder, string name, Stream content, string contentType, CancellationToken ct);
}

/// <param name="Url">The address the app shows the picture from - already sized and compressed for a phone.</param>
/// <param name="Bytes">What was stored, after the size cap.</param>
public sealed record StoredImage(string Url, long Bytes, int Width, int Height);
