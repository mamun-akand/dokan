
| PUT | `/api/orders/{headerId}/lines` | staff, `order.update`: the delivery list as agreed with the customer (R9.7); a missing line is removed, a new item added at today's price |# API

Base URL: `/api`. All endpoints return JSON. All timestamps are UTC ISO-8601.

---

## 1. Response envelope

Every endpoint — success or failure — returns this shape. There are no bare payloads and no
alternative error formats.

**Success**

```json
{
  "success": true,
  "message": "Operation successful",
  "data": { },
  "errors": null
}
```

**Failure**

```json
{
  "success": false,
  "message": "Something went wrong",
  "data": null,
  "errors": null
}
```

**Validation failure** — `errors` is populated per field:

```json
{
  "success": false,
  "message": "Validation failed",
  "data": null,
  "errors": [
    { "field": "quantity", "message": "Quantity must be greater than 0" },
    { "field": "warehouseId", "message": "Warehouse is required" }
  ]
}
```

**Paged data** — `data` carries the page envelope:

```json
{
  "success": true,
  "message": "Operation successful",
  "data": {
    "items": [ ],
    "totalCount": 132,
    "pageNumber": 1,
    "pageSize": 20,
    "totalPages": 7
  },
  "errors": null
}
```

A `500` response also carries `correlationId` so a user report can be matched to a log entry.
Stack traces and SQL details are never returned.

---

## 2. Status codes

| Code | Used for |
|---|---|
| 200 | successful read or update |
| 201 | resource created (`Location` header set) |
| 400 | validation failure |
| 401 | missing, expired or invalid token |
| 403 | authenticated, but no permission or no access to the requested branch |
| 404 | not found **or** belongs to another account (deliberately indistinguishable) |
| 409 | business conflict — insufficient stock, duplicate code, invalid status transition |
| 429 | rate limit exceeded (login and other sensitive endpoints) |
| 500 | unhandled — logged with a correlation id |

---

## 3. Authentication and headers

```
Authorization: Bearer <access token>
X-Shop-Code: NGS            visitors only: names the shop when there is no token
X-Branch-Id: 10             optional; must be a branch the user (or the shop) has
X-Correlation-Id: <guid>    optional; echoed back, generated if absent
```

Every timestamp is UTC and is written with a trailing `Z` (`2026-09-11T19:45:48.519Z`), so a phone in
Dhaka shows it as 1:45 AM the next day - its own time. Timestamps sent in carry an offset or are taken as UTC.

Access token lifetime 15 minutes; refresh token 14 days, rotated on every use.
`X-Branch-Id` is a *request*, not an assertion — the backend validates it against `UserBranch`
and returns `403` if it is not permitted. If omitted, the user's default branch is used.

**Visitors.** The shelf is open before anyone signs in. A request with no token and an
`X-Shop-Code` header gets a *guest* context: that shop, its default branch (or the one in
`X-Branch-Id`, provided it is the shop's), and read permissions on the catalogue. Only endpoints
marked `guest` below accept it; everything personal answers `401`. An unknown code answers `404`.
The app opens straight into the shop this way and asks for an account only at checkout.

### Endpoints

| Method | Route | Auth | Notes |
|---|---|---|---|
| POST | `/api/auth/register` | anon | self-registration by phone and/or email; creates a `Customer`-type user |
| POST | `/api/auth/login` | anon | rate limited; `userNameOrEmail` takes a user name, email or phone |
| POST | `/api/auth/google` | anon | Google ID token; finds or creates the customer by email |
| POST | `/api/auth/send-code` | user | a fresh email confirmation code |
| POST | `/api/auth/verify-code` | user | `{ code }`; marks the email confirmed |
| PUT | `/api/auth/phone` | user | `{ phone }`; sets the account's mobile number (unique per shop). Checkout answers `400 phone` until an account has one |
| POST | `/api/auth/refresh` | anon | rotates the refresh token; detects replay |
| POST | `/api/auth/logout` | user | revokes the refresh token |
| GET | `/api/auth/me` | user | current user, roles, permissions, branches |
| POST | `/api/auth/switch-branch` | user | validates access, returns a token bound to the new branch |
| POST | `/api/auth/change-password` | user | revokes all refresh tokens on success |

**`POST /api/auth/login`**

```json
{ "accountCode": "NGS", "userNameOrEmail": "owner@noakhalistore.com", "password": "…" }
```

```json
{
  "success": true,
  "message": "Login successful",
  "data": {
    "accessToken": "eyJ…",
    "refreshToken": "…",
    "expiresAt": "2026-09-10T18:15:00Z",
    "user": { "userId": 1, "fullName": "Owner", "email": "owner@noakhalistore.com", "userType": "Staff" },
    "account": { "accountId": 1001, "name": "Noakhali General Store", "currencyCode": "BDT" },
    "roles": ["AccountOwner"],
    "permissions": ["item.create", "item.update", "…"],
    "branches": [
      { "branchId": 10, "name": "Joar Shahara", "isDefault": true },
      { "branchId": 11, "name": "Bashundhara",  "isDefault": false }
    ],
    "hasAllBranches": true,
    "activeBranchId": 10
  },
  "errors": null
}
```

A failed login returns `401` with `Invalid credentials` — the same message whether the account
code, the username or the password was wrong, so the response cannot be used to enumerate users.
Five consecutive failures lock the account for 15 minutes, and the lockout answers with the same
message again. Login, register and refresh are limited to 10 requests per minute per IP; over that
they answer `429` in the standard envelope.

**`POST /api/auth/register`** takes `{ accountCode, fullName, email?, phone?, password }` — at least
one of email and phone, each unused in that shop (`409` otherwise; a phone is compared by its digits,
so `017-11` and `01711` are one number). The user it creates is always a `Customer`, is granted the
account's default branch, and is signed in immediately; the response is the same session payload as
login. Passwords are hashed (PBKDF2) and never stored or returned.

When an email is given a six-digit code is stored (ten minutes, five attempts) and sent through
`IVerificationSender`. Until a mail/SMS provider is configured the sender only logs the code, and
with `Auth:RevealVerificationCodes = true` (Development) the response carries it back:

```json
"verification": { "channel": "email", "target": "rina@example.com", "expiresAt": "…", "devCode": "784977" }
```

The account works whether or not the code is ever entered; confirming is `POST /api/auth/verify-code`.

**`POST /api/auth/google`** takes `{ accountCode, idToken }`. The token is verified with Google and
its audience checked against `Auth:GoogleClientId`; with no client id configured the endpoint answers
`409`. A verified email finds the customer, or creates one (email confirmed, a random password they
can replace later). The app shows the Google button only when built with `GOOGLE_CLIENT_ID`.

**`POST /api/auth/change-password`** rotates the user's `SecurityStamp`, which invalidates every
access token already issued to them, and revokes every refresh token. The caller is signed out too —
that is the point, not a side effect.

The access token carries the caller's account, active branch, branch grants and permission codes, so
authorization needs no query. What it cannot carry is revocation, which is why every authenticated
request re-reads the user's `SecurityStamp` and refuses a token minted against an older one.

---

## 4. Pagination, filtering, sorting

Standard query parameters on every list endpoint:

```
?pageNumber=1&pageSize=20&search=shirt&sortBy=name&sortDirection=asc
```

`pageSize` defaults to 20 and is **capped at 100** server-side. `sortBy` is matched against an
allow-list per endpoint; an unknown value falls back to the default sort rather than erroring, and
is never interpolated into SQL.

---

## 5. Endpoints by module

Phase 1 is specified in detail above and below. Later modules are listed as the planned surface and
are documented fully as each is built.

### Accounts, branches, warehouses `[Phase 1]`

| Method | Route | Permission |
|---|---|---|
| GET | `/api/accounts/current` | authenticated |
| PUT | `/api/accounts/current` | `account.update` |
| GET | `/api/branches` | `branch.read` |
| GET | `/api/branches/{branchId}` | `branch.read` |
| POST | `/api/branches` | `branch.create` |
| PUT | `/api/branches/{branchId}` | `branch.update` |
| DELETE | `/api/branches/{branchId}` | `branch.delete` (soft) |
| GET | `/api/warehouses?branchId=` | `warehouse.read` |
| POST | `/api/warehouses` | `warehouse.create` |
| PUT | `/api/warehouses/{warehouseId}` | `warehouse.update` |
| DELETE | `/api/warehouses/{warehouseId}` | `warehouse.delete` (soft) |

`POST /api/warehouses` takes `branchId` in the body and validates it against the user's access —
a warehouse can only be created in a branch the caller may act in.

### Users, roles, permissions `[Phase 1]`

| Method | Route | Permission |
|---|---|---|
| GET/POST | `/api/users`, `/api/users/{userId}` | `user.read` / `user.create` |
| PUT | `/api/users/{userId}` | `user.update` |
| DELETE | `/api/users/{userId}` | `user.delete` (soft) |
| PUT | `/api/users/{userId}/branches` | `user.assign-branch` |
| PUT | `/api/users/{userId}/roles` | `user.assign-role` |
| GET/POST/PUT/DELETE | `/api/roles` | `role.*` |
| GET | `/api/permissions` | `role.read` |

Both assignment endpoints **replace** the whole list rather than adding to it, so what is sent is
exactly what the user ends up holding. Two limits apply to them, and to role creation:

- you cannot grant a branch you do not hold yourself, and only an all-branch caller can grant
  `allBranches`;
- you cannot put a permission into a role that you do not hold yourself.

Neither is spelled out in [BUSINESS_RULES.md](BUSINESS_RULES.md), but both follow from R13.3: a
permission check you can escalate around is not a check. A user also cannot delete or deactivate
their own account, which is what stops an account locking out its last administrator.

### Catalog `[Phase 2]`

| Method | Route | Permission |
|---|---|---|
| GET | `/api/categories?activeOnly=` | `category.read` |
| GET | `/api/categories/tree` | `category.read` |
| GET/POST | `/api/categories`, `/api/categories/{categoryId}` | `category.read` / `category.create` |
| PUT/DELETE | `/api/categories/{categoryId}` | `category.update` / `category.delete` (soft) |
| GET/POST/PUT/DELETE | `/api/brands` | `brand.*` |
| GET/POST/PUT/DELETE | `/api/units` | `unit.*` |
| GET | `/api/items?categoryId=&brandId=&sellableOnlineOnly=&search=&sortBy=` | `item.read` |
| GET | `/api/items/{itemId}` | `item.read` |
| GET | `/api/items/barcode/{barcode}` | `item.read` |
| GET | `/api/items/scan/{code}` - ours / like ours / known elsewhere / new, with a draft and the `check` below | `item.create` |
| POST | `/api/items/check` `{ itemId?, barcode, name?, brandId?, imageUrl? }` - the item against every source (below) | `item.update` |
| POST | `/api/items/check/picture` `{ url, name? }` - copy a source's picture of the pack into the shop's picture store | `item.update` |
| POST/PUT/DELETE | `/api/items`, `/api/items/{itemId}` | `item.create` / `item.update` / `item.delete` |
| POST/DELETE | `/api/items/{itemId}/variants[/{variantId}]` | `item.update` |
| POST/DELETE | `/api/items/{itemId}/images[/{itemImageId}]` | `item.update` |
| GET | `/api/items/{itemId}/branch-prices` | `item.read` |
| PUT/DELETE | `/api/items/{itemId}/branch-prices[/{id}]` | `item.price` |

**The product check** puts every source's claim about a barcode side by side - the reference list
(`ItemReference`, which has mistakes now and then), items other Dokan shops saved with it (names only - one
shop weighs as much as the list, more shops more), and the free, keyless product databases (Open Food Facts /
Beauty / Products, the UPCitemdb trial). No source is trusted alone: a claim wins by agreeing with others; on
an even split the reference list's word stands and the answer says the sources disagree. The answer has `confidence`
(high = two independent sources agree, medium = one, low = they disagree, none = nobody knows it), a `suggested`
name / size / brand / picture, each source with `agrees`, and `findings` - `barcode-invalid`, `barcode-duplicate`,
`reference-doubtful`, `name-mismatch`, `size-mismatch`, `size-missing`, `brand-missing`, `brand-mismatch`,
`picture-missing`, `verified`, ... - each with the value now and the suggestion. Outside answers (found or not)
are cached in `ProductSourceCache` (90 / 14 days); a scan with a reference row uses the cache only, so it
stays instant, and a lookup never waits more than 4 seconds. `ProductSources:Enabled=false` switches the
outside databases off.

**Every price in every catalog response is already resolved for the caller's active branch**
(R4.2). The same `GET /api/items` returns 415 for a Joar Shahara token and 430 for a Bashundhara one; the
client is never handed the pieces and asked to work it out. `sortBy` accepts `name`, `code`, `price`
and `createdAt` — price ordering uses the catalog price, since ordering happens in the database and
the branch override is applied to the page afterwards.

`GET /api/items/{itemId}` also returns `priceSource` — `BranchPrice`, `Variant` or `Item` — so an
administrator can see *why* a price is what it is without opening a database session.

**Two languages.** Every name comes back in both: `name` and `nameBn`, `categoryName` and
`categoryNameBn`, `brandName` and `brandNameBn`, `unitShortName` and `unitShortNameBn`,
`variantName` and `variantNameBn`, `description` and `descriptionBn`. The same applies to branches,
warehouses, roles, permissions and the account in `/api/auth/me`. The client shows whichever its
language is and falls back to English when the Bengali is null. Write DTOs accept the `…Bn` fields;
none is required.

`search=` matches **either script**: `search=Miniket` and `search=মিনিকেট` return the same item, and
`search=চাল` returns every item whose Bengali name contains it. The server never assumes which
script was typed.

Branch price endpoints take no `branchId`: the override applies to the caller's active branch, which
the token carries and the middleware has already checked. Setting the same open-ended price twice
updates the existing row rather than stacking a second one.

Category, brand and unit deletes are refused with `409` while anything still points at them, since
there are no foreign keys to refuse it for us.

### Spreadsheets and price history `[BUILT]`

| Method | Route | Permission | Notes |
|---|---|---|---|
| GET | `/api/imports/items/template` | item.create | .xlsx: columns, two example rows, a Help tab with the shop's categories/brands/units |
| POST | `/api/imports/items` | item.create | multipart `file` (.xlsx, 10 MB): creates or updates by Code; names of Category/Brand/Unit are created when unknown; `OpeningQty` posts opening stock. Answers `{ created, updated, unchanged, failed, stockLines, errors: [{ row, message }] }` - good rows are kept |
| GET | `/api/imports/prices/template` | item.price | pre-filled with every active item and today's prices |
| POST | `/api/imports/prices` | item.price | by Code or Barcode; `SellingPrice` required, `Mrp`/`PurchasePrice` optional, `Branch` (code or name) for a branch price; unchanged rows skipped |
| GET | `/api/items/{id}/price-history` | item.read | newest first: branchId (0 = catalog), old/new selling price and MRP, source (manual/import), changedAt |

| GET | `/api/translate?text=&to=en|bn` | any user | a name in the other language, suggested: a grocery dictionary first, then MyMemory's free service; `suggestion` null when nothing sensible |

See docs/SHOP_SETUP.md for the flow around these.

### Inventory and stock `[Phase 3]` `[BUILT]`

| Method | Route | Permission | Notes |
|---|---|---|---|
| POST | `/api/inventory/opening-stock` | `inventory.post` | once per item and warehouse; `rate` required |
| POST | `/api/inventory/adjustment` | `inventory.adjust` | `isIncrease`, `reason` required |
| POST | `/api/inventory/damage` | `inventory.post` | `reason` required |
| POST | `/api/inventory/transfer` | `inventory.post` | writes TransferOut and TransferIn in one transaction; returns the outward side |
| GET | `/api/inventory`, `/api/inventory/{headerId}` | `inventory.read` | filter `transactionType`, `warehouseId`, `from`, `to` |
| GET | `/api/stock` | `stock.read` | filter `warehouseId`, `itemId`, `search` (either script) |
| GET | `/api/stock/item/{itemId}` | `stock.read` | across every warehouse in scope |
| GET | `/api/stock/low` | `stock.read` | available at or below `ReorderLevel` |
| GET | `/api/stock/history/{itemId}` | `inventory.read` | posted rows, newest first, with `balanceAfter` |
| GET/POST/PUT | `/api/suppliers` | `supplier.read` / `supplier.manage` | |
| GET/POST | `/api/purchases`, `POST /{headerId}/post` | `purchase.*` | `post: true` on create posts to stock at once |

### Customer-facing `[Phases 4–6]` `[BUILT]`

No permission code on any of these: a signed-in user reaches their own record by ownership.
Rows marked *guest* also accept `X-Shop-Code` with no token.

| Method | Route | Notes |
|---|---|---|
| GET | `/api/shop` | *guest* - name, branches, delivery terms of the shop named by the code |
| GET | `/api/items`, `/api/items/{id}`, `/api/categories[/tree]`, `/api/brands`, `/api/units`, `/api/offers` | *guest* - the public shelf |
| POST | `/api/cart/quote` | *guest* - `{ lines: [{ itemId, variantId, quantity }], couponCode }`; prices a basket held by the app, stores nothing; `canCheckout` is false for a visitor |
| GET | `/api/reports/order-summary` | staff - counts by status, today, `awaitingConfirmation`, `outForDelivery`, `dueCount`, `dueAmount` |
| POST | `/api/cart/merge` | `{ lines }`; adds a basket built while signed out to the real cart, summing existing lines |
| GET/PUT | `/api/customers/me` | created on first use from the user's own name |
| GET/POST/PUT/DELETE | `/api/customers/me/addresses[/{addressId}]` | the first address becomes the default |
| GET | `/api/cart` | the basket, priced now: lines, `issues`, `summary`, `canCheckout` |
| POST | `/api/cart/items` | `{ itemId, variantId, quantity }` - adds to an existing line |
| PUT | `/api/cart/items/{cartItemId}` | `{ quantity }`; zero removes |
| DELETE | `/api/cart/items/{cartItemId}`, `/api/cart` | |
| POST | `/api/cart/coupon` | `{ code }`; empty removes. A refused code comes back in `summary.couponMessage` |
| POST | `/api/cart/validate` | the same full re-validation checkout performs |
| POST | `/api/orders/checkout` | `{ addressId | address, paymentMethod: "CashOnDelivery" \| "Online", notes, acknowledgePriceChanges }`. 409 with the first blocking issue; 409 on unacknowledged price changes |
| GET | `/api/orders/mine`, `/api/orders/{headerId}`, `/api/orders/{headerId}/tracking` | |
| POST | `/api/orders/{headerId}/cancel-mine` | while Pending or Confirmed |
| POST | `/api/orders/{headerId}/returns` | staff (`order.update`) - `{ lines: [{ rowId, quantity }], reason }`: what came back at the door (R9.9) |
| POST | `/api/payments/order/{headerId}/confirm-cash` | staff (`payment.confirm`) - `{ amount? }`: cash received, part or all of what is owed (R9.8) |
| POST | `/api/coupons/validate?code=&orderAmount=` | check before committing |
| GET | `/api/payments/order/{headerId}` | |
| POST | `/api/payments/order/{headerId}/initiate` | online orders: returns `providerReference` and `redirectUrl` |

Staff routes on the same resources: `GET /api/orders` (`order.read`, filter `status`, `due=true` for
delivered-but-unpaid, `customerId`, `from`, `to`, `search`), `PUT /api/orders/{id}/status` (`order.update`,
`{ status, remarks, cashCollected, amountPaid }` - forward hops only, each recorded; on a cash order's
delivery `amountPaid` (0, part, or all; wins over `cashCollected`) says what was taken at the door, the rest
is *due* until `confirm-cash`), `POST /api/orders/{id}/cancel` (`order.cancel`),
`/api/customers` CRUD (`customer.*`), `POST /api/payments/order/{id}/confirm-cash` (`payment.confirm`).

### Payment, delivery, promotions, reports `[Phases 7–10]` `[BUILT]`

| Method | Route | Permission | Notes |
|---|---|---|---|
| POST | `/api/payments/callback/{provider}` | anonymous | signature-verified, idempotent by `transactionId`; answers `applied` or `duplicate` |
| GET | `/api/deliveries`, `/{deliveryId}`, `/order/{headerId}` | `delivery.read` (own order for a customer) | |
| PUT | `/api/deliveries/{id}/assign`, `/{id}/status` | `delivery.update` | PickedUp / OutForDelivery / Delivered move the order too |
| GET/POST/PUT/DELETE | `/api/coupons[/{id}]`, `/api/promotions[/{id}]` | `coupon.read` / `coupon.manage` | |
| GET | `/api/reports/{sales-summary\|sales-by-branch\|top-items\|current-stock\|low-stock\|purchase-summary\|order-summary\|customer-summary}` | `report.read` | `from`, `to` (last 30 days by default), `branchId`, `take` |

Every report endpoint is scoped by `AccountId`, the caller's branches, and the caller's permissions —
a report is a read path like any other and gets no exemption from §1 of
[BUSINESS_RULES.md](BUSINESS_RULES.md).

---

## 6. Conventions

- Plural, lower-case, hyphenated resource names: `/api/warehouses`, `/api/auth/switch-branch`.
- Route ids use the domain name: `/api/items/{itemId}`, not `/api/items/{id}`.
- `POST` creates, `PUT` replaces, `PATCH` partially updates, `DELETE` soft-deletes.
- Request DTOs are named `CreateXxxRequest` / `UpdateXxxRequest`; responses `XxxResponse`.
- No endpoint accepts `accountId`. It is always taken from the token.
