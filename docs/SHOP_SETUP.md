# Running the shop: from opening day to every morning

This is the shop side of the app - what the owner and the staff do, in the order they do it.
Everything here is under **More → Shop setup** in the app (visible to anyone with item, category
or price permissions). The customer side (browse, order, pay) is described in BUSINESS_RULES.md.

## Who does what

| Role | Sees | Does |
|---|---|---|
| Account owner | everything | creates the team, sets prices, opens branches |
| Admin | everything but account deletion | day-to-day setup and running |
| Branch manager | their branch | items, stock, prices for their branch, orders |
| Staff | their branches, read-only | looks at orders, stock, customers, deliveries and payments; changes nothing |
| Customer | the shelf, their own orders | buys |

The owner adds people under **More → Team** (name, user name, phone or email, password, role, home
branch). Nobody else can make a staff account.

## Opening day - four steps, in order

The *Getting started* card at the top of Shop setup ticks these off as they happen.

### 1. Categories
What the shelves are called: *Rice & Grains*, *Cooking Oil*, *Spices*, *Vegetables*… Each can have
a Bangla name and a picture (the front page shows the picture in the category strip). Sub-categories
are allowed but a small shop does fine with one level.

### 2. Units (and brands)
How things are sold: `kg`, `gm`, `ltr`, `pc`, `pkt`, `dz`. Weight and volume units get 3 decimals
(so 1.250 kg is possible); pieces get 0. Brands are optional - loose rice has none; a packet of
biscuits does.

### 3. Items - one at a time or all at once
**One at a time:** Items → *New item*. Name (English, Bangla), the
barcode - **tap the scanner icon and point the camera at the pack**, category, unit, brand, prices
(selling, MRP, purchase), *Sell in the app* on/off, low-stock level, an opening quantity that goes
straight into stock on save. The item code (`ITM-000001`) is given by the shop on save - like an
order number - and shown read-only afterwards; the barcode is the pack's own and is kept alongside.

**All at once (recommended for opening day):** Shop setup → *Upload items (Excel)*.
1. *Download the sheet* - an .xlsx with the columns and two example rows; the *Help* tab explains
   each column and lists the categories, brands and units the shop already has.
2. Fill one row per item in Excel or Google Sheets. Category, brand and unit are **names** - a name
   the shop does not have yet is created on the way in, so the sheet can build the whole structure.
   `OpeningQty` and `OpeningRate` are the count on the shelf and what it cost.
3. *Choose the filled sheet* and upload. The answer says how many were created, updated, and which
   rows could not be read and why ("Row 14: SellingPrice 'abc' is not a number"). Good rows are kept;
   fix the bad ones and upload the same file again. Leave `Code` blank for a new item - the shop
   issues one; a code from the price sheet, or a barcode already on the shelf, updates that item
   rather than duplicating it.

The same sheet is how a supplier's catalogue or a second branch's list comes in later.

### 4. Opening stock
If the sheet carried `OpeningQty`, this is done. Otherwise Shop setup → *Opening stock*: pick the
warehouse, add items with quantity and cost, post once. From here on stock only moves through
purchases, sales, returns and adjustments - never by typing a number over it.

## Every morning - the price sheet

Some things change price every day: rice, onions, eggs, fish. The morning routine takes two minutes:

1. Shop setup → *Today's prices (Excel)* → *Download today's price sheet*. It comes **pre-filled**
   with every item, its code, barcode, unit and **today's selling price, MRP and purchase price**.
2. Change only the numbers that moved. (Optional `Branch` column: a branch code or name gives only
   that branch the price; blank is shop-wide.)
3. Upload. Untouched rows are skipped; changed rows take effect at once on the shelf and in every
   new basket. Orders already placed keep the price of their day (R10).

Every change - from the sheet or from the item screen - is kept in the item's **price history**
(open the item: the list at the bottom shows date, old → new, and whether it came from a sheet or by
hand). `GET /api/items/{id}/price-history` for reports.

## Every day - the rest

- **Customer orders** (More): the number waiting for confirmation is on the tile. Confirm → pack →
  out for delivery → delivered. At the door the rider records what came back and what cash came in
  (all, part, or nothing); the order stays on the **Due** list until the last taka.
- **Stock** (More): current levels and the low-stock list; adjustments with a reason.
- **The shop today**: orders, sales, money due, best sellers.
- **Purchases** (API today, screen later): receiving goods from a supplier posts stock in with the
  cost; a purchase return posts it out.

## Barcodes

- The scanner reads EAN-13/8, UPC, Code 128/39 and QR with the phone camera (Android asks for camera
  permission once; on the web it uses the browser's camera).
- Items → scanner icon: a known barcode opens that item; an unknown one offers *New item* with the
  barcode already filled in.
- In the item editor the scanner icon sits next to the barcode field.
- Barcodes are also a column in both sheets, so a supplier list with barcodes needs no typing.

## Where the numbers live

| Fact | Table | Changed by |
|---|---|---|
| Item, prices, barcode | `Item` (+ `ItemBranchPrice` per branch) | item screen, item sheet, price sheet |
| Price changes | `ItemPriceHistory` | every price write |
| Stock | `ItemBranchWarehouseStock` via `InventoryHeader/Row` | opening stock, purchases, sales, returns, adjustments |
| Categories, brands, units | `Category`, `Brand`, `Unit` | their screens, or created by the item sheet |
