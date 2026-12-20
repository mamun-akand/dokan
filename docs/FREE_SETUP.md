# Running everything for free

There is no budget, so every outside service the shop leans on is one with a free tier that
covers a small shop. This page is the checklist: what to create, where to paste it, and what
the app does while a piece is still missing. Nothing here is required to run the shop - each
piece switches itself on when its setting appears.

| Need | Free answer | Until it is set up |
|---|---|---|
| Sign in with Gmail (one tap on a phone that already has Google) | Google OAuth client - free, Google Cloud Console | Google button is hidden; phone/email + password work |
| Email confirmation codes | Gmail SMTP with an *app password* - free, ~500 mails/day | Code is written to the API log; in Development it is shown on the code sheet ("Test build - your code is …") |
| SMS codes | No free option in Bangladesh | Phone sign-up needs no code: the number only has to be unique in the shop |
| Public address for testers | Cloudflare quick tunnel (`backend\start-public.ps1`) - free, changes on restart | LAN address `http://192.168.1.7:5080` on the same Wi-Fi |
| Hosting | Azure App Service F1 + free Azure SQL (see the Azure notes) | Cloudflare tunnel or LAN address |
| App store | GitHub Releases + the in-app updater (section 5) - free, unlimited downloads | APKs handed out by hand, no update prompt |

## 1. Gmail sign-in (Google OAuth) - about 15 minutes

1. Go to <https://console.cloud.google.com/> with the shop's Google account → *New project* (name: Dokan).
2. *APIs & Services → OAuth consent screen*: External, app name **Dokan**, your email, save. Add the
   Gmail addresses of testers under *Test users* (while the app is unpublished only they can sign in).
3. *APIs & Services → Credentials → Create credentials → OAuth client ID*, twice:
   - **Web application** (name: Dokan Web). *Authorized JavaScript origins*:
     `https://dokan-service.azurewebsites.net`, `http://localhost`, `http://localhost:5080`.
     No redirect URI needed. Copy its **Client ID** - this is the one the server, the website and
     the Android app all use.
   - **Android**, once per signing key. Package name `com.dokanbd.shop`, SHA-1:
     - release key (`dokan-release.jks`, every published APK):
       `EC:49:28:49:27:4A:77:9E:EF:2A:B1:12:87:34:E4:76:6B:CD:B3:EE`
     - this PC's debug key (local test APKs):
       `23:99:9A:FA:72:7D:08:43:CE:44:A2:2D:71:57:7E:69:B9:9E:B8:8D`
4. Put the **web** client id in every place that builds or runs Dokan (never in the repo):
   ```
   # live API (Azure)
   az webapp config appsettings set -n dokan-service -g dokan-rg --settings Auth__GoogleClientId=<web client id>
   # released APKs (GitHub Actions)
   gh variable set GOOGLE_CLIENT_ID --body <web client id>
   # local API + the website that publish-to-api.ps1 builds
   cd backend\src\ECommerceSaaS.Api
   dotnet user-secrets set "Auth:GoogleClientId" <web client id>
   ```
5. Local test APK: `mobile\build-apk.ps1 -ApiUrl <url> -GoogleClientId <web client id>`.

The button "Continue with Google" then appears on the sign-in screen. First use creates the customer
from the Google email (confirmed, no password); later uses find them. Such an account is asked for a
mobile number once, at the first checkout, and from then on the number signs in too if they ever set a
password.

## 2. Email codes through Gmail - about 5 minutes

1. In the Google account that will send mail: *Manage your Google Account → Security → 2-Step
   Verification* (turn on) → *App passwords* → create one named Dokan. Copy the 16 letters.
2. Paste into the API secrets:
   ```
   cd backend\src\ECommerceSaaS.Api
   dotnet user-secrets set "Mail:Host" "smtp.gmail.com"
   dotnet user-secrets set "Mail:Port" "587"
   dotnet user-secrets set "Mail:UserName" "yourshop@gmail.com"
   dotnet user-secrets set "Mail:Password" "abcd efgh ijkl mnop"
   dotnet user-secrets set "Mail:From" "yourshop@gmail.com"
   dotnet user-secrets set "Mail:FromName" "Noakhali General Store"
   ```
3. Restart the API. Sign-ups with an email now receive "784977 is your code" from that address,
   and the code stops appearing on the screen.

Gmail allows about 500 messages a day from a normal account - far more than a shop signs up.

The same account sends the invoice PDF to customers who turn on *More → Email me my invoices*.

## 3. Push notifications through Firebase - about 20 minutes

Firebase Cloud Messaging is free at any volume. With it the shop's phones buzz the moment an
order is placed, and a customer who turns on *More → Notifications* hears each step of their
own order (confirmed, being packed, on its way, delivered, cancelled) in the language their app
is in. Without it the app simply never shows the switch and the API logs what it would have sent.

1. [console.firebase.google.com](https://console.firebase.google.com) → *Add project* (no
   Analytics needed).
2. **Server** - *Project settings → Service accounts → Generate new private key*. Save the JSON
   outside the repo, e.g. `H:\Secrets\firebase-service-account.json`, then:
   ```
   cd backend\src\ECommerceSaaS.Api
   dotnet user-secrets set "Push:CredentialsFile" "H:\Secrets\firebase-service-account.json"
   ```
   On Azure there is no file: base64-encode the JSON and store it as the app setting
   `Push__CredentialsBase64`. `Push:PublicUrl` (appsettings.json) is the https address a browser
   notification opens - Firebase refuses a relative link.
3. **Web app** - *Project settings → General → Your apps → Add app → Web*. Copy the config into
   `mobile\web\firebase-config.js` (start from `firebase-config.example.js`). The `vapidKey` is
   under *Cloud Messaging → Web Push certificates → Generate key pair*. Re-run `publish-to-api.ps1`.
4. **Android app** - *Add app → Android* with package name `com.dokanbd.shop` (see
   `android\app\build.gradle.kts`), download `google-services.json` into `mobile\android\app\`,
   rebuild the APK.
5. Restart the API. Sign in on a phone as the owner: the first sign-in asks to allow
   notifications. Place an order from another account - the owner's phone buzzes.
6. Every staff phone and open browser tab with *order.read* rings on a new order - even with
   the app closed on Android. *More → New order sound* picks the sound per device: bell chime,
   doorbell, cash register, a spoken "Please check new order" (English or Bangla), or off (the
   notification still shows, silently). Each row has a play button to preview.

All three files are git-ignored; each shop deployment brings its own.

## 4. What a customer sees, with nothing set up

Open app → shelf. Add to basket → "Sign in to order" → *Create account* with **phone + password**
(or email + password; the code shows on screen in test builds) → checkout → order. Everything in this
flow already works with zero outside services.

## 5. The app "store" - GitHub Releases, free, with in-app updates

Play Store costs money, so the Android app is published to the public repo
<https://github.com/mamun-akand/dokan-releases> (APKs only - the source stays private). The download
page is <https://mamun-akand.github.io/dokan-releases/>; give shops that link or a QR code of it.

**What a shop sees.** First install: open the link → *Download for Android* → open the file → allow
installs from this source (once). Every later version: the app checks on launch, shows "Dokan 1.2.0 is
ready" with the release note, and *Update now* downloads and opens the installer - two taps, data kept.
*Later* hides it until the next version; Profile keeps an "Update to 1.2.0" row. Setting the
`APP_MIN_BUILD` variable to a build number turns off *Later* for anything older (use it when the API
stops accepting an old build).

**Releasing a version** - the whole routine:

```
# 1. bump the version in mobile\pubspec.yaml, e.g. 1.2.0+3  (name+build; the build number must grow)
# 2. commit, then tag with the release note the shop will read (English, then Bengali):
git tag -a v1.2.0 -m "Photos load faster. Pay-later orders on the Due list.

ছবি দ্রুত লোড হয়। বাকি অর্ডার বাকির তালিকায়।"
git push origin v1.2.0
```

The *Release APK* workflow then builds `Dokan-arm64.apk` + `Dokan-arm32.apk` (signed, obfuscated),
publishes them with `latest.json` under the tag in dokan-releases, refreshes the download page, and
keeps the obfuscation symbols as a workflow artifact for 90 days. The tag must match the pubspec
version or the run stops. Also runnable by hand from the Actions tab with a typed note.

**One-time setup** (about 15 minutes):

1. `gh repo create mamun-akand/dokan-releases --public` (an empty public repo).
2. Create a fine-grained token at github.com → Settings → Developer settings → Fine-grained tokens:
   repository *dokan-releases* only, permission *Contents: Read and write*.
3. `mobile\release\setup-release-secrets.ps1 -ReleasesToken <token> -PayloadKey <API PayloadEncryption:Key>`
   uploads the keystore, its password, the payload key, `google-services.json` (both base64) and the API URL /
   shop code, and turns on GitHub Pages for the download page.
4. Google sign-in: add a second *Android* OAuth client in the Google Cloud project with the release
   key's SHA-1 `EC:49:28:49:27:4A:77:9E:EF:2A:B1:12:87:34:E4:76:6B:CD:B3:EE` (the debug one only
   covers builds from this PC).

**The keystore** `mobile\android\dokan-release.jks` (password in `mobile\android\key.properties`; both
git-ignored) is what makes updates install over the old version. Keep a copy outside this PC. A
different key means every phone must uninstall and reinstall once - which is also true for the
debug-signed APKs handed out before this was set up.

## 6. Product details from open databases - nothing to set up

Scanning or checking an item asks free, keyless product databases what the barcode is: Open Food Facts,
Open Beauty Facts and Open Products Facts (open data, ODbL; pictures CC BY-SA - credit "Open Food Facts"
where their pictures are shown), and UPCitemdb's free trial (100 reads a day for our server). Each barcode
is asked once and the answer kept in `ProductSourceCache`, and each source is held under its free limit, so
it costs nothing. They know imported packs; almost nothing made in Bangladesh - for those the reference list
and the other Dokan shops' saved items are the sources. Paid databases (Barcode Lookup, Go-UPC, EAN-Search,
Verified by GS1's API) are not used.

The table comes with migration `015_ProductSourceCache.sql`; until it is run the check still works, it
just asks the databases each time.
