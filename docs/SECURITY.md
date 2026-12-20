# Security

What protects the API and the data, and the switches that control it.

## Who sees what

| Caller | How they are known | What they get |
|---|---|---|
| Visitor | `X-Shop-Code` header, no login | The whole shelf: every item, category, brand, offer, the shop card, and a basket quote. Never cost price, reorder level or barcode. Cannot check out. |
| Customer | Bearer token, `UserType = Customer` | Same shelf as a visitor, plus their own cart, orders and profile. Same cost fields hidden. |
| Staff | Bearer token, `UserType = Staff` | Whatever their permissions say, cost side included. |

The cost fields (`purchasePrice`, `reorderLevel`, `barcode`) come back as `0` / `null` for shoppers rather than disappearing, so every client keeps parsing the same shape. `ItemService.ForShopper` is the one place this happens.

## Rate limits

| Policy | Where | Default | Setting |
|---|---|---|---|
| `auth` | login, register, refresh, Google, payment callbacks | 10 per minute per address | `RateLimit:LoginPermitLimit`, `RateLimit:WindowMinutes` |
| `guest` | every `[AllowGuest]` action (items, categories, brands, units, shop, offers, quote) | 300 per minute, sliding window | `RateLimit:GuestPermitLimit` |

`guest` counts a signed-in user by who they are and a visitor by address, so one busy mobile-network address does not lock out everybody behind it while a script paging through the catalogue still runs dry. A rejected call gets `429` with the usual envelope.

## Browser headers

Every reply carries `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Content-Security-Policy: frame-ancestors 'self'`, `Referrer-Policy: strict-origin-when-cross-origin`, and outside Development `Strict-Transport-Security` for a year. The `Server` banner is off. There is deliberately no `script-src` policy: the Flutter web build, Firebase and Google sign-in all need inline scripts.

## Sealed traffic (payload encryption)

On top of TLS, the app can seal every JSON body with AES-256-GCM under a passphrase the API also holds. A sealed request is

```
POST /api/auth/login
X-Payload-Encryption: v1
Content-Type: application/json

{"payload":"<base64: nonce[12] + ciphertext + tag[16]>"}
```

and the reply comes back in the same envelope with the same header — errors included. Multipart uploads, PDFs and other non-JSON bodies pass through as they are. A client that does not send the header talks plain JSON as before, so an old APK keeps working.

Implementation: `ECommerceSaaS.Shared.Security.PayloadCipher` (API) and `mobile/lib/core/payload_cipher.dart` (app) — the unit tests on each side open a sample sealed by the other. The middleware is `PayloadEncryptionMiddleware`, outermost in the pipeline.

### Turning it on

1. Pick a passphrase of 32+ characters. Put it in the API:
   - locally: `dotnet user-secrets set "PayloadEncryption:Key" "<passphrase>"` in `backend/src/ECommerceSaaS.Api` (Development already has a throwaway key in `appsettings.Development.json`);
   - on Azure: App Service → Configuration → `PayloadEncryption__Key`.
2. Build the clients with the same passphrase:
   - APK: `.\build-apk.ps1 -ApiUrl ... -PayloadKey "<passphrase>"`;
   - web: `.\publish-to-api.ps1` reads `PayloadEncryption:Key` from the API's user-secrets on its own.
3. Ship. Old and new clients both work.
4. Once every client in the field is sealed, set `PayloadEncryption__Required=true` on the API: a plain `/api` call is then refused with "Please update the app to continue". Do not flip this before the web build in `wwwroot` is a sealed one — the site is a client too.

### What it does and does not do

It stops anyone reading or replaying API traffic with a proxy or a packet capture, and it keeps a stolen TLS-terminated log from being readable. It does **not** make the key secret from someone who takes the APK apart: the key ships inside the app (obfuscated by the release build). Treat it as a strong lock on the wire, not as a substitute for permissions — those stay in place regardless.

## Still to do

- Store tokens in the platform keystore (`flutter_secure_storage`) instead of shared preferences.
- Issue a short-lived guest token instead of trusting the shop code alone.
- Azure: TLS 1.2 minimum, HTTPS-only, FTP off, SQL firewall limited to the App Service's outbound addresses, Defender for SQL alerts, a weekly `.bacpac` export.
