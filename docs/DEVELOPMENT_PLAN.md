# DEVELOPMENT PLAN

Incremental. Each phase is built, compiled, tested and documented before the next one starts.
Nothing is marked done here unless it has actually been implemented and verified.

**Status:** `[ ]` not started · `[~]` in progress · `[x]` done and verified

---

## Phase 0 — Setup

- [x] Inspect workspace, toolchain, SQL Server instance
- [x] Project root at `H:\Projects\ECommerceSaaS`; git initialised
- [x] NuGet cache redirected to `H:\NuGetPackages` (`C:` had 0.2 GB free)
- [x] `docs/ARCHITECTURE.md`, `DATABASE.md`, `BUSINESS_RULES.md`, `API.md`, `DEVELOPMENT_PLAN.md`
- [x] **Open decisions signed off** (see §Open decisions below)

## Phase 1 — Foundation

Account → Branch → Warehouse hierarchy, identity, tenant isolation.

- [x] SQL: `Account`, `Branch`, `Warehouse`, `[User]`, `UserBranch`, `Role`, `Permission`,
      `RolePermission`, `UserRole`, `RefreshToken`, `NumberSeries`
- [x] Indexes (33) + seed: 21 Phase 1 permissions, 5 system roles, demo account `Noakhali General Store`
- [x] Database `ECommerceSaaS` created on `H:\SqlData\` (RCSI on, recovery SIMPLE)
- [x] Table scripts applied, schema verified — 0 foreign keys, no column named `Id`, every
      table has a PK on its domain ID column
- [x] `RunAll.ps1` rebuilds the database from nothing and is idempotent on re-run
- [x] Solution + 6 projects; EF Core scaffolded from SQL Server (11 entities, no navigation
      properties, `Application` proven free of any EF reference)
- [x] `ApiResponse<T>`, `PagedResult<T>` in `Shared/Models`
- [x] Exception middleware (typed exception → status code → envelope), request logging with a
      correlation id, Serilog to console + rolling file
- [x] Password hashing (PBKDF2 via `PasswordHasher<T>`, same blob the seed writes), JWT issue and
      validate, refresh-token rotation with replay detection, login lockout, per-IP rate limit
- [x] `TenantContextMiddleware` — resolves the account and the active branch, re-checks the
      security stamp against the database on every request
- [x] Permission-based authorization: `[RequirePermission("branch.create")]`, policy built on
      demand per code, checked against the token's permission claims
- [x] Repositories + services + controllers: auth, account, branch, warehouse, user, role,
      permission — 24 endpoints, all of API.md §3 and §5 Phase 1
- [x] Build clean (0 warnings), API runs, Swagger reachable at `/swagger`
- [x] Tests: 19 unit + 24 integration, all passing

**Exit criteria — met.** [`TenantIsolationTests`](../backend/tests/ECommerceSaaS.IntegrationTests/TenantIsolationTests.cs)
seeds a second account and proves, through the real HTTP pipeline, that the first account's owner
cannot read the second's branches or warehouses (404, not 403), cannot create a warehouse against
its branch, and cannot reach it with an `X-Branch-Id` header even holding an all-branch grant.

Also proven by test: a staff user confined to one branch is refused the other one on both the header
and the switch-branch route; `branch.read` does not imply `branch.create`; a user with no role holds
no permissions; five failed logins lock an account even against the right password afterwards; a
replayed refresh token kills the whole chain; a password change invalidates tokens that have not
expired; self-registration produces a Customer whatever the request says.

### One bug worth remembering

EF Core writes the CLR default for a property nobody assigned. `IsActive` on a freshly constructed
entity is `false`, so `UserBranch` and `UserRole` rows were inserted **inactive** and the column
default never applied — a user with a role and a branch who could reach nothing. Every insert now
sets `IsActive` explicitly. A column default is not a substitute for assigning the value.

---

## Phase 2 — Catalog

- [x] SQL: `Category`, `Brand`, `Unit`, `Item`, `ItemImage`, `ItemVariant`, `ItemBranchPrice`
      (7 tables, 13 indexes), plus 17 catalog permission codes
- [x] CRUD for all; search, category and brand filters, pagination, barcode lookup
- [x] Single price-resolution service method (BUSINESS_RULES §4.2) — `PricingService`
- [x] Branch price overrides: set, list and remove, on the caller's active branch
- [x] Tests: 9 unit on price resolution, 11 integration on the catalog

**Exit criteria — met.** The same item costs 415 in Joar Shahara and 430 in Bashundhara, proven by
[`CatalogTests`](../backend/tests/ECommerceSaaS.IntegrationTests/CatalogTests.cs) against real SQL
Server: Joar Shahara has a seeded override, Bashundhara falls through to the catalog price. Also proven:
another account's item is a 404 and its category cannot be borrowed, the item code is issued by the shop (`ITM-000001`) and cannot be changed, duplicate SKUs
are refused, a category holding items cannot be deleted, and a branch price applies to the branch
that set it and to no other.

### Decisions taken while building it

- **An item-level override does not reprice a variant.** R4.2 matches the override on the variant
  exactly. The alternative — an item-level override winning over a variant's own price — would make
  a shop's per-size pricing vanish the moment someone set a branch price, with nothing on screen to
  say why. To discount one size in one branch, override that size.
- **Overlapping price windows are legal and resolved deterministically**: the most recently started
  row wins, and ties go to the row written last. No index can forbid an overlap, so resolution has
  to have an answer rather than a hope.
- **Sorting by price uses the catalog price**, because ordering happens in the database and the
  branch override is applied to the page afterwards. A branch with overrides can show a page very
  slightly out of price order; the alternative is resolving prices for the entire catalog on every
  list request.
- **`Seed/04_CatalogPermissions.sql` back-fills existing accounts.** A shop that cloned the role
  templates before Phase 2 existed would otherwise be locked out of a feature its owner role is
  supposed to include.

## Cross-phase — Two languages `[BUILT]`

Everything is in English and Bengali: data, search, and the whole UI. Set as a rule on 2026-09-11,
applied the same day.

- [x] `Migrations/001_Bilingual.sql`: `NameBn` (and `DescriptionBn`, `ShortNameBn`,
      `VariantNameBn`) on every table with a user-visible name; applied in place to both databases
- [x] Seeds carry Bengali for every permission, role, unit, brand, category, item and variant
- [x] API responses carry both forms of every name; write DTOs accept `…Bn`; `search=` matches
      either script
- [x] App: ARB files for every UI string, a one-tap language switch on the login screen and in
      Profile, remembered on the device; Bengali digits for prices and counts in the Bangla UI;
      Hind Siliguri bundled as the one typeface for both languages; the language toggle is on every screen
- [x] Tests: 5 integration (search in each script, both names returned, Bengali written through the
      API reads back intact), 1 widget (the login screen in Bangla)

**Still English-only:** messages the *server* composes — `Invalid credentials`, `Branch code 'X' is
already used`. The app's own text is bilingual; server messages need a resource catalog keyed by
`Accept-Language`, which is a bounded piece of work not yet done.

## Phase 3 — Inventory and stock `[BUILT]`

- [x] SQL: `ItemBranchWarehouseStock` (persisted `AvailableQuantity`, unique business key),
      `InventoryHeader`, `InventoryRow`, `Supplier`, `PurchaseHeader`, `PurchaseRow`
- [x] Posting engine (`InventoryService.PostAsync`): the only code that moves stock. Direction is
      decided once from the transaction type and stored on the row; rows are applied in business-key
      order; a transfer writes both headers in one transaction and links them
- [x] Conditional-`UPDATE ... OUTPUT` stock mutation (`StockRepository.ApplyDeltaAsync`), row created
      on the first inward movement, average cost moved on costed inward movements only
- [x] Opening stock (once per item and warehouse), adjustment and damage (reason required),
      transfer; current stock, low stock, movement history; suppliers; purchases with post-to-stock
- [x] Tests: transfer moves both sides and a short source rolls both back; a posted purchase brings
      stock in; **two concurrent checkouts for the last unit end with exactly one order**

## Phase 4 — Customer `[BUILT]`

- [x] SQL: `Customer` (linked to `[User]` by `UserId`), `CustomerAddress`
- [x] A customer record is created the first time a signed-in user touches the cart, from the
      user's own name - nobody fills a form to start. Addresses: add, edit, delete, one default
- [x] Staff CRUD for walk-in customers. The Customer role holds the public catalog reads
      (`item.read`, `category.read`, `brand.read`, `unit.read`) and nothing else

## Phase 5 — Cart `[BUILT]`

- [x] SQL: `Cart`, `CartItem` (`AddedRate` for the "price changed" flag only)
- [x] add / update / remove / clear / coupon; the cart follows the active branch
- [x] `CartPricer`: six batch reads whatever the basket size - items, prices, stock, promotions,
      delivery terms, coupon - and a per-line issue list (Unavailable, OutOfStock,
      InsufficientStock, PriceChanged). `Branch.DeliveryCharge` / `FreeDeliveryAbove`
      (`Migrations/002`) decide the delivery line
- [x] Tests: delivery free above the threshold, promotion applied without a code, coupon per-customer
      limit refused with a reason

## Phase 6 — Order `[BUILT]`

- [x] SQL: `OrderHeader`, `OrderRow` (names copied in both languages), `OrderStatusHistory`
- [x] `CheckoutAsync` is R9.1 inside one unit of work: number from `NumberSeries`, header, rows,
      the Sales movement through the posting engine, history, coupon use, the pending payment;
      the cart is marked checked out only after commit
- [x] Transition table in `OrderStatus.CanTransition`; staff move forward one validated hop at a
      time with a history row each; confirmation opens a delivery; delivery marks the time
- [x] Cancellation (customer while Pending/Confirmed, staff until shipped) posts a `SalesReturn`
      movement - stock is never restored by a bare update - and fails the delivery
- [x] Tests: full checkout, client-supplied money and order number ignored, backwards transition
      refused, cancel returns stock with a SalesReturn on the books, another customer's order is
      a 404, staff routes are 403 to a shopper

## Phase 7 — Payment `[BUILT]`

- [x] SQL: `Payment`, `PaymentTransaction` (unique on provider + transaction id)
- [x] `IPaymentProvider` with `cash` and `mock` (HMAC-signed callbacks, `Payments:MockSecret`)
- [x] Status changes only from a verified callback or staff confirming cash; cash on delivery is
      recorded when the order is marked delivered by someone holding `payment.confirm`
- [x] Tests: forged signature is 401, a valid callback marks the order paid, **a replayed callback
      answers "duplicate" and credits nothing**

## Phase 8 — Delivery `[BUILT]`

- [x] SQL: `Delivery`, `DeliveryStatusHistory`; assign rider, progress with its own transition
      table; PickedUp / OutForDelivery / Delivered pull the order along
- [x] `GET /api/orders/{id}/tracking`: the steps to the door with the time each was reached

## Phase 9 — Promotions `[BUILT]`

- [x] SQL: `Coupon`, `CouponUsage`, `Promotion`, `PromotionItem`
- [x] Coupons: active, dates, branch, minimum, overall and per-customer limits, percentage cap;
      `UsedCount` is taken inside the order transaction so a limit cannot be overshot
- [x] Promotions: a per-item percentage or amount for a period, applied as a line discount with
      nothing to type; a branch's own promotion beats an account-wide one

## Phase 10 — Reports `[BUILT]`

- [x] sales-summary (with by-day), sales-by-branch, top-items, current-stock, low-stock,
      purchase-summary, order-summary (by status, today, awaiting confirmation, out for delivery),
      customer-summary. Grouped reads, tenant predicate first, branch-scoped, `report.read`

**Not built, on purpose:** `SalesHeader` / `SalesRow` - `OrderHeader` already is the sales document
and a second copy would drift from it. Reviews (§14) and a real payment gateway are the next
bounded pieces.

---

## Flutter

Built progressively against real endpoints — no hardcoded fake data once an endpoint exists.

- [x] Flutter 3.47.3 / Dart 3.13.3 installed at `H:\Tools\flutter`; `PUB_CACHE` moved to
      `H:\PubCache` because `C:` has under a gigabyte free
- [x] Project scaffold, Dio client with token and `X-Branch-Id` interceptors, one-shot refresh on
      401, Riverpod state, `shared_preferences` storage
- [x] Auth: splash, login, branch switching, sign out. The shop code is remembered, and a
      `?shop=CODE` link removes the field altogether
- [x] Shell: the shop is the app. Green header (shop, active branch, language pill, profile icon,
      search), category pills, product grid. Profile (branches, warehouses, roles, sign out) opens
      from the header - no dashboard, no bottom tabs
- [x] Catalog screens against the Phase 2 API: product grid with resolved branch prices, and a
      detail screen with gallery, options and saving. Design reference: Dribbble "Fresh Market"
- [x] Shopping: a lime "+" on every card that becomes a stepper once the item is in the basket; a
      cart bar with count and total; cart with savings, free-delivery nudge and coupon; one-screen
      checkout (address typed once and remembered, cash on delivery by default); order page with
      the timeline to the door; my orders; cancel while the shop has not started packing
- [x] Staff: the same order page carries one button for the next step; an orders board by status;
      "The shop today" (orders and sales today, awaiting confirmation, out for delivery, last 30
      days, best sellers); stock with a low-stock filter and a one-sheet adjustment
- [ ] Admin editing screens: items, categories, prices, purchases, coupons, users - all exist as API
      endpoints (Swagger) and are the next app work

**iOS.** An `.ipa` cannot be built on Windows — Xcode is macOS-only — so the app ships for now as an
installable **PWA**: served from the API's `wwwroot`, opened on the phone at `http://<pc-ip>:5080`,
and added to the Home Screen. The same codebase moves to TestFlight unchanged when an Apple
Developer account is in place. Rebuild and publish with
[`mobile/publish-to-api.ps1`](../mobile/publish-to-api.ps1); no API restart is needed for an
app-only change.

---

## Cross-cutting, done continuously

- [ ] Update these docs at the end of every phase — they describe what exists, not what is planned
- [ ] Build and test after every module; compilation errors are never allowed to accumulate
- [ ] Security checklist per module: authn, authz, tenant isolation, branch access, input
      validation, parameterised SQL, no sensitive data in logs or responses
- [ ] Performance: no N+1, no queries inside loops, pagination on every list, `AsNoTracking` on
      reads, projection instead of whole entities

---

## Settled decisions

Both were called out in the brief as requiring discussion. Both were signed off on 2026-09-11
and are now implemented.

1. **`PRIMARY KEY` on the domain ID column** ([DATABASE.md](DATABASE.md) §3) — **accepted**.
   `PK` on `AccountId`, `ItemId`, `HeaderId`, `RowId`, etc. — meaningful domain IDs, not a
   generic `Id`. Still **zero foreign keys** and zero navigation properties, both verified
   against the built database. Without it EF Core would map every table as keyless and every
   write would be raw SQL.

2. **Unique index on `ItemBranchWarehouseStock`** ([DATABASE.md](DATABASE.md) §6) — **accepted**.
   Unique on `(AccountId, BranchId, WarehouseId, ItemId, VariantId)`. Prevents duplicate stock
   rows, whose failure mode is silent and permanent corruption, and makes the hottest lookup in
   the system a single-row seek. Applied when the table is created in Phase 3.

3. **Column naming** — no retroactive renames. The schema stands as DATABASE.md specifies it;
   care over naming applies to columns introduced from Phase 2 onward.

## Environment notes

| | |
|---|---|
| SQL Server | 2022, instance `(localdb)\MSSQLLocalDB`, Windows auth. The default `MSSQLSERVER` instance is running but holds no project database. |
| Database files | `H:\SqlData\ECommerceSaaS.mdf` — `C:` has 0.6 GB free |
| Test database | `ECommerceSaaS_Test`, built by the integration tests from the same scripts: `.\RunAll.ps1 -Database ECommerceSaaS_Test -IncludeDemoData` |
| Run the API | `dotnet run --project backend/src/ECommerceSaaS.Api` — Swagger at `/swagger`; demo login `NGS` / `owner@noakhalistore.com` / `Admin@123` |
| .NET | 9.0.100, `dotnet-ef` 9.0.0 |
| NuGet cache | `H:\NuGetPackages` |
| Flutter | **not installed** |
| Connection string | user-secrets only, never committed |

The existing 5.58 GB NuGet cache at `C:\Users\The Mamun\.nuget\packages` was left in place.
Deleting it after the first successful restore would free that space on `C:`.
