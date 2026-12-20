# DATABASE

**SQL Server is the source of truth.** Schema is authored as SQL scripts, applied to the database,
and *then* scaffolded into EF Core. C# entity classes are a generated artifact — they never define
the schema.

```
Design SQL -> Create tables -> Create indexes -> Seed -> Verify -> Scaffold EF Core -> Repository -> Service -> Controller -> Test
```

---

## 1. Conventions

These are project law. Deviating from them requires an explicit decision recorded in
[ARCHITECTURE.md](ARCHITECTURE.md) §12.

### 1.1 No generic `Id`

Every table's identity column is named for its domain concept:

```
AccountId  BranchId  WarehouseId  UserId  ItemId  CategoryId
BrandId    UnitId    CustomerId   SupplierId  CouponId
```

Transaction tables use the header/row convention:

```
HeaderId   on the header table
RowId + HeaderId   on the row table
```

There is no column named `Id` anywhere in this database.

### 1.2 No foreign keys

There are **zero** `FOREIGN KEY` constraints. Relationships are expressed as plain integer columns
and resolved by explicit `JOIN`s in repositories.

Consequence: referential integrity is the service layer's responsibility, and **indexing carries
the weight that FK-generated indexes would normally carry**. See §8.

### 1.3 No EF navigation properties

Scaffolding runs with `--no-onconfiguring`; because the database has no FKs, EF generates no
navigation properties and no `Include()` is possible. Every join is written by hand in a
repository. This is intentional.

### 1.4 Tenant columns on every business table

Every business table carries:

```
AccountId INT NOT NULL
BranchId  INT NOT NULL
```

`BranchId = 0` is a **sentinel meaning "all branches of this account"**. It is reserved:
`Branch.BranchId` is `IDENTITY(1,1)`, so no real branch is ever `0`.

| Data | BranchId |
|---|---|
| Category, Brand, Unit, Item (shared catalog) | `0` |
| Branch-specific price override, warehouse, stock | real branch id |
| Inventory / purchase / sales / order transactions | real branch id |
| Account-wide role or user with all-branch access | `0` |

**`BranchId = 0` is never valid for physical stock.** Stock always names the real branch that owns
the warehouse.

### 1.5 Audit columns

Applied to all business tables:

```sql
IsActive  BIT           NOT NULL CONSTRAINT DF_<Table>_IsActive  DEFAULT (1),
IsDeleted BIT           NOT NULL CONSTRAINT DF_<Table>_IsDeleted DEFAULT (0),
CreatedAt DATETIME2(3)  NOT NULL CONSTRAINT DF_<Table>_CreatedAt DEFAULT (SYSUTCDATETIME()),
CreatedBy INT           NOT NULL,
UpdatedAt DATETIME2(3)  NULL,
UpdatedBy INT           NULL
```

`IsDeleted = 1` is a soft delete; every read filters `IsDeleted = 0`.
`IsActive = 0` means "exists but not usable" (e.g. a product withdrawn from sale but still
referenced by historical orders). Timestamps are **UTC** (`SYSUTCDATETIME()`); the client renders
in the account's timezone.

Transaction *row* tables omit `IsActive`/`IsDeleted` — a posted row is immutable and is reversed by
a counter-transaction, not edited or soft-deleted.

### 1.6 Data types

| Purpose | Type | Note |
|---|---|---|
| Timestamps | `DATETIME2(3)` | never legacy `DATETIME` |
| Booleans | `BIT` | |
| Quantity | `DECIMAL(18,4)` | fractional units (kg, m) supported |
| Unit rate / price | `DECIMAL(18,4)` | 4 dp so per-unit rounding does not accumulate |
| Line amount, totals | `DECIMAL(18,2)` | the money the customer actually sees |
| Discount percentage | `DECIMAL(9,4)` | |
| Text | `NVARCHAR` | never `VARCHAR` — multilingual catalogs |
| Concurrency token | `ROWVERSION` | stock table only |

Never `FLOAT` or `REAL` for money or quantity.

### 1.7 Two languages: `Name` and `NameBn`

Everything a user reads exists in English and Bengali. Exactly two languages, so bilingual data
is **columns, not a translation table**: `Name` is the English form and required; `NameBn` is the
Bengali form and nullable, and every reader falls back to `Name` when it is missing — a shop that
has translated half its catalog is not broken, it is half translated.

| Table | Bengali columns |
|---|---|
| `Account`, `Branch`, `Warehouse`, `Role`, `Permission`, `Brand` | `NameBn` |
| `Category` | `NameBn`, `DescriptionBn` |
| `Unit` | `NameBn`, `ShortNameBn` |
| `Item` | `NameBn`, `ShortDescriptionBn`, `DescriptionBn` |
| `ItemVariant` | `VariantNameBn` |

Search matches both: `WHERE Name LIKE @term OR NameBn LIKE @term`. Person names (`[User].FullName`)
are not paired — a person types their own name once, in whichever script is theirs.

Any new table that carries a user-visible name gets its `NameBn` from the start.

---

## 2. Header / Row pattern

```
InventoryHeader                  InventoryRow
  HeaderId       (PK)      <-- .. HeaderId
  AccountId                       RowId (PK)
  BranchId                        AccountId
  WarehouseId                     BranchId
  TransactionType                 WarehouseId
  ...                             ItemId
                                  Quantity ...
```

The row is bound to its header by `HeaderId` alone — no constraint enforces it. Rows repeat
`AccountId` / `BranchId` / `WarehouseId` deliberately: it lets reporting queries filter and
aggregate rows without joining the header, and it means a leaked row query still cannot cross
a tenant boundary.

Repositories join explicitly and **always carry the tenant predicate on both sides**:

```sql
SELECT r.*
FROM   InventoryRow r
JOIN   InventoryHeader h
       ON  h.HeaderId  = r.HeaderId
       AND h.AccountId = r.AccountId
WHERE  h.AccountId = @AccountId
  AND  h.BranchId  = @BranchId
  AND  h.HeaderId  = @HeaderId;
```

---

## 3. Primary keys — decision needed

The brief says not to add a PK "just because EF expects one". Two facts constrain the choice:

1. EF Core maps a table with no key as **keyless** — read-only. `Add`, `Update` and `Remove`
   do not work. Every write would have to be raw SQL.
2. Without a PK the table is a heap with no clustered index, so every lookup is a scan.

**Proposed resolution:** each table gets a `PRIMARY KEY` on **its own domain ID column** —
`Account.AccountId`, `Item.ItemId`, `InventoryHeader.HeaderId`, `InventoryRow.RowId`. Those are
meaningful domain IDs, not generic `Id` columns, so §1.1 is respected. Still **zero foreign keys**
and **zero navigation properties**, so §1.2 and §1.3 are respected in full.

Domain IDs are `IDENTITY` and globally unique across tenants. Tenant separation comes from the
mandatory `AccountId` predicate, not from per-account numbering. Human-facing per-account numbers
(`InvoiceNo`, `OrderNo`, item `Code`) are separate columns issued by `NumberSeries` (§7).

> **This needs your sign-off before the scripts are applied.** The alternative — no PKs at all —
> is workable but forces every insert and update in the system through hand-written SQL.

---

## 4. Phase 1 — Foundation `[BUILT]`

### Account

The tenant. It has no `AccountId`/`BranchId` filter columns because it *is* the account.

| Column | Type | Notes |
|---|---|---|
| AccountId | INT IDENTITY(1001,1) PK | starts at 1001 |
| AccountCode | NVARCHAR(50) NOT NULL | unique, used in URLs / login scope |
| Name | NVARCHAR(200) NOT NULL | |
| LegalName | NVARCHAR(200) NULL | |
| Email / Phone | NVARCHAR(150) / NVARCHAR(30) | |
| AddressLine1/2, City, State, PostalCode, CountryCode | NVARCHAR | `CountryCode` CHAR(2) |
| CurrencyCode | CHAR(3) NOT NULL DEFAULT 'BDT' | |
| TimeZoneId | NVARCHAR(100) NOT NULL DEFAULT 'Asia/Dhaka' | |
| LogoUrl | NVARCHAR(500) NULL | |
| *audit* | | `CreatedBy` = 0 for the seed/system row |

### Branch

| Column | Type | Notes |
|---|---|---|
| BranchId | INT IDENTITY(1,1) PK | `0` reserved as the "all branches" sentinel |
| AccountId | INT NOT NULL | |
| BranchCode | NVARCHAR(50) NOT NULL | unique per account |
| Name | NVARCHAR(200) NOT NULL | |
| Phone, Email, AddressLine1/2, City, State, PostalCode, CountryCode | | |
| IsDefault | BIT NOT NULL DEFAULT 0 | at most one per account (enforced in service) |
| *audit* | | |

### Warehouse

| Column | Type | Notes |
|---|---|---|
| WarehouseId | INT IDENTITY(1,1) PK | |
| AccountId | INT NOT NULL | |
| BranchId | INT NOT NULL | **must be a real branch — never 0** |
| WarehouseCode | NVARCHAR(50) NOT NULL | unique per account |
| Name | NVARCHAR(200) NOT NULL | |
| AddressLine1/2, City, State, PostalCode, CountryCode | | |
| IsDefault | BIT NOT NULL DEFAULT 0 | at most one per branch |
| *audit* | | |

The `(AccountId, BranchId)` pair on this row is the authority for the hierarchy check in
[BUSINESS_RULES.md](BUSINESS_RULES.md) §3.

### User

Table name is `[User]` — `USER` is a T-SQL keyword, so it is always bracketed in raw SQL.
Holds credentials for **everyone**: staff and self-registered customers alike.

| Column | Type | Notes |
|---|---|---|
| UserId | INT IDENTITY(1,1) PK | |
| AccountId | INT NOT NULL | |
| BranchId | INT NOT NULL DEFAULT 0 | the user's *home* branch; `0` = all-branch user |
| UserName | NVARCHAR(100) NOT NULL | unique per account |
| Email | NVARCHAR(256) NOT NULL | unique per account |
| Phone | NVARCHAR(30) NULL | |
| FullName | NVARCHAR(200) NOT NULL | |
| PasswordHash | NVARCHAR(500) NOT NULL | PBKDF2 via `PasswordHasher<T>`; salt is embedded |
| SecurityStamp | UNIQUEIDENTIFIER NOT NULL | rotate to invalidate all issued tokens |
| UserType | TINYINT NOT NULL | 1 = Staff, 2 = Customer |
| IsEmailConfirmed / IsPhoneConfirmed | BIT NOT NULL DEFAULT 0 | |
| LastLoginAt | DATETIME2(3) NULL | |
| AccessFailedCount | INT NOT NULL DEFAULT 0 | |
| LockoutEndAt | DATETIME2(3) NULL | set after N failures |
| *audit* | | |

`PasswordHash` and `SecurityStamp` are never projected into a DTO.

### UserBranch

Which branches a user may act in. A row with `BranchId = 0` grants **all branches** of the account.

| Column | Type |
|---|---|
| UserBranchId | INT IDENTITY(1,1) PK |
| UserId, AccountId, BranchId | INT NOT NULL |
| IsDefault | BIT NOT NULL DEFAULT 0 |
| *audit* | |

### Role

| Column | Type | Notes |
|---|---|---|
| RoleId | INT IDENTITY(1,1) PK | |
| AccountId | INT NOT NULL | `0` = platform-supplied template role |
| BranchId | INT NOT NULL DEFAULT 0 | roles are normally account-wide |
| RoleCode | NVARCHAR(50) NOT NULL | `AccountOwner`, `Admin`, `BranchManager`, `Staff`, `Customer` |
| Name, Description | NVARCHAR | |
| IsSystemRole | BIT NOT NULL DEFAULT 0 | system roles cannot be deleted or renamed |
| *audit* | | |

Roles are extensible — an account can define its own. The five seeded codes are a starting set,
not a closed enum.

### Permission

Platform-global catalog, seeded, not tenant-authored. Carries `AccountId = 0, BranchId = 0` so the
"every table has both columns" rule holds uniformly.

| Column | Type | Notes |
|---|---|---|
| PermissionId | INT IDENTITY(1,1) PK | |
| AccountId, BranchId | INT NOT NULL DEFAULT 0 | always `0` |
| PermissionCode | NVARCHAR(100) NOT NULL | unique, e.g. `item.create`, `order.approve` |
| Module | NVARCHAR(50) NOT NULL | `Item`, `Inventory`, `Order`, … |
| Name, Description | NVARCHAR | |
| *audit* | | |

### RolePermission / UserRole

`UserRole` is not named in the brief but is required to connect a user to a role.

| RolePermission | | | UserRole | |
|---|---|---|---|---|
| RolePermissionId | INT IDENTITY PK | | UserRoleId | INT IDENTITY PK |
| AccountId, BranchId | INT NOT NULL | | AccountId, BranchId | INT NOT NULL |
| RoleId, PermissionId | INT NOT NULL | | UserId, RoleId | INT NOT NULL |
| *audit* | | | *audit* | |

### RefreshToken

| Column | Type | Notes |
|---|---|---|
| RefreshTokenId | BIGINT IDENTITY(1,1) PK | |
| AccountId, BranchId, UserId | INT NOT NULL | |
| TokenHash | NVARCHAR(200) NOT NULL | SHA-256 of the token; the raw token is never stored |
| ExpiresAt | DATETIME2(3) NOT NULL | |
| RevokedAt | DATETIME2(3) NULL | |
| ReplacedByTokenHash | NVARCHAR(200) NULL | rotation chain, detects replay |
| CreatedByIp / RevokedByIp | NVARCHAR(64) NULL | |
| CreatedAt | DATETIME2(3) NOT NULL | |

### NumberSeries

Server-issued document numbers. The client never supplies an `OrderNo` or `InvoiceNo`.

| Column | Type | Notes |
|---|---|---|
| NumberSeriesId | INT IDENTITY(1,1) PK | |
| AccountId, BranchId | INT NOT NULL | per-branch numbering |
| SeriesCode | NVARCHAR(30) NOT NULL | `ORDER`, `INVOICE`, `PURCHASE`, `INVENTORY`, `CUSTOMER`, `ITEM` (branch 0: `ITM-000001`) |
| Prefix / Suffix | NVARCHAR(20) NULL | |
| NextNumber | BIGINT NOT NULL DEFAULT 1 | |
| PaddingLength | TINYINT NOT NULL DEFAULT 6 | |
| ResetPeriod | TINYINT NOT NULL DEFAULT 0 | 0 never, 1 yearly, 2 monthly |
| LastResetAt | DATETIME2(3) NULL | |
| *audit* | | |

Allocated atomically — no read-then-write:

```sql
UPDATE NumberSeries WITH (UPDLOCK, ROWLOCK)
SET    NextNumber = NextNumber + 1
OUTPUT deleted.NextNumber, deleted.Prefix, deleted.PaddingLength, deleted.Suffix
WHERE  AccountId = @AccountId AND BranchId = @BranchId AND SeriesCode = @SeriesCode;
```

---

## 5. Phase 2 — Catalog `[BUILT]`

`Category`, `Brand`, `Unit` — account-level master data, `BranchId = 0`.
Category is self-referencing via `ParentCategoryId` (`0` = root); depth is capped in the service.

Rows at `AccountId = 0` are the common set every shop reads alongside its own (R4.4) - the
same convention as template roles and permissions. `Seed/05_GroceryShopTemplates.sql` is the
grocery set; further shop types get their own file. An item's `CategoryId`, `BrandId` and
`UnitId` may therefore point at a row of its own account or at a common one, and every join
to these tables takes `AccountId IN (item's, 0)`. Writes never touch `AccountId = 0`.

**AccountCategory** `(AccountId, CategoryId) PK, IsActive, UpdatedAt, UpdatedBy` — a shop's on/off
switch on a category it does not own (Tables/42, migration 010). A category is active *in a shop* when
`Category.IsActive = 1` and no `AccountCategory` row of that shop says otherwise; every category read
computes that. Rows exist only where a shop has flipped the switch; a shop's own category is switched
through `Category.IsActive` directly. (R4.5)

**Item** — one catalog per account, **not duplicated per branch**:

```
ItemId (PK), AccountId, BranchId = 0,
CategoryId, BrandId, UnitId,
Name, Code (issued by NumberSeries `ITEM`, read-only), Sku, Barcode (the pack's), Description, ShortDescription,
PurchasePrice DECIMAL(18,4), SellingPrice DECIMAL(18,4), Mrp DECIMAL(18,4),
TaxPercentage DECIMAL(9,4), HasVariant BIT, IsSellableOnline BIT,
ReorderLevel DECIMAL(18,4), PrimaryImageUrl, audit
```

`ItemBranchPrice` carries branch-specific overrides so a branch can differ on price without
cloning the item:

```
ItemBranchPriceId (PK), AccountId, BranchId (real), ItemId, VariantId,
SellingPrice, PurchasePrice, EffectiveFrom, EffectiveTo, audit
```

Price resolution: `ItemBranchPrice` for the active branch and current date → else `Item.SellingPrice`.
Resolved **on the backend only**.

`ItemImage` (ItemImageId, AccountId, BranchId=0, ItemId, VariantId, ImageUrl, SortOrder, IsPrimary).
`ItemVariant` (VariantId, AccountId, BranchId=0, ItemId, VariantName, Sku, Barcode, Attribute1..3
Name/Value, SellingPrice, PurchasePrice). `VariantId = 0` means "the item itself, no variant" and is
used consistently in stock and transaction rows.

---

## 6. Phase 3 — Inventory and stock `[BUILT]`

Scripts `Tables/19` – `24`, `Indexes/19`, `20`, `22`, `23`. Built as designed, with these details
settled while building:

- `AvailableQuantity` is `PERSISTED`, so the hottest predicate in the system is a column compare.
  The script sets `QUOTED_IDENTIFIER ON` (and `RunAll.ps1` passes `-I`) because a persisted
  computed column, like a filtered index, refuses to be created without it.
- The unique index `UQ_ItemBranchWarehouseStock_Business` is created (§3, decision 2). The posting
  engine relies on it: a first inward movement inserts the row, and a concurrent first-timer that
  loses the race falls back to updating the row the winner made.
- `InventoryHeader.Reason` is separate from `Remarks`: adjustments and damage require one (R5 §5).
- `AverageCost` moves only on costed inward movements: `((Quantity × AverageCost) + (Δ × Rate)) /
  (Quantity + Δ)`. A sale or a write-off does not change what the remaining units cost.
- `PurchaseHeader.InventoryHeaderId` names the movement a posted purchase produced; the reverse
  link is `InventoryHeader.SourceDocumentType = 'Purchase'`, `SourceHeaderId`.

### ItemBranchWarehouseStock — the current-stock table

```
ItemBranchWarehouseStockId BIGINT IDENTITY PK
AccountId, BranchId, WarehouseId, ItemId, VariantId   INT NOT NULL
Quantity          DECIMAL(18,4) NOT NULL DEFAULT 0
ReservedQuantity  DECIMAL(18,4) NOT NULL DEFAULT 0
AvailableQuantity AS (Quantity - ReservedQuantity) PERSISTED
AverageCost       DECIMAL(18,4) NOT NULL DEFAULT 0
LastMovementAt    DATETIME2(3) NULL
RowVersion        ROWVERSION
audit
```

Derived state maintained only by posted transactions. A missing row means zero stock (R6.5).

### InventoryHeader / InventoryRow

```
InventoryHeader: HeaderId (PK), AccountId, BranchId, WarehouseId,
  TransactionType TINYINT (BUSINESS_RULES §5 numbering), TransactionDate, ReferenceNo,
  SourceDocumentType, SourceHeaderId, CounterHeaderId, TotalQuantity, TotalAmount,
  Reason, Remarks, Status TINYINT (1 Draft, 2 Posted, 3 Cancelled), PostedAt, PostedBy, audit

InventoryRow: RowId (PK), HeaderId, AccountId, BranchId, WarehouseId,
  ItemId, VariantId, Quantity (> 0), Rate, Amount, Direction SMALLINT (+1 / -1),
  BalanceAfter, Remarks, CreatedAt, CreatedBy
```

`Direction` is stored so reports never re-derive stock effect from `TransactionType`. A transfer is
two headers linked by `CounterHeaderId` both ways, posted in one transaction (R5.1).

---

## 7. Phases 4–10 `[BUILT]`

Scripts `Tables/25` – `38`, `Indexes/25` – `38`, `Migrations/002_DeliveryCharge.sql`.

| Phase | Tables | Notes |
|---|---|---|
| 4 Customer | `Customer` (CustomerId, AccountId, BranchId, **UserId**, Code, Name, NameBn, Email, Phone, CustomerType, CreditLimit, Balance), `CustomerAddress` (AddressId, CustomerId, Label, RecipientName, Phone, AddressLine1/2, Area, City, PostalCode, CountryCode, Latitude, Longitude, IsDefaultShipping, IsDefaultBilling) | `UserId` links a shopper to the user they sign in with; `0` is a walk-in entered by staff. Created on first cart use. |
| 5 Cart | `Cart` (CartId, AccountId, BranchId, CustomerId, WarehouseId, Status, CouponCode, ExpiresAt), `CartItem` (CartItemId, CartId, ItemId, VariantId, Quantity, AddedRate) | One active cart per customer; it follows the active branch. `AddedRate` is display-only (R8.3). |
| 6 Order | `OrderHeader` (…, OrderNo, Status, SubTotal, DiscountAmount, CouponId, CouponCode, TaxAmount, DeliveryCharge, TotalAmount, PaymentMethod, PaymentStatus, Shipping*, Notes, InventoryHeaderId, ReturnInventoryHeaderId, CancelledAt, CancelReason, DeliveredAt), `OrderRow` (…, ItemName, ItemNameBn, VariantName, VariantNameBn, ImageUrl, Quantity, Rate, Mrp, LineAmount, DiscountAmount, PromotionId, TaxPercentage, TaxAmount, LineTotal), `OrderStatusHistory` | Names and the shipping block are copied in, so history survives edits. `InventoryHeaderId` is the Sales movement, `ReturnInventoryHeaderId` the compensating one on cancel. `SalesHeader`/`SalesRow` were not created: `OrderHeader` is the sales document. |
| 7 Payment | `Payment` (…, OrderHeaderId, CustomerId, Method, Provider, Amount, PaidAmount, RefundedAmount, Status, ProviderReference, PaidAt), `PaymentTransaction` (…, Type, Amount, Status, Provider, ProviderTransactionId, Payload) | `UQ_PaymentTransaction_Provider (Provider, ProviderTransactionId)` is what makes a replayed callback a no-op. |
| 8 Delivery | `Delivery` (…, OrderHeaderId, CustomerId, Status, CourierName, RiderName, RiderPhone, TrackingNo, ExpectedAt, DeliveredAt), `DeliveryStatusHistory` | Opened when the order is confirmed. |
| 9 Promotions | `Coupon` (…, BranchId 0 = all, Code, Name, NameBn, DiscountType, DiscountValue, MaxDiscountAmount, MinOrderAmount, UsageLimit, PerCustomerLimit, UsedCount, StartsAt, EndsAt), `CouponUsage`, `Promotion` (…, DiscountType, DiscountValue, StartsAt, EndsAt), `PromotionItem` | `UsedCount` is incremented by a conditional UPDATE inside the order transaction (R11.3). |
| 10 Reports | none | Grouped reads over the tables above. |

`Branch.DeliveryCharge` and `Branch.FreeDeliveryAbove` (migration 002) decide the delivery line
per branch; the demo shop charges 30 in Joar Shahara, free above 500.

`NumberSeries` rows are created on first use per branch and series (`ORDER`, `PURCHASE`,
`CUSTOMER`); the demo seed pre-creates them with branch prefixes, so numbers read `JSB-ORD-000001`.

---

## 8. Indexing strategy

With no FKs, nothing creates indexes implicitly. Every access path is indexed deliberately, and
only where a real query needs it.

Naming: `IX_<Table>_<Col1>_<Col2>`, `UQ_<Table>_<Purpose>`.

**Universal pattern** — the tenant predicate leads every index, because it leads every query:

```sql
CREATE INDEX IX_Item_Account_Category
  ON Item (AccountId, BranchId, CategoryId)
  INCLUDE (Name, Sku, SellingPrice)
  WHERE IsDeleted = 0;
```

Filtered on `IsDeleted = 0` — every read filters it, so the index stays small.

**Stock lookup** — the hottest path in the system:

```sql
CREATE UNIQUE INDEX UQ_ItemBranchWarehouseStock_Business
  ON ItemBranchWarehouseStock (AccountId, BranchId, WarehouseId, ItemId, VariantId);

CREATE INDEX IX_ItemBranchWarehouseStock_Item
  ON ItemBranchWarehouseStock (AccountId, ItemId)
  INCLUDE (BranchId, WarehouseId, Quantity, ReservedQuantity);
```

**Header/row joins:**

```sql
CREATE INDEX IX_InventoryRow_Header  ON InventoryRow  (AccountId, HeaderId) INCLUDE (ItemId, Quantity, Direction);
CREATE INDEX IX_InventoryRow_Item    ON InventoryRow  (AccountId, BranchId, WarehouseId, ItemId, CreatedAt);
CREATE INDEX IX_InventoryHeader_Date ON InventoryHeader (AccountId, BranchId, TransactionDate) INCLUDE (TransactionType, Status);
```

Uniqueness that matters, as filtered unique indexes rather than constraints:

```sql
CREATE UNIQUE INDEX UQ_User_Account_Email ON [User] (AccountId, Email)          WHERE IsDeleted = 0;
CREATE UNIQUE INDEX UQ_Item_Account_Sku   ON Item   (AccountId, Sku)            WHERE IsDeleted = 0 AND Sku IS NOT NULL;
CREATE UNIQUE INDEX UQ_Branch_Account_Code ON Branch (AccountId, BranchCode)    WHERE IsDeleted = 0;
```

Indexes are **not** created on every column. Each one listed here exists because a specific query
in a repository needs it, and that query is named in the script comment.

---

## 9. Transactions and concurrency

Every multi-table write runs inside one transaction. Order creation:

```
BEGIN TRAN
  allocate OrderNo from NumberSeries    (atomic UPDATE ... OUTPUT)
  insert OrderHeader
  insert OrderRows                      (single batched insert)
  decrement stock                       (conditional UPDATE, see below)
  insert OrderStatusHistory
COMMIT   -- or ROLLBACK, leaving no partial order and no drifted stock
```

**Overselling is prevented by making the check and the write one statement**, rather than
`SELECT` then `UPDATE`:

```sql
UPDATE ItemBranchWarehouseStock
SET    Quantity       = Quantity - @Quantity,
       LastMovementAt = SYSUTCDATETIME(),
       UpdatedAt      = SYSUTCDATETIME(),
       UpdatedBy      = @UserId
WHERE  AccountId   = @AccountId
  AND  BranchId    = @BranchId
  AND  WarehouseId = @WarehouseId
  AND  ItemId      = @ItemId
  AND  VariantId   = @VariantId
  AND  (Quantity - ReservedQuantity) >= @Quantity;
```

`@@ROWCOUNT = 0` means insufficient stock → the service throws `ConflictException` and the
transaction rolls back. Two concurrent checkouts for the last unit: SQL Server serialises the
updates on the row's exclusive lock, the second sees the decremented value, its `WHERE` fails, and
exactly one order succeeds.

Rows are always touched in a deterministic order (sorted by the business key) so that concurrent
multi-line orders cannot deadlock by grabbing the same two rows in opposite orders.

Isolation level is the default `READ COMMITTED`; correctness comes from the conditional update, not
from a higher isolation level. `READ COMMITTED SNAPSHOT` is enabled on the database so that
long-running report reads do not block the checkout path.

---

## 10. Script layout

```
database/
├── Tables/            01_Account.sql, 02_Branch.sql, …  numbered for dependency order
├── Migrations/        001_Bilingual.sql, …  changes to tables that already shipped
├── Indexes/           per-table index scripts
├── Views/
├── StoredProcedures/
├── Functions/
├── Seed/              permissions, system roles, shop-type templates (AccountId 0), demo account
└── Scripts/
    ├── 00_CreateDatabase.sql
    ├── RunAll.ps1     applies everything in order
    └── scaffold.ps1   regenerates EF Core entities
```

Every script is **idempotent** (`IF OBJECT_ID(...) IS NULL`, `IF COL_LENGTH(...) IS NULL`), so
`RunAll.ps1` can be re-run against an existing database without error. The database is fully
reproducible from these scripts — that is the definition of done for the schema.

A table script describes day one; a **migration** describes a change to a table that already
exists somewhere, guarded so it applies once. `RunAll.ps1` runs `Tables/` then `Migrations/`, so a
new database and an existing one end up identical. Seed files carry Bengali text and are UTF-8;
`RunAll.ps1` passes `-f 65001` so `sqlcmd` reads them as such.

Database files are created on `H:\` explicitly, because `C:` is out of space.
