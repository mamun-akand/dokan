<div align="center">

<img src="docs/brand/dokan-logo-1024.png" width="110" alt="Dokan logo">

# Dokan · দোকান

**An online grocery shop platform for neighbourhood stores, in English and Bengali.**
Website + Android app + shop management, live for a real store in Bangladesh.

[![Live website](https://img.shields.io/badge/Live-website-2A6B4F?style=for-the-badge)](https://dokan-service.azurewebsites.net/?shop=NGS)
[![Android app](https://img.shields.io/badge/Download-Android%20app-B5E26B?style=for-the-badge&logo=android&logoColor=14382C&labelColor=B5E26B)](https://mamun-akand.github.io/dokan-releases/)
[![Version](https://img.shields.io/github/v/release/mamun-akand/dokan-releases?style=for-the-badge&label=version&color=14382C)](https://github.com/mamun-akand/dokan-releases/releases/latest)

![.NET 9](https://img.shields.io/badge/.NET-9-512BD4?logo=dotnet&logoColor=white)
![Flutter](https://img.shields.io/badge/Flutter-Android%20%7C%20Web-02569B?logo=flutter&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Azure%20SQL-CC2927?logo=microsoftsqlserver&logoColor=white)
![Azure](https://img.shields.io/badge/Hosted%20on-Azure-0078D4?logo=microsoftazure&logoColor=white)
![GitHub Actions](https://img.shields.io/badge/CI%2FCD-GitHub%20Actions-2088FF?logo=githubactions&logoColor=white)

</div>

![Dokan poster](docs/images/poster.png)

---

## Contents

- [Try it now](#-try-it-now)
- [What is Dokan?](#-what-is-dokan)
- [Screenshots](#-screenshots)
- [How an order works](#-how-an-order-works)
- [Features](#-features)
- [Architecture](#-architecture)
- [Tech stack](#-tech-stack)
- [Run it on your machine](#-run-it-on-your-machine)
- [Project structure](#-project-structure)
- [Documentation](#-documentation)
- [Author](#-author)

---

## 🚀 Try it now

No account and no installation are needed to look around.

| | Link | Works on |
|---|---|---|
| 🌐 **Website** | **[dokan-service.azurewebsites.net](https://dokan-service.azurewebsites.net/?shop=NGS)** | Any browser: computer, phone or iPhone |
| 📱 **Android app** | **[mamun-akand.github.io/dokan-releases](https://mamun-akand.github.io/dokan-releases/)** | Android phones |
| 📦 **All app versions** | [github.com/mamun-akand/dokan-releases/releases](https://github.com/mamun-akand/dokan-releases/releases) | Android phones |

<img src="docs/images/qr-download.svg" width="150" align="right" alt="QR code to the Android download page">

### Open the website (fastest)

1. Open **https://dokan-service.azurewebsites.net/?shop=NGS**.
   The site runs on a free server that sleeps when nobody uses it, so **the first visit can take up to 30 seconds**. After that it is fast.
2. The shop opens in Bengali. Tap **“English”** in the top-right corner, and the whole app switches language.
3. Browse categories, search for a product (try *rice*, *eggs* or *চাল*), open the **Offers** tab and add items to the basket.
4. On a computer you get the full website layout. On a phone you get the app layout.

### Install the Android app

1. On an Android phone, open **https://mamun-akand.github.io/dokan-releases/**, or scan the QR code.
2. Tap **Download**. If Chrome warns about the file, tap **“Download anyway”**.
3. Open the downloaded file and tap **Install**. The first time, Android asks you to *allow installs from this source*: turn it on and go back.
4. Open **Dokan**. Later versions update from inside the app.

> [!NOTE]
> **This is a real shop with real staff.** Browsing, searching and filling a basket are safe to try. Please **don't complete a checkout** unless you really want groceries delivered in the shop's area (Noakhali General Store, Dhaka).

---

## 🛒 What is Dokan?

*Dokan* (দোকান) means **“shop”** in Bengali.

Most neighbourhood grocery stores in Bangladesh take orders by phone call and keep stock on paper. Dokan gives such a store **its own online shop** and the tools to run it:

- **Customers** browse the full catalog with pictures and prices, in English or Bengali, and order for home delivery. They pay cash at the door.
- **Staff** get a ringing alert for every new order. They pack it, adjust it when something is out of stock, and mark it delivered.
- **Owners** manage items, prices, stock, branches, coupons and their team from the same app.

One codebase serves the **website**, the **Android app** and the **desktop web layout**. The platform is **multi-tenant**: every shop has its own code, catalog, branches and staff.

---

## 📸 Screenshots

<table>
<tr>
<td width="62%"><img src="docs/images/website-desktop.png" alt="Website on a computer"></td>
<td width="19%"><img src="docs/images/app-english.png" alt="App in English"></td>
<td width="19%"><img src="docs/images/app-bangla.png" alt="App in Bengali"></td>
</tr>
<tr>
<td align="center"><b>Website</b>: desktop layout</td>
<td align="center"><b>App</b>: English</td>
<td align="center"><b>App</b>: বাংলা</td>
</tr>
</table>

---

## 🔄 How an order works

![How an order travels](docs/images/how-it-works.png)

| Step | Who | What happens |
|---|---|---|
| 1 | **Customer** | Browses as a guest and fills the basket. Signs in only at checkout, with phone, email or Google. Applies a coupon. |
| 2 | **System** | Checks stock, prices the basket on the server, creates the order and reserves the stock. |
| 3 | **Shop phone** | A push notification rings like a phone call until a staff member answers. |
| 4 | **Staff** | Packs the order. Items that are short come off, extra items the customer asked for go on, and money and stock follow. |
| 5 | **Delivery** | Marking it *Out for delivery* prints a bilingual PDF invoice. Cash is collected at the door, and partial payments and returns are handled. |
| 6 | **Owner** | Sees sales, dues, stock movements and price history for every branch. |

---

## ✨ Features

<table>
<tr><th>👤 Customers</th><th>🧑‍🍳 Staff</th><th>🏪 Shop owners</th></tr>
<tr valign="top">
<td>

- Browse without an account
- Search in English **or** Bengali
- Categories, brands and filters
- Offers, coupons and free-delivery rules
- Sign in with phone, email or Google
- Order history, re-order, edit or re-open
- Ask for items the shop doesn't list yet
- Find the nearest branch on a map
- Invoices by email

</td>
<td>

- New orders **ring like a call**
- Pack, adjust and deliver orders
- Remove short items and add requested ones
- Cash collection, partial payment, returns
- **Counter sale** (point of sale) for walk-in customers
- Printable PDF invoices

</td>
<td>

- **Scan a barcode** to add an item; details fill in from a 79,000-product reference
- Excel import for items and prices
- Stock, opening stock and price history
- Several branches and warehouses
- Team members with roles and permissions
- Branch locations on the map
- Shop setup checklist

</td>
</tr>
</table>

**Also built in:** whole-app language switching, opening from saved data with no splash screen, an in-app updater for Android, and a desktop website layout on wide screens.

---

## 🏗 Architecture

```mermaid
flowchart LR
    subgraph Clients
        W["🌐 Website<br/>Flutter Web"]
        A["📱 Android app<br/>Flutter"]
    end
    subgraph Azure["Azure App Service"]
        API["ASP.NET Core 9 Web API<br/>JWT · rate limits · encrypted payloads"]
    end
    DB[("Azure SQL<br/>SQL Server")]
    FCM["Firebase Cloud Messaging<br/>order ring"]
    GH["GitHub Releases<br/>APK + update feed"]

    W -- HTTPS --> API
    A -- HTTPS --> API
    API --> DB
    API -- push --> FCM --> A
    A -- checks for updates --> GH
```

- **Clean, layered backend:** `Api` (controllers, auth, middleware) → `Application` (services, rules, validation) → `Infrastructure` (EF Core, PDF, mail, push) → `Shared`.
- **Database first:** 44 tables and versioned SQL migrations live in [`database/`](database). One posting service is the only code that moves stock, so every change is recorded.
- **Multi-tenant:** each request runs inside a shop (tenant) context, so shops never see each other's data.
- **Security:** hashed passwords, short-lived JWTs with refresh tokens, role and permission checks, AES-GCM encrypted API payloads, rate limiting, and cost prices hidden from shoppers. See [`docs/SECURITY.md`](docs/SECURITY.md).
- **Fast start:** screens show saved data instantly and refresh in the background. The server caches the catalog.
- **Zero running cost:** everything runs on free tiers (Azure F1, free Azure SQL, Firebase, GitHub Pages and Releases, OpenFreeMap).

---

## 🧰 Tech stack

| Area | Technology |
|---|---|
| **Backend** | C#, .NET 9, ASP.NET Core Web API, Entity Framework Core, FluentValidation, Serilog, Swagger |
| **Database** | SQL Server / Azure SQL, versioned SQL migrations and seed scripts |
| **App** | Flutter (Android + Web), Dart, Riverpod, Dio, ARB localisation (English / Bengali) |
| **Documents** | QuestPDF (bilingual invoices), ClosedXML (Excel import and export) |
| **Device features** | Barcode scanner (mobile_scanner), maps (MapLibre + OpenFreeMap), push notifications (Firebase) |
| **Cloud** | Azure App Service, Azure SQL, Firebase Cloud Messaging |
| **CI/CD** | GitHub Actions: API deploy to Azure (OIDC sign-in, no stored passwords), signed and obfuscated Android builds, release feed on GitHub Pages |
| **Testing** | xUnit, Moq, ASP.NET Core integration tests (~190 tests) |

---

## 💻 Run it on your machine

### Requirements

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB, Express or Developer) and `sqlcmd`
- [Flutter](https://docs.flutter.dev/get-started/install) 3.47+ (Dart 3.13+)
- Windows PowerShell for the helper scripts

### 1. Create the database

```powershell
cd database\Scripts
.\RunAll.ps1 -IncludeDemoData        # creates "ECommerceSaaS" on (localdb)\MSSQLLocalDB with a demo shop
```

### 2. Start the API

```powershell
cd backend\src\ECommerceSaaS.Api
dotnet user-secrets set "ConnectionStrings:Default" "Server=(localdb)\MSSQLLocalDB;Database=ECommerceSaaS;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:Key" "<any random text, 32 characters or more>"

$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --urls http://localhost:5080 --no-launch-profile
```

Swagger opens at **http://localhost:5080/swagger**. Development settings use a throwaway encryption key and show email codes in the response, so you can sign up without a mail server.

### 3. Start the app

```powershell
cd mobile
flutter pub get
flutter run -d chrome --dart-define=API_BASE_URL=http://localhost:5080 --dart-define=SHOP_CODE=NGS --dart-define=PAYLOAD_KEY=dev-only-payload-key-change-me-before-shipping-0123456789
```

To use an Android phone or emulator instead, replace `-d chrome` with your device and use your computer's network address in `API_BASE_URL`.

### 4. Run the tests

```powershell
cd backend
dotnet test
```

Optional services (Google sign-in, email through Gmail, push notifications, release signing) are explained step by step in [`docs/FREE_SETUP.md`](docs/FREE_SETUP.md).

---

## 📁 Project structure

```
dokan/
├── backend/                     .NET 9 solution
│   ├── src/
│   │   ├── ECommerceSaaS.Api/              controllers, auth, middleware, Program.cs
│   │   ├── ECommerceSaaS.Application/      services, business rules, validators, DTOs
│   │   ├── ECommerceSaaS.Infrastructure/   EF Core, PDF invoices, mail, push, payments
│   │   └── ECommerceSaaS.Shared/           constants and shared types
│   └── tests/                              unit and integration tests
├── database/                    tables, indexes, views, migrations, seed data, scripts
├── mobile/                      Flutter app (Android + Web)
│   ├── lib/features/            screens: shop, basket, checkout, orders, staff, setup …
│   ├── lib/state/               Riverpod state
│   ├── lib/l10n/                English and Bengali text
│   └── release/                 download page and posters
├── docs/                        architecture, API, database, business rules, setup guides
└── .github/workflows/           deploy API to Azure, build and publish Android releases
```

---

## 📚 Documentation

| Document | What it covers |
|---|---|
| [ARCHITECTURE.md](docs/ARCHITECTURE.md) | System design, layers, decisions |
| [BUSINESS_RULES.md](docs/BUSINESS_RULES.md) | How orders, stock, prices, payments and deliveries behave |
| [DATABASE.md](docs/DATABASE.md) | Tables, relations and the posting engine |
| [API.md](docs/API.md) | Endpoints |
| [SECURITY.md](docs/SECURITY.md) | Authentication, encryption, rate limits |
| [SHOP_SETUP.md](docs/SHOP_SETUP.md) | How a shop owner sets up a new shop |
| [FREE_SETUP.md](docs/FREE_SETUP.md) | Hosting and services on free tiers only |
| [DEVELOPMENT_PLAN.md](docs/DEVELOPMENT_PLAN.md) | How the project was planned and built, phase by phase |

---

## 👤 Author

**Abdullah Al Mamun**, Software Engineer
GitHub: [@mamun-akand](https://github.com/mamun-akand)

Designed and built end to end: product, backend, database, app, cloud and releases.

<sub>© 2026 Abdullah Al Mamun. All rights reserved. The source is published so it can be reviewed and read; please ask before reusing it. The shop name, logo and product pictures belong to their owners.</sub>
