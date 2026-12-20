# ARCHITECTURE

Multi-tenant, multi-branch e-commerce SaaS.

| | |
|---|---|
| Backend | ASP.NET Core 9 Web API (C#) |
| Data access | EF Core 9, **Database First** (scaffolded) |
| Database | SQL Server 2022 |
| Mobile | Flutter (single app, role-based navigation) |
| Auth | JWT access token + refresh token |

Status legend used throughout the docs: **[DESIGNED]** = specified, not yet built. **[BUILT]** = implemented and verified.

---

## 1. Core mental model

```
ACCOUNT  (tenant / shop / business)
   |
 BRANCH  (physical or business branch of the account)
   |
WAREHOUSE  (belongs to exactly one branch)
   |
 ITEM  (catalog, owned by the account)
   |
CURRENT STOCK  (Account + Branch + Warehouse + Item -> Quantity)
```

Transactions are always **Header + Row**:

```
InventoryHeader -> InventoryRow
PurchaseHeader  -> PurchaseRow
SalesHeader     -> SalesRow
OrderHeader     -> OrderRow
```

Every read and write of tenant data is scoped by `AccountId`, and by `BranchId` where the
data is branch-scoped. This is not optional and not a convenience — it is the security boundary.

---

## 2. Layering

```
HTTP Request
    |
[ Middleware ]  exception handling -> request logging -> auth -> tenant context
    |
Controller        thin. binds request, calls service, wraps result.
    |
IXxxService       interface
    |
XxxService        business rules, validation, tenant/branch checks, calculations
    |
IXxxRepository    interface
    |
XxxRepository     data access only. explicit joins. no business rules.
    |
AppDbContext      EF Core, scaffolded from SQL Server
    |
SQL Server
```

**Rules enforced by review:**

- Controllers contain no business logic and no `DbContext` access.
- Services never touch `DbContext` directly; they go through repositories.
- Repositories contain no business rules and never decide what a user is allowed to see —
  but they *do* mandatorily accept and apply tenant filters (see §5).
- Entities never cross the API boundary. Requests and responses are DTOs.
- All I/O is `async`/`await`, with `CancellationToken` threaded through.

### Deliberately excluded

No CQRS, no MediatR, no event sourcing, no microservices, no generic
`IRepository<T>`. Repositories are concrete and domain-specific
(`IItemRepository`, `IOrderRepository`), because the queries are domain-specific and
explicit joins cannot be usefully genericised.

---

## 3. Solution layout

```
backend/
├── ECommerceSaaS.sln
│
├── src/
│   ├── ECommerceSaaS.Api/                 ASP.NET Core host
│   │   ├── Controllers/                   auth, accounts, branches, warehouses, users, roles
│   │   ├── Middleware/                    ExceptionHandling, RequestLogging, TenantContext
│   │   ├── Authorization/                 [RequirePermission], policy provider, handler
│   │   ├── Filters/                       ValidationFilter (FluentValidation)
│   │   ├── Configuration/                 DI wiring for the Application layer
│   │   └── Program.cs                     JWT, Swagger, Serilog, rate limiting, pipeline order
│   │
│   ├── ECommerceSaaS.Application/         business layer, no EF dependency
│   │   ├── Interfaces/
│   │   │   ├── Repositories/
│   │   │   └── Services/
│   │   ├── Services/
│   │   ├── DTOs/
│   │   └── Validators/                    FluentValidation
│   │
│   ├── ECommerceSaaS.Infrastructure/      EF Core lives here and nowhere else
│   │   ├── Data/                          AppDbContext partials, connection factory
│   │   ├── Generated/                     scaffolded entities — DO NOT HAND-EDIT
│   │   ├── Repositories/
│   │   └── Security/                      password hashing, JWT token generation
│   │
│   └── ECommerceSaaS.Shared/              referenced by all layers
│       ├── Models/                        ApiResponse<T>, PagedResult<T>, TenantContext
│       ├── Constants/                     permission codes, transaction types, statuses
│       └── Helpers/
│
└── tests/
    ├── ECommerceSaaS.UnitTests/           services with mocked repositories
    └── ECommerceSaaS.IntegrationTests/    real SQL Server, real HTTP pipeline
```

Dependency direction: `Api -> Application -> Shared`, `Api -> Infrastructure -> Application, Shared`.
`Application` must never reference `Infrastructure` or EF Core — this is what keeps services testable
without a database.

---

## 4. Scaffolded code is not hand-edited

`Infrastructure/Generated/` is produced by `dotnet ef dbcontext scaffold` and is overwritten
on every re-scaffold. Anything hand-written that belongs with the DbContext goes in a
**partial class** under `Infrastructure/Data/` instead.

The scaffold command is checked in at [`database/Scripts/scaffold.ps1`](../database/Scripts/scaffold.ps1)
so the regeneration is reproducible and reviewable.

Scaffolding is run with `--no-onconfiguring` (no connection string in generated code) and
`--data-annotations` off (fluent configuration only, so the generated file stays diffable).

---

## 5. Tenant context

`TenantContext` is resolved **once per request** from the validated JWT, never from the request body,
query string, or a client-supplied header:

```csharp
public sealed record TenantContext
{
    public int    AccountId       { get; init; }
    public int    UserId          { get; init; }
    public int    BranchId        { get; init; }   // the *active* branch for this request
    public bool   HasAllBranches  { get; init; }
    public IReadOnlySet<int> AllowedBranchIds { get; init; }
    public IReadOnlySet<string> Permissions   { get; init; }
}
```

**Resolution order for the active branch:**

1. Client may send `X-Branch-Id`.
2. Middleware checks it against `AllowedBranchIds` (or `HasAllBranches`).
3. If absent, the user's default branch is used.
4. If present but not allowed → `403 Forbidden`. The request never reaches the controller.

`AccountId` is taken from the token **only**. There is no code path that reads an `AccountId`
from client input. A request that carries an `accountId` in its body is not rejected — the value is
simply ignored and overwritten, because rejecting it leaks whether the guess was right.

Repository method signatures take tenant scope as explicit leading parameters so that
omitting the filter is a compile error rather than a silent data leak:

```csharp
Task<Item?> GetByIdAsync(int accountId, int itemId, CancellationToken ct);
Task<PagedResult<Item>> SearchAsync(int accountId, int branchId, ItemFilter filter, CancellationToken ct);
```

See [BUSINESS_RULES.md](BUSINESS_RULES.md) §1–§3 for the full isolation rules.

---

## 6. Request pipeline

Order matters. Registered in `Program.cs` as:

```
ExceptionHandlingMiddleware   catch-all -> ApiResponse envelope, no stack traces to client
RequestLoggingMiddleware      correlation id, method, path, status, elapsed ms
Swagger                       development only
UseHttpsRedirection
UseRateLimiter                per-IP window on login, register and refresh
UseAuthentication             JWT validation
UseAuthorization              permission policy checks
TenantContextMiddleware       resolve + validate account & active branch (answer kept in StaleCache)
CacheInvalidationMiddleware   after any successful write: the account's cached reads go stale
Controllers
```

Outside `/api`, unsealed and unauthenticated: `GET /health` (never touches the database; the uptime
pinger in the public dokan-releases repo hits it every 5 minutes so the free App Service never
unloads) and `GET /health/wake` (starts one background `SELECT 1` so the serverless database
resumes; the app calls it at launch and when the first item lands in a basket).

`TenantContextMiddleware` runs *after* authorization so it can rely on an authenticated principal.

The 401 and 403 that authentication and authorization produce on their own are rewritten into the
same envelope by `JwtBearerEvents`, so a caller never sees an empty body from those two.

Rate limiting is `RateLimit:LoginPermitLimit` requests per `RateLimit:WindowMinutes` per IP
(10 per minute by default), and answers `429` in the standard envelope.

---

## 7. API response envelope

Every endpoint returns the same shape. See [API.md](API.md) §1.

```json
{ "success": true,  "message": "Operation successful", "data": { }, "errors": null }
{ "success": false, "message": "Insufficient stock",   "data": null, "errors": [ ] }
```

Implemented as `ApiResponse<T>` in `Shared/Models`. Controllers return
`Ok(ApiResponse<T>.Ok(dto))` / the exception middleware produces failures — controllers do not
hand-build error envelopes, so the shape cannot drift between modules.

---

## 8. Error handling

Business failures are thrown as typed exceptions from services and translated centrally:

| Exception | HTTP | Envelope message |
|---|---|---|
| `ValidationException` | 400 | field errors in `errors` |
| `UnauthorizedException` | 401 | `Invalid credentials` |
| `ForbiddenException` | 403 | `You do not have access to this branch` |
| `NotFoundException` | 404 | `Item not found` |
| `ConflictException` | 409 | `Insufficient stock` |
| anything else | 500 | `An unexpected error occurred` + correlation id |

SQL exceptions, connection strings and stack traces are logged internally and **never** returned
to the client. The client receives the correlation id so a report can be tied to a log entry.

---

## 9. Logging

Serilog, structured, to console + a daily rolling file under `backend/src/ECommerceSaaS.Api/logs/`
(14 files retained). Every entry carries the request's `CorrelationId`, pushed into the log context
by `RequestLoggingMiddleware`.

Logged today: authentication failures (unknown account, unknown user, bad password, lockout),
branch-access denials, refresh-token replay, password changes, and every create / update / delete of
a branch, warehouse, user, role or grant — each with the acting user and account. Later phases add
order creation, stock mutations and payment events.

Never logged: passwords, password hashes, security stamps, JWT secrets, access or refresh tokens,
card data. This holds because **no request or response body is ever logged** and no DTO is passed to
a log call — entries name ids and outcomes, never payloads. There is no redaction policy to trust,
because there is nothing to redact.

---

## 10. Concurrency and transactions

Multi-table writes run inside a single `IDbContextTransaction`. Stock decrements use a
conditional `UPDATE ... WHERE Quantity >= @qty` and check the affected row count, so two
concurrent checkouts cannot both take the last unit. Full detail in
[BUSINESS_RULES.md](BUSINESS_RULES.md) §7 and [DATABASE.md](DATABASE.md) §9.

---

## 11. Flutter application

Single app, role-based navigation (chosen 2026-09-10).

```
lib/
├── core/          dio client, interceptors, error mapping, secure token storage
├── models/        DTOs mirroring the API contract
├── services/      one service per API module
├── state/         Riverpod providers (auth, tenant/branch, cart)
├── shell/         role-based router: customer shell vs admin shell
└── features/
    ├── auth/
    ├── customer/  home, catalog, product, cart, checkout, orders, profile
    └── admin/     dashboard, branch switch, items, inventory, orders, reports
```

The Dio interceptor attaches the access token and the active `X-Branch-Id`, and transparently
refreshes on `401`. The app holds **no** business logic: no price maths, no stock maths, no
permission decisions. It renders what the backend returns. A role hidden in the UI is a
convenience, never a control — the backend re-checks every permission.

---

## 11a. Instant: nothing waits for the database

The production database is the free Azure SQL serverless tier, which pauses after an idle hour and
takes about 50 s to resume (measured 2026-09-19), and cannot be kept awake for free. Four rules make
that invisible to shoppers; they hold for every screen and every feature, including notifications.

1. **Screens paint from the phone first.** `ReadCache` (`core/read_cache.dart`) keeps the raw JSON
   of every GET in SharedPreferences (capped at 1.5 MB, oldest out). Providers go through
   `cacheFirst(ref, request)` (`state/cache_first.dart`): a cached reply is returned at once and,
   if older than 15 s, refreshed behind it (`invalidateSelf` when the fresh copy lands); only with
   nothing cached does the provider wait, and then `liveWithWake` retries through the wake-up
   window instead of failing at the first 20 s timeout. `serverStateProvider` tells the skeletons
   to say "Opening the shop…". The catalog shipped inside the APK (`assets/seed/catalog.json`,
   written by `tool/seed_catalog.dart` at release time) seeds the cache, so even a first open shows
   real products. Auth restore trusts the cached session/shop and confirms it in the background;
   only a real 401 signs the user out. There is no logo splash: the first frame is the shop.
2. **Wake on intent - and only then.** The free tier rations *awake hours* (100,000 vCore-seconds
   a month at a 0.5 vCore floor, and the database cannot pause sooner than 60 minutes after its
   last touch, so every touch costs an hour). Therefore a read never wakes the database: the
   server refreshes a stale entry only while `DatabaseWaker.IsAwake` (something used it within
   the last 55 minutes); otherwise the stale copy is served and the database sleeps on. What does
   wake it: a write (order, status change, admin edit) and `ApiClient.wake()` from the checkout
   screen opening - never launch, never browsing, never a basket add.
3. **Notifications carry the data.** Every order push includes `summary` (an `OrderListResponse`
   as JSON). `ReadCache.applyOrder` writes it into every cached order list and detail before any
   fetch, so the staff list and the customer's status change the instant the push lands; the fetch
   behind it only confirms. Pictures are kept on disk (`cached_network_image`).
4. **The server answers reads from memory.** `Api/Caching/StaleCache` is stale-while-revalidate for
   shop, categories, brands, offers, item lists/details, order lists/details and the tenant
   resolution itself (keys start with the account id; see `StaleKeys`). A miss waits for the
   database; a stale hit answers now and refreshes on a background scope. Any successful non-GET
   for an account marks that account's entries stale (`CacheInvalidationMiddleware`). Checkout is
   idempotent through `ClientOrderId` (`CheckoutOnce`, 15 min, in memory), so the app can retry a
   timed-out order without a second one appearing.

Honesty rule: money actions never fake success. "Order placed" appears only when the server said so;
meanwhile the button says what is happening ("Placing your order…" / "The shop is waking up…").

On iOS, the web app on the home screen locks `html, body` (`position: fixed; overflow: hidden`) and
resets the scroll after the keyboard closes, so taps keep matching what is drawn; the header/bottom
bar auto-hide is off on the web and uses hysteresis on Android (`ChromeFolder`).

---

## 12. Decision log

| # | Decision | Rationale |
|---|---|---|
| 1 | Project root `H:\Projects\ECommerceSaaS` | `C:` had 0.2 GB free; NuGet cache redirected to `H:\NuGetPackages` |
| 2 | Single Flutter app, role-based nav | User choice, 2026-09-10 |
| 3 | Windows auth to SQL Server for dev | User choice; connection string via user-secrets, never committed |
| 4 | `PRIMARY KEY` on the domain ID column, **no foreign keys anywhere** | Signed off 2026-09-11. See [DATABASE.md](DATABASE.md) §3. Verified against the built database: 0 foreign keys, no column named `Id`, every table keyed |
| 5 | No generic `IRepository<T>` | Queries use explicit joins; a generic base would be bypassed immediately |
| 6 | Database hosted on `(localdb)\MSSQLLocalDB` | Data files still live on `H:\SqlData\`; `C:` has 0.6 GB free. The default `MSSQLSERVER` instance is running but holds no project database |
| 7 | Scaffolding uses Infrastructure as its own startup project | `EntityFrameworkCore.Design` is `PrivateAssets="all"`, so it does not flow to Api — and keeping it that way is what stops EF leaking out of Infrastructure |
| 8 | Repositories return DTOs, not entities | `Application` cannot see `Infrastructure.Generated`, so the projection happens in the query. One less mapping pass, and an entity cannot reach a controller by accident |
| 9 | Permission codes in the access token, security stamp checked per request | Authorization costs no query; a revoked user or a changed password is still stopped on the next request, because `TenantContextMiddleware` re-reads the stamp (R13.2) |
| 10 | LINQ **query syntax** throughout the data layer | User preference, 2026-09-11. Reads like the SQL it becomes; joins are explicit, which suits a schema with no navigation properties |
| 11 | Integration tests build their own database `ECommerceSaaS_Test` | From the same checked-in scripts, so a schema change nobody scripted fails the test run. `00_CreateDatabase.sql` takes the name as a sqlcmd variable for exactly this |
| 12 | Login rate limit is configuration, not a constant | The test suite signs in far more often than a person does; the limit is 10/minute per IP in `appsettings.json` and raised only for tests |
| 13 | **Everything in two languages**, English and Bengali — data, search, UI | User rule, 2026-09-11. Bilingual data is `Name`/`NameBn` columns, not a translation table (exactly two languages); responses carry both and the client picks, so switching needs no refetch; search matches either script. See [DATABASE.md](DATABASE.md) §1.7 |
| 14 | `database/Migrations/` for changes to shipped tables | A table script is day one; a migration is a change, guarded by `COL_LENGTH` so it applies once. An existing database upgrades in place — the test database did, without a rebuild |
| 15 | The app bundles Hind Siliguri as its one typeface | Flutter would otherwise fetch a Bengali font from `fonts.gstatic.com` on first use. Bengali is half the users' language, not a fallback, so the glyphs ship with the app (SIL OFL 1.1). Hind Siliguri is the face most Bangla apps use, and its Latin matches, so English and Bangla read as one font; in Bangla the text scale is ~8% larger with taller lines. The language toggle is on every screen, one tap |
| 16 | UI strings live in ARB files, never inline | `app_en.arb` / `app_bn.arb`. A screen with only one language is unfinished; in the Bengali UI, numbers and prices use Bengali digits |
| 17 | One posting engine moves stock | `InventoryService.PostAsync` is the only code that touches `ItemBranchWarehouseStock`. Opening stock, purchases, orders and cancellations all go through it, so the direction rule and the conditional update exist once. Rows are applied in business-key order so two documents cannot deadlock |
| 18 | Checkout is one unit of work, and the engine nests inside it | `IUnitOfWork` opens an EF transaction on the request's DbContext; every repository shares it. A nested `BeginAsync` is a no-op, so the posting engine inside checkout joins the checkout transaction rather than opening a second one |
| 19 | The cart stores what, the pricer works out everything else | `CartPricer` re-prices the basket on every read from six batch queries. The cart screen and checkout call the same code, so they cannot quote different totals, and stock is reported per line instead of refused at add time (R8.4) |
| 20 | Orchestrating services take the concrete type | `OrderService` takes `CartService` and `CustomerService`, not their interfaces, because it needs their internal steps (`HeaderAsync`, `AddAddressAsync`). Each is registered once; the interface resolves to the same scoped instance |
| 21 | Delivery drives the order, not the other way round | The rider's app marks the delivery; PickedUp / OutForDelivery / Delivered advance the order through `OrderService.AdvanceAsync`, which walks the transition table one validated hop at a time and writes each to history. Cash on delivery is recorded at that last hop when the caller may confirm cash |
| 22 | `OrderHeader` is the sales document | `SalesHeader` / `SalesRow` from the original design were not created; a second copy of the same money would drift. Reports read `OrderHeader` |
| 23 | The app never adds up | Every amount on every screen is a server number. The lime "+" control, the cart bar and the cart screen read one `cartProvider`, and every change replaces it with what the server sent back |
| 24 | The invoice is the order, drawn fresh | `GET /api/orders/{id}/invoice` renders a bilingual A4 PDF (QuestPDF, Community licence; Hind Siliguri embedded so Bengali shapes) from `OrderResponse` - no invoice table, no second set of numbers, and an order adjusted at the door prints as delivered. The app prints it (`printing`: OS dialog on a phone, browser dialog on the web) automatically when staff mark Out for delivery, and offers Print / Share on the order page. A customer who turned on `Customer.EmailInvoices` (migration 008, `PUT /api/customers/me/invoice-email`) gets the PDF by email the first time the order passes Out for delivery: `OrderService.QueueInvoiceIfLeaving` runs after the commit and hands a job to `InvoiceMailWorker`, so mail can never fail or slow the delivery |
| 25 | Push is a courtesy, never the record | Firebase Cloud Messaging (free) behind `IPushSender`; `DeviceToken` (migration 009) is one row per signed-in device, keyed by token so a phone that changes hands follows the new person, holding the language the app was in. `PushService.NewOrderAsync` tells every device of every staff member with `order.read` in the order's branch the moment an order is placed; `OrderStatusAsync` tells the customer's devices when their order is confirmed, packed, on its way, delivered, cancelled or returned (not Shipped/Completed, which the app does not show). Both run after the commit through `OrderService.TellCustomerAsync`, swallow every failure, and drop tokens Firebase reports dead. The app decides per device with one switch (More → Notifications): staff default on, a shopper off until they ask; without a Firebase project the switch does not exist and the API logs what it would have sent |
| 13 | Price resolution is one batch method, and everything else wraps it | `ResolveManyAsync` is the single implementation of R4.2. A page of fifty products costs three queries, not a hundred and fifty, and there is one place to change when pricing gains a rule |
| 14 | The app is served from the API's `wwwroot` | One origin, one address for a phone on the LAN, and no CORS in the way. `UseRouting` is called explicitly after `UseStaticFiles`, or the SPA fallback claims every asset |
| 15 | Forest green and lime, after the Dribbble "Fresh Market" reference | Deep green header and primary, white cards on off-white, and lime spent only on the action that moves a sale forward (add, continue). Nothing on a shopper screen that does not help them buy: no dashboard, no bottom tabs, no badges, no staff facts on the detail page |
