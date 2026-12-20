# BUSINESS RULES

The authoritative statement of what the backend must enforce. Where this document and the code
disagree, one of them is a bug.

Governing principle:

```
Flutter  = untrusted client
Backend  = authority
Database = source of truth
```

---

## 1. Values that are never trusted from the client

The following are **always** derived on the backend and **never** read from a request body,
query string, or client header:

```
AccountId          UserId             Role / Permission
Price / Rate       Discount           Tax
Subtotal / Total   PaymentStatus      OrderStatus
Stock quantity     Order ownership    InvoiceNo / OrderNo
CreatedBy / UpdatedBy / CreatedAt / UpdatedAt
```

`BranchId` is the one exception: the client **may request** a branch, but the backend must
verify access before honouring it (§2).

If a request DTO happens to contain one of these fields, the value is discarded and overwritten
from the authenticated context. DTOs are designed not to contain them in the first place.

**Worked example.** Client sends:

```json
{ "itemId": 5001, "quantity": 5, "price": 100, "accountId": 2002 }
```

Backend behaviour: `accountId` is ignored (the token says `1001`). `price` is ignored; the
selling price is resolved from `ItemBranchPrice` → `Item.SellingPrice` for account `1001`.
Only `itemId` and `quantity` are used, and both are validated — `itemId` must resolve to an
active, non-deleted, online-sellable item **belonging to account 1001**, and `quantity` must be
> 0 and within available stock.

---


## 2. Tenant and branch isolation

**R2.1** Every query that reads or writes tenant data filters on `AccountId`. No exceptions.
Repository methods take `accountId` as an explicit leading parameter so that forgetting it does
not compile.

**R2.2** A user of Account A can never read or modify Account B's data, regardless of what
identifiers they supply. Supplying another account's `ItemId` yields `404 Not Found` — not `403` —
because confirming the id exists is itself a leak.

**R2.3** Branch access is granted by `UserBranch`:

| Grant | Meaning |
|---|---|
| a row with `BranchId = 0` | all branches of the account |
| rows with real branch ids | exactly those branches |
| no rows | no branch access; the user cannot transact |

**R2.4** On every request the middleware resolves the active branch and rejects an unauthorised
one with `403` before the controller runs. Branch switching re-runs the same check —
switching is a request for a new context, never an assertion of one.

**R2.5** `AccountOwner` and `Admin` are granted all-branch access via a `BranchId = 0`
`UserBranch` row, not by a special case in code. There is exactly one branch-access code path.

---

## 3. Account → Branch → Warehouse hierarchy

**R3.1** A warehouse belongs to exactly one branch, which belongs to exactly one account.
A warehouse cannot belong to an account without a branch.

**R3.2** Any operation naming a warehouse must verify the full chain in one query:

```sql
SELECT 1 FROM Warehouse
WHERE  WarehouseId = @WarehouseId
  AND  AccountId   = @AccountId      -- from the token
  AND  BranchId    = @BranchId       -- verified active branch
  AND  IsDeleted   = 0 AND IsActive = 1;
```

No row → `404 Warehouse not found`. This single check makes it impossible to use a warehouse
from another branch or another account, whether by accident or by tampering.

**R3.3** `BranchId = 0` is never valid for a warehouse, nor for any stock or transaction row.
Physical things live at a real branch.

**R3.4** Warehouses are validated at **posting** time, not merely at request-binding time — the
active branch could have been switched between the two.

---

## 4. Master data scope

**R4.1** `Category`, `Brand`, `Unit` and `Item` are account-level: `BranchId = 0`. They are not
duplicated per branch.

**R4.2** A branch may override an item's price via `ItemBranchPrice`. Resolution order:

```
ItemBranchPrice (active branch, variant, EffectiveFrom <= now < EffectiveTo)
  -> ItemVariant.SellingPrice
  -> Item.SellingPrice
```

**R4.3** Price resolution happens in exactly one service method. No other code path prices an
item — not the cart, not checkout, not reporting. (See §10.)

**R4.4** Rows at `AccountId = 0` are common to every shop. A `Category`, `Brand` or `Unit`
seeded there (per shop type - `Seed/05_GroceryShopTemplates.sql` is the grocery set) is listed
in every shop alongside its own, may be used by its items and as a parent for its own
categories, and can be changed or deleted by no shop - the API answers 403. A shop may not
create a row whose slug or short name a common row already carries. Responses mark such rows
`isShared`, and the app shows them without a pencil. This is the rule for every read of these
tables: *the shop's rows, or the common ones* - never the shop's rows alone.

**R4.5** The one thing a shop may decide about a common category is whether it shows in *its*
shop. `PUT /api/categories/{id}/active` switches any category - own or common - on or off for
the shop (own: `Category.IsActive`; common: the shop's `AccountCategory` row). Off hides the
category and everything under it from the storefront. The switch is refused (409) while the
category or any sub-category still holds an item - a hidden category must never hide a product.

**R4.6** A category filter on the item list means the category *and everything under it*:
"Dairy" returns the milk and the yogurt. The shop front shows only root categories; the
sub-categories and brands are a multi-select filter (`categoryIds`, `brandIds`).

---

## 5. Inventory transaction types

`TransactionType` and its effect on stock. This mapping is defined once, in
`Shared/Constants/InventoryTransactionType.cs`, and is the only place stock direction is decided.

| # | Type | Direction | Notes |
|---|---|---|---|
| 1 | OpeningStock | **+1** | permitted once per item/warehouse; a second attempt is an adjustment |
| 2 | Purchase | **+1** | |
| 3 | PurchaseReturn | **−1** | cannot exceed the quantity purchased on the referenced document |
| 4 | Sales | **−1** | |
| 5 | SalesReturn | **+1** | cannot exceed the quantity sold on the referenced document |
| 6 | AdjustmentPositive | **+1** | requires a reason; permission `inventory.adjust` |
| 7 | AdjustmentNegative | **−1** | requires a reason; permission `inventory.adjust` |
| 8 | TransferOut | **−1** | paired with a TransferIn |
| 9 | TransferIn | **+1** | paired with a TransferOut |
| 10 | DamageLoss | **−1** | requires a reason |

**R5.1** A transfer writes **two** headers — `TransferOut` on the source warehouse,
`TransferIn` on the destination — linked by `CounterHeaderId` on both. Both sides post inside
one database transaction: stock never sits in limbo between warehouses.

**R5.2** A transfer's source and destination warehouses must both belong to the account, must be
different, and each must pass R3.2 against **its own** branch. A cross-branch transfer is legal;
a cross-account transfer is not.

**R5.3** Posting is what moves stock. A `Draft` header has no stock effect. A `Posted` header is
immutable — corrections are made by a reversing transaction, never by editing or deleting history.

**R5.4** Quantity must be > 0 on every row. Direction carries the sign; quantities are never
negative.

---

## 6. Stock rules

**R6.1** Current stock lives in `ItemBranchWarehouseStock` and is only ever changed by a posted
transaction. Nothing writes an absolute quantity; every write is a delta.

**R6.2** Current stock is never recomputed by scanning history on a read path. A reconciliation
job may compare the two and report drift, but it is not the read path.

**R6.3** Stock may not go negative. A decrement that would breach zero fails the conditional
`UPDATE`, and the whole transaction rolls back.

**R6.4** `AvailableQuantity = Quantity − ReservedQuantity` is what customers may buy against.
Reservation exists so that stock committed to an unpaid order is not sold twice.

**R6.5** If no stock row exists for a key, available stock is **zero** — not an error, and not a
row created on read. Rows are created by the first inward movement.

---

## 7. Concurrency

**R7.1** Two customers buying the last unit: exactly one succeeds. Guaranteed by the conditional
single-statement `UPDATE` in [DATABASE.md](DATABASE.md) §9 — never by `SELECT`-then-`UPDATE`.

**R7.2** Multi-line orders lock stock rows in a deterministic order (sorted by
`WarehouseId, ItemId, VariantId`) so two overlapping orders cannot deadlock.

**R7.3** Document numbers are allocated by an atomic `UPDATE ... OUTPUT`. Two simultaneous
orders never receive the same `OrderNo`.

**R7.4** A failed `@@ROWCOUNT` check surfaces as `409 Conflict` with the offending item named,
so the client can show "only 2 left" rather than a generic failure.

---

## 8. Cart

**R8.1** One active cart per customer per account.

**R8.2** Adding an item validates: item exists in this account, `IsActive = 1`, `IsDeleted = 0`,
`IsSellableOnline = 1`, quantity > 0, and available stock in the fulfilling warehouse.

**R8.3** The cart stores `ItemId`, `VariantId` and `Quantity` — plus `AddedRate` **for display
only**, so the UI can flag a price change. Totals shown on the cart screen are computed by the
backend on every fetch, from current prices.

**R8.4** Adding to a cart does **not** reserve stock. Reservation happens at order creation.
This is a deliberate trade-off: reserving at add-to-cart starves inventory on abandoned carts.

**R8.5** A cart is re-validated in full at checkout. Anything stale — price changed, item
deactivated, stock gone — is reported per line, and checkout is refused until the customer
acknowledges. The cart is not silently repriced upward.

---

## 9. Order lifecycle

```
Draft -> Pending -> Confirmed -> Processing -> Shipped -> OutForDelivery -> Delivered -> Completed
                 \-> Cancelled                                          \-> Returned
```

**R9.1** `CreateOrderAsync` executes in this order, inside one transaction:

1. Resolve `AccountId` / `UserId` from the token.
2. Resolve and validate the customer (belongs to this account).
3. Validate the active branch (R2.4).
4. Validate the warehouse against branch and account (R3.2).
5. Load the cart and its lines.
6. **Batch-load** every referenced item, variant and branch price in one query each.
7. **Batch-load** stock for all lines in one query.
8. Validate each line: active, sellable, quantity > 0, stock available.
9. Compute line amounts, discounts, tax, delivery charge, totals — server-side.
10. Validate and apply any coupon (§11).
11. Allocate `OrderNo` from `NumberSeries`.
12. Insert `OrderHeader`.
13. Insert `OrderRow`s in one batch.
14. Decrement / reserve stock with the conditional `UPDATE`, one row at a time, in sorted order.
15. Insert `OrderStatusHistory`.
16. Create the pending `Payment` record.
17. Commit. Clear the cart.

**R9.2** Steps 6 and 7 are batch loads. There is no database call inside the line loop —
a 40-line order performs a fixed number of queries, not 40× that.

**R9.3** Any failure rolls the whole thing back. There is no state in which an order exists but
stock was not decremented, or vice versa.

**R9.4** Prohibited, each with its own test:

- ordering an inactive, deleted or non-sellable item
- ordering more than available stock
- supplying a price, discount or total
- supplying an `OrderNo`
- reading or modifying another account's order
- reading or modifying another customer's order within the same account
- a status transition not permitted by the diagram above

**R9.5** Status transitions are validated against an explicit allowed-transition table.
`Delivered → Pending` is rejected. Every transition writes an `OrderStatusHistory` row recording
who changed it, when, and from/to.

**R9.7** What is delivered is not always what was ordered. Until the order leaves the shop
(Pending, Confirmed, Processing), staff may replace the delivery list: short quantities, items
that are out, and items the customer asked for in the note or on the phone. What comes off goes
back to stock as a `SalesReturn`; what goes on is taken as a `Sales` movement and refused if the
shop has not got it; new items take today's branch price; the coupon (cap, minimum) and the
delivery charge are worked out again; the pending payment follows the new total; a history row
`Adjusted: ...` records exactly what changed and why. Once Shipped the list is fixed.

**R9.6** Cancelling an order that has already decremented stock writes a compensating
`SalesReturn`-style inward transaction. Stock is never restored by a bare `UPDATE`.

**R9.8 - Delivered now, paid later, in parts.** Delivery and payment are two facts. A cash order is
delivered with `amountPaid` - all, part, or 0 - and every later `confirm-cash { amount }` adds a part.
`PaidAmount` below the total is *PartiallyPaid* (6); the order stays on the due list
(`GET /api/orders?due=true`, due = total - paid) and in the day summary until the last taka. More than the
total is refused.

**R9.9 - Items can come back at the door.** From Shipped to Delivered, `POST /api/orders/{id}/returns`
records per line how much the customer did not keep: those lines shrink or go, stock returns through the
posting engine (SalesReturn), the totals are recomputed from what is left and the payment follows the new
total (paid re-read as Paid / PartiallyPaid / Pending; an overpayment is a refund owed, said in the history).
Everything back makes the order *Returned* (10) with nothing owed - not even delivery.

**R9.10 - Online payment is off until a gateway exists.** `Payments:OnlineEnabled` gates checkout; the app
shows the choice greyed out as "coming soon".

---

## 10. Pricing and totals

**R10.1** Computed on the backend, always:

```
LineAmount   = Quantity × ResolvedRate
LineDiscount = per-line discount (amount or percentage, resolved server-side)
LineTax      = (LineAmount − LineDiscount) × TaxPercentage / 100
Subtotal     = Σ (LineAmount − LineDiscount)
OrderDiscount= coupon / promotion, validated server-side
Tax          = Σ LineTax
Total        = Subtotal − OrderDiscount + Tax + DeliveryCharge
```

**R10.2** Rounding: line amounts round half-away-from-zero to 2 dp *after* the line calculation;
totals sum already-rounded lines. Rates keep 4 dp. This is applied in one helper, so the API and
any future invoice PDF cannot disagree by a cent.

**R10.3** If a client-supplied total is present in a request, it is ignored — not compared, not
echoed. Comparing invites a timing oracle and adds nothing: the server value is authoritative
either way.

**R10.4** Stock, price and discount logic exists in **one** place — the service layer. It is not
reimplemented in Flutter, in a controller, or in a repository. Flutter displays what it is given.

---

## 11. Coupons and discounts

**R11.1** Every coupon is validated server-side against: active, within date range, usage limit
not exceeded, per-customer limit not exceeded, minimum order amount met, and scope
(account, branch, item, category) matching the order.

**R11.2** Percentage discounts are capped by `MaxDiscountAmount` when set.

**R11.3** `CouponUsage` is written inside the order transaction, so a usage limit cannot be
exceeded by two concurrent redemptions.

---

## 12. Payment

**R12.1** Statuses: `Pending`, `Paid`, `Failed`, `Refunded`, `PartiallyRefunded`.

**R12.2** Payment status is set by the backend from a verified provider callback or a verified
server-to-server confirmation. A client claiming "paid" changes nothing.

**R12.3** The provider is behind `IPaymentProvider`; no provider-specific type appears in
`OrderService`. A mock provider is used until a real one is integrated.

**R12.4** Provider callbacks are verified (signature / server-side lookup) and are idempotent —
a replayed callback does not double-credit an order.

---

## 13. Authorization

| Role | Scope |
|---|---|
| AccountOwner | all branches, all permissions |
| Admin | all branches, all permissions except account deletion |
| BranchManager | assigned branches; full operational permissions there |
| Staff | assigned branches; read-only - sees orders, stock, customers, deliveries, payments, the catalogue; changes nothing |
| Customer | own cart, own orders, own profile, public catalog |
| *(visitor)* | public catalog and a priced basket, by shop code; nothing personal |

**R13.1** Roles are extensible. The table above is seed data, not an enum in code. Authorization
checks a **permission code**, never a role name.

**R13.2** A role sent by the client is ignored. Roles and permissions come from the database via
the token's claims, re-validated against `SecurityStamp`.

**R13.3** Permission and branch access are both checked. Having `item.update` does not permit
updating an item in a branch the user cannot access.

**R13.4 - The shop is open before anyone signs in.** A visitor who names the shop (`X-Shop-Code`) sees
the shelf, the offers and a priced basket; nothing personal, and nothing that writes. An account is
asked for at the moment it is needed - placing the order - and a basket built before that carries
over into the account.

**R13.5 - A customer signs up with a phone number or an email, or both, and a password.** Each must be
unused in that shop; the same phone may belong to a customer of another shop. Either one signs in,
as does the user name. Passwords are hashed and never stored or shown. An email gets a confirmation
code, but signing in never waits for it. Google sign-in (when configured) identifies by verified email.
Whatever the way in, **an order needs a mobile number on the account**: checkout refuses until one is
added (`PUT /api/auth/phone`), and the app asks for it once, at the first checkout. Outside services
are free-tier only - see `docs/FREE_SETUP.md`.

**R13.6 - The owner builds the team.** Staff are created by a user holding `user.create`, with a user
name, a phone and/or email, a password and a role; they never self-register. A customer cannot become
staff by editing anything of their own.

---

## 14. Reviews

**R14.1** A customer may review an item only if they have a `Delivered` order containing it.
**R14.2** One review per customer per item; editable, not duplicable.
**R14.3** Reviews are account-scoped — a review written for one shop is not shown on another.

---

## 15. Validation

**R15.1** Every write endpoint validates its request DTO (FluentValidation) before the service
runs. Failures return `400` with a per-field `errors` array.

**R15.2** Validation is defence in depth, not the security boundary — the service re-checks
tenant, branch and warehouse ownership regardless of what the validator allowed.

**R15.3** All database access is parameterised, via EF Core LINQ or `FromSqlInterpolated`.
String-concatenated SQL is prohibited.
