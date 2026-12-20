using System.Text;
using ECommerceSaaS.Application.Interfaces.Services;
using ECommerceSaaS.Shared.Constants;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Logging;

namespace ECommerceSaaS.Infrastructure.Push;

public sealed class PushOptions
{
    public const string SectionName = "Push";

    public string CredentialsFile { get; set; } = string.Empty;

    public string CredentialsBase64 { get; set; } = string.Empty;

    public string PublicUrl { get; set; } = string.Empty;

    public bool IsConfigured => HasFile || !string.IsNullOrWhiteSpace(CredentialsBase64);

    public bool HasFile => !string.IsNullOrWhiteSpace(CredentialsFile) && File.Exists(CredentialsFile);

    public GoogleCredential Credential() =>
        HasFile ? GoogleCredential.FromFile(CredentialsFile) : GoogleCredential.FromJson(Encoding.UTF8.GetString(Convert.FromBase64String(CredentialsBase64.Trim())));
}

public sealed class FirebasePushSender : IPushSender
{
    private const int BatchSize = 500;

    private readonly FirebaseMessaging _messaging;
    private readonly Uri? _publicUrl;
    private readonly ILogger<FirebasePushSender> _logger;

    public FirebasePushSender(PushOptions options, ILogger<FirebasePushSender> logger)
    {
        _logger = logger;
        _publicUrl = Uri.TryCreate(options.PublicUrl, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps ? url : null;

        var app = FirebaseApp.DefaultInstance ?? FirebaseApp.Create(new AppOptions
        {
            Credential = options.Credential(),
        });

        _messaging = FirebaseMessaging.GetMessaging(app);
    }

    public bool IsConfigured => true;

    public async Task<IReadOnlyList<string>> SendAsync(IReadOnlyList<string> tokens, PushMessage message, CancellationToken ct)
    {
        var dead = new List<string>();

        for (var start = 0; start < tokens.Count; start += BatchSize)
        {
            var batch = tokens.Skip(start).Take(BatchSize).ToList();

            var data = new Dictionary<string, string>(message.Data) { ["sound"] = message.Sound };

            // Channel ids match MainActivity: "order_*" ring on the alarm stream (the older "new_order_*"
            // channels were removed with the louder sounds).
            var (channel, androidSound, appleSound) = message.Sound switch
            {
                PushSounds.Off => ("order_silent", null, null),
                PushSounds.System => (null, "default", "default"),
                var name => ($"order_{name}", name, $"{name}.mp3"),
            };

            // Rung like a call: no notification block, or Android would show a plain one and ring once.
            // The phone's own receiver reads these fields, wakes the screen and rings until answered.
            if (message.Ring)
            {
                data["title"] = message.Title;
                data["body"] = message.Body;
                data["ring"] = "1";

                var ring = new MulticastMessage
                {
                    Tokens = batch,
                    Data = data,
                    Android = new AndroidConfig { Priority = Priority.High, TimeToLive = TimeSpan.FromMinutes(10) },
                };

                Collect(await _messaging.SendEachForMulticastAsync(ring, ct), batch, dead);
                continue;
            }

            var multicast = new MulticastMessage
            {
                Tokens = batch,
                Notification = new Notification { Title = message.Title, Body = message.Body },
                Data = data,
                Android = new AndroidConfig
                {
                    Priority = Priority.High,
                    TimeToLive = TimeSpan.FromHours(1),
                    Notification = new AndroidNotification
                    {
                        ChannelId = channel,
                        Sound = androidSound,
                        Priority = NotificationPriority.MAX,
                        Visibility = NotificationVisibility.PUBLIC,
                        DefaultVibrateTimings = true,
                    },
                },
                Apns = new ApnsConfig { Aps = new Aps { Sound = appleSound } },
                Webpush = new WebpushConfig
                {
                    Notification = new WebpushNotification { Icon = "icons/Icon-192.png" },
                    FcmOptions = _publicUrl is null ? null : new WebpushFcmOptions { Link = new Uri(_publicUrl, message.Link).ToString() },
                },
            };

            Collect(await _messaging.SendEachForMulticastAsync(multicast, ct), batch, dead);
        }

        return dead;
    }

    private void Collect(BatchResponse response, IReadOnlyList<string> batch, List<string> dead)
    {
        for (var i = 0; i < response.Responses.Count; i++)
        {
            var result = response.Responses[i];

            if (result.IsSuccess)
            {
                continue;
            }

            if (result.Exception?.MessagingErrorCode is MessagingErrorCode.Unregistered or MessagingErrorCode.InvalidArgument)
            {
                dead.Add(batch[i]);
                continue;
            }

            _logger.LogWarning(result.Exception, "Push to one device failed: {Code}", result.Exception?.MessagingErrorCode);
        }
    }
}
