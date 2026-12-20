using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ECommerceSaaS.Infrastructure.Payments;

namespace ECommerceSaaS.IntegrationTests;

[Collection("api")]
public sealed class CommerceTests
{
    private readonly ApiFactory _factory;

    public CommerceTests(ApiFactory factory) => _factory = factory;

    [Fact]
    public async Task A_shopper_can_fill_a_basket_and_check_out_with_cash_on_delivery()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var eggs = await ItemIdAsync(owner, "LENT-001");
        var before = await AvailableAsync(owner, eggs);

        var cart = await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = eggs, quantity = 2 });
        Assert.Single(cart.Items);
        Assert.True(cart.CanCheckout);
        Assert.Equal(2m, cart.Items[0].Quantity);
        Assert.True(cart.Summary.Total > 0);

        var order = await PostAsync<OrderRow>(shopper, "/api/orders/checkout", new
        {
            address = new { label = "Home", recipientName = "Test Shopper", phone = "01700000000", addressLine1 = "House 1, Road 2", area = "Joar Shahara", city = "Dhaka" },
            paymentMethod = "CashOnDelivery",
            totalAmount = 1,
            orderNo = "HACK-1",
        });

        Assert.Contains("ORD-", order.OrderNo);
        Assert.Equal("Pending", order.StatusName);
        Assert.Equal(cart.Summary.Total, order.TotalAmount);
        Assert.Equal("Pending", order.PaymentStatusName);
        Assert.NotNull(order.Payment);

        Assert.Equal(before - 2, await AvailableAsync(owner, eggs));

        var emptied = await shopper.GetFromJsonAsync<Envelope<CartRow>>("/api/cart", ApiFactory.Json);
        Assert.Empty(emptied!.Data!.Items);

        var mine = await shopper.GetFromJsonAsync<Envelope<PagePayload<OrderListRow>>>("/api/orders/mine", ApiFactory.Json);
        Assert.Contains(mine!.Data!.Items, o => o.HeaderId == order.HeaderId);
    }

    [Fact]
    public async Task Delivery_is_free_above_the_branch_threshold_and_charged_below_it()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var salt = await ItemIdAsync(owner, "SALT-001");
        var rice = await ItemIdAsync(owner, "RICE-001");

        var small = await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = salt, quantity = 1 });
        Assert.Equal(30m, small.Summary.DeliveryCharge);

        var big = await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = rice, quantity = 2 });
        Assert.True(big.Summary.SubTotal >= 500m);
        Assert.Equal(0m, big.Summary.DeliveryCharge);
    }

    [Fact]
    public async Task Two_shoppers_buying_the_last_unit_and_exactly_one_succeeds()
    {
        var owner = await OwnerAsync();
        var warehouseId = await DefaultWarehouseAsync(owner);

        var itemId = await NewItemAsync(owner, 120m);
        await PostAsync<object>(owner, "/api/inventory/opening-stock", new { warehouseId, lines = new[] { new { itemId, variantId = 0, quantity = 1, rate = 100 } } });

        var first = await NewShopperAsync();
        var second = await NewShopperAsync();
        await PostAsync<CartRow>(first, "/api/cart/items", new { itemId, quantity = 1 });
        await PostAsync<CartRow>(second, "/api/cart/items", new { itemId, quantity = 1 });

        var checkout = new
        {
            address = new { recipientName = "Racer", phone = "01700000001", addressLine1 = "Somewhere", city = "Dhaka" },
            paymentMethod = "CashOnDelivery",
        };

        var results = await Task.WhenAll(
            first.PostAsJsonAsync("/api/orders/checkout", checkout),
            second.PostAsJsonAsync("/api/orders/checkout", checkout));

        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0m, await AvailableAsync(owner, itemId));
    }

    [Fact]
    public async Task Cancelling_an_order_gives_its_stock_back_through_a_return_movement()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var tea = await ItemIdAsync(owner, "TEA-001");
        var before = await AvailableAsync(owner, tea);

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = tea, quantity = 3 });
        var order = await CheckoutAsync(shopper);
        Assert.Equal(before - 3, await AvailableAsync(owner, tea));

        var cancelled = await PostAsync<OrderRow>(shopper, $"/api/orders/{order.HeaderId}/cancel-mine", new { reason = "Changed my mind" });
        Assert.Equal("Cancelled", cancelled.StatusName);
        Assert.Equal(before, await AvailableAsync(owner, tea));

        var history = await owner.GetFromJsonAsync<Envelope<PagePayload<MovementRow>>>($"/api/stock/history/{tea}?pageSize=5", ApiFactory.Json);
        Assert.Equal("SalesReturn", history!.Data!.Items[0].TransactionTypeName);
        Assert.Equal("Sales", history.Data.Items[1].TransactionTypeName);
    }

    [Fact]
    public async Task The_shop_moves_an_order_to_the_door_and_cash_is_recorded_on_delivery()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = await ItemIdAsync(owner, "SUGR-001"), quantity = 1 });
        var order = await CheckoutAsync(shopper);

        var confirmed = await PutAsync<OrderRow>(owner, $"/api/orders/{order.HeaderId}/status", new { status = "Confirmed" });
        Assert.Equal("Confirmed", confirmed.StatusName);
        Assert.NotNull(confirmed.Delivery);

        var backwards = await owner.PutAsJsonAsync($"/api/orders/{order.HeaderId}/status", new { status = "Pending" });
        Assert.Equal(HttpStatusCode.Conflict, backwards.StatusCode);

        await PutAsync<object>(owner, $"/api/deliveries/{confirmed.Delivery!.DeliveryId}/status", new { status = "Assigned" });
        await PutAsync<object>(owner, $"/api/deliveries/{confirmed.Delivery.DeliveryId}/status", new { status = "PickedUp" });
        await PutAsync<object>(owner, $"/api/deliveries/{confirmed.Delivery.DeliveryId}/status", new { status = "OutForDelivery" });
        var delivered = await PutAsync<object>(owner, $"/api/deliveries/{confirmed.Delivery.DeliveryId}/status", new { status = "Delivered" });

        var final = (await shopper.GetFromJsonAsync<Envelope<OrderRow>>($"/api/orders/{order.HeaderId}", ApiFactory.Json))!.Data!;
        Assert.Equal("Delivered", final.StatusName);
        Assert.Equal("Paid", final.PaymentStatusName);
        Assert.Contains(final.History, h => h.ToStatusName == "Shipped");
        Assert.Contains(final.History, h => h.ToStatusName == "OutForDelivery");

        var tooLate = await shopper.PostAsJsonAsync($"/api/orders/{order.HeaderId}/cancel-mine", new { });
        Assert.Equal(HttpStatusCode.Conflict, tooLate.StatusCode);

        var tracking = (await shopper.GetFromJsonAsync<Envelope<TrackingRow>>($"/api/orders/{order.HeaderId}/tracking", ApiFactory.Json))!.Data!;
        Assert.All(tracking.Steps, s => Assert.True(s.Done));
    }

    [Fact]
    public async Task A_coupon_is_applied_server_side_and_its_per_customer_limit_holds()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var rice = await ItemIdAsync(owner, "RICE-001");

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = rice, quantity = 1 });
        var withCoupon = await PostAsync<CartRow>(shopper, "/api/cart/coupon", new { code = "welcome10" });

        Assert.Equal("WELCOME10", withCoupon.Summary.CouponCode);
        Assert.Equal(41.50m, withCoupon.Summary.CouponDiscount);
        Assert.Null(withCoupon.Summary.CouponMessage);

        var withSalt = await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = await ItemIdAsync(owner, "SALT-001"), quantity = 1 });
        Assert.Equal(Math.Round(withSalt.Summary.SubTotal * 0.10m, 2), withSalt.Summary.CouponDiscount);

        var order = await CheckoutAsync(shopper);
        Assert.Equal("WELCOME10", order.CouponCode);
        Assert.Equal(withSalt.Summary.CouponDiscount, order.DiscountAmount);

        for (var i = 0; i < 2; i++)
        {
            await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = rice, quantity = 1 });
            await PostAsync<CartRow>(shopper, "/api/cart/coupon", new { code = "WELCOME10" });
            await CheckoutAsync(shopper);
        }

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = rice, quantity = 1 });
        var exhausted = await PostAsync<CartRow>(shopper, "/api/cart/coupon", new { code = "WELCOME10" });
        Assert.Equal(0m, exhausted.Summary.CouponDiscount);
        Assert.Equal("You have already used this code", exhausted.Summary.CouponMessage);
    }

    [Fact]
    public async Task A_promotion_discounts_the_line_without_the_customer_doing_anything()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var biscuits = await ItemIdAsync(owner, "BISC-001");

        var cart = await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = biscuits, quantity = 2 });
        var line = cart.Items.Single();

        Assert.Equal("Tea time", line.PromotionName);
        Assert.Equal(Math.Round(line.LineAmount * 0.05m, 2), line.DiscountAmount);
    }

    [Fact]
    public async Task An_online_payment_is_settled_by_a_signed_callback_and_a_replay_changes_nothing()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = await ItemIdAsync(owner, "OIL-002"), quantity = 1 });

        var order = await PostAsync<OrderRow>(shopper, "/api/orders/checkout", new
        {
            address = new { recipientName = "Online Payer", phone = "01700000002", addressLine1 = "Somewhere", city = "Dhaka" },
            paymentMethod = "Online",
        });

        var initiated = await PostAsync<InitiatedRow>(shopper, $"/api/payments/order/{order.HeaderId}/initiate", new { });
        Assert.Equal("mock", initiated.Provider);
        Assert.StartsWith("mock-", initiated.ProviderReference);

        var anonymous = _factory.CreateClient();
        var signer = new MockPaymentProvider(new MockPaymentOptions("dev-mock-payment-secret-change-me"));
        var transactionId = $"txn-{Guid.NewGuid():N}";

        var forged = await anonymous.PostAsJsonAsync("/api/payments/callback/mock", new { providerReference = initiated.ProviderReference, transactionId, status = "success", amount = order.TotalAmount, signature = "nope" });
        Assert.Equal(HttpStatusCode.Unauthorized, forged.StatusCode);

        var callback = new { providerReference = initiated.ProviderReference, transactionId, status = "success", amount = order.TotalAmount, signature = signer.Sign(initiated.ProviderReference, transactionId, "success", order.TotalAmount) };

        var applied = await anonymous.PostAsJsonAsync("/api/payments/callback/mock", callback);
        Assert.Equal(HttpStatusCode.OK, applied.StatusCode);
        Assert.Equal("applied", (await applied.Content.ReadFromJsonAsync<Envelope<string>>(ApiFactory.Json))!.Data);

        var replayed = await anonymous.PostAsJsonAsync("/api/payments/callback/mock", callback);
        Assert.Equal("duplicate", (await replayed.Content.ReadFromJsonAsync<Envelope<string>>(ApiFactory.Json))!.Data);

        var paid = (await shopper.GetFromJsonAsync<Envelope<OrderRow>>($"/api/orders/{order.HeaderId}", ApiFactory.Json))!.Data!;
        Assert.Equal("Paid", paid.PaymentStatusName);
        Assert.Equal(order.TotalAmount, paid.Payment!.PaidAmount);
    }

    [Fact]
    public async Task Another_customers_order_is_a_404_and_staff_see_it_with_order_read()
    {
        var alice = await NewShopperAsync();
        var bob = await NewShopperAsync();
        var owner = await OwnerAsync();
        await PostAsync<CartRow>(alice, "/api/cart/items", new { itemId = await ItemIdAsync(owner, "CLN-001"), quantity = 1 });
        var order = await CheckoutAsync(alice);

        var bobsView = await bob.GetAsync($"/api/orders/{order.HeaderId}");
        Assert.Equal(HttpStatusCode.NotFound, bobsView.StatusCode);

        var bobsCancel = await bob.PostAsJsonAsync($"/api/orders/{order.HeaderId}/cancel-mine", new { });
        Assert.Equal(HttpStatusCode.NotFound, bobsCancel.StatusCode);

        var staffView = await owner.GetAsync($"/api/orders/{order.HeaderId}");
        Assert.Equal(HttpStatusCode.OK, staffView.StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await bob.GetAsync("/api/orders")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.GetAsync("/api/reports/sales-summary")).StatusCode);
    }

    [Fact]
    public async Task A_transfer_moves_stock_between_warehouses_atomically_and_a_short_source_is_refused()
    {
        var owner = await OwnerAsync();
        var warehouses = (await owner.GetFromJsonAsync<Envelope<PagePayload<WarehouseRow>>>("/api/warehouses?pageSize=100", ApiFactory.Json))!.Data!.Items;
        var from = warehouses.Single(w => w.WarehouseCode == "JSB-MAIN");
        var to = warehouses.Single(w => w.WarehouseCode == "BSD-MAIN");
        var itemId = await NewItemAsync(owner, 50m);

        await PostAsync<object>(owner, "/api/inventory/opening-stock", new { warehouseId = from.WarehouseId, lines = new[] { new { itemId, variantId = 0, quantity = 5, rate = 40 } } });

        var transfer = await PostAsync<InventoryRow>(owner, "/api/inventory/transfer", new { fromWarehouseId = from.WarehouseId, toWarehouseId = to.WarehouseId, lines = new[] { new { itemId, variantId = 0, quantity = 2 } } });
        Assert.Equal("TransferOut", transfer.TransactionTypeName);
        Assert.NotNull(transfer.CounterHeaderId);

        var levels = (await owner.GetFromJsonAsync<Envelope<IReadOnlyList<StockRow>>>($"/api/stock/item/{itemId}", ApiFactory.Json))!.Data!;
        Assert.Equal(3m, levels.Single(l => l.WarehouseId == from.WarehouseId).AvailableQuantity);
        Assert.Equal(2m, levels.Single(l => l.WarehouseId == to.WarehouseId).AvailableQuantity);

        var tooMany = await owner.PostAsJsonAsync("/api/inventory/transfer", new { fromWarehouseId = from.WarehouseId, toWarehouseId = to.WarehouseId, lines = new[] { new { itemId, variantId = 0, quantity = 10 } } });
        Assert.Equal(HttpStatusCode.Conflict, tooMany.StatusCode);

        levels = (await owner.GetFromJsonAsync<Envelope<IReadOnlyList<StockRow>>>($"/api/stock/item/{itemId}", ApiFactory.Json))!.Data!;
        Assert.Equal(3m, levels.Single(l => l.WarehouseId == from.WarehouseId).AvailableQuantity);
        Assert.Equal(2m, levels.Single(l => l.WarehouseId == to.WarehouseId).AvailableQuantity);
    }

    [Fact]
    public async Task A_posted_purchase_brings_stock_in_and_the_reports_see_the_sales()
    {
        var owner = await OwnerAsync();
        var warehouseId = await DefaultWarehouseAsync(owner);
        var itemId = await NewItemAsync(owner, 80m);

        var supplier = await PostAsync<SupplierRow>(owner, "/api/suppliers", new { code = $"SUP-{Guid.NewGuid():N}"[..12], name = "Karwan Bazar Wholesale", nameBn = "কারওয়ান বাজার পাইকারি" });
        var purchase = await PostAsync<PurchaseRow>(owner, "/api/purchases", new { warehouseId, supplierId = supplier.SupplierId, lines = new[] { new { itemId, variantId = 0, quantity = 12, rate = 60 } } });

        Assert.StartsWith("PUR-", purchase.PurchaseNo);
        Assert.Equal(2, purchase.Status);
        Assert.Equal(720m, purchase.TotalAmount);
        Assert.Equal(12m, await AvailableAsync(owner, itemId));

        var summary = (await owner.GetFromJsonAsync<Envelope<SalesSummaryRow>>("/api/reports/sales-summary", ApiFactory.Json))!.Data!;
        Assert.True(summary.Orders >= 1);

        var top = (await owner.GetFromJsonAsync<Envelope<IReadOnlyList<TopItemRow>>>("/api/reports/top-items?take=5", ApiFactory.Json))!.Data!;
        Assert.NotEmpty(top);

        var purchases = (await owner.GetFromJsonAsync<Envelope<PurchaseSummaryRow>>("/api/reports/purchase-summary", ApiFactory.Json))!.Data!;
        Assert.True(purchases.Amount >= 720m);
    }

    [Fact]
    public async Task The_shop_adjusts_the_delivery_and_stock_and_money_follow()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var rice = await ItemIdAsync(owner, "RICE-002");
        var salt = await ItemIdAsync(owner, "SALT-001");
        var sugar = await ItemIdAsync(owner, "SUGR-001");
        var riceBefore = await AvailableAsync(owner, rice);
        var saltBefore = await AvailableAsync(owner, salt);
        var sugarBefore = await AvailableAsync(owner, sugar);

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = rice, quantity = 3 });
        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = salt, quantity = 1 });
        var order = await PostAsync<OrderRow>(shopper, "/api/orders/checkout", new
        {
            address = new { recipientName = "Test Shopper", phone = "01700000000", addressLine1 = "House 1", city = "Dhaka" },
            paymentMethod = "CashOnDelivery",
            notes = "Please add 2 kg sugar",
        });

        var adjusted = await PutAsync<OrderRow>(owner, $"/api/orders/{order.HeaderId}/lines", new
        {
            lines = new[] { new { itemId = rice, variantId = 0, quantity = 2 }, new { itemId = sugar, variantId = 0, quantity = 2 } },
            reason = "Called the customer",
        });

        Assert.Equal(riceBefore - 2, await AvailableAsync(owner, rice));
        Assert.Equal(saltBefore, await AvailableAsync(owner, salt));
        Assert.Equal(sugarBefore - 2, await AvailableAsync(owner, sugar));

        var detail = (await owner.GetFromJsonAsync<Envelope<OrderDetailRow>>($"/api/orders/{order.HeaderId}", ApiFactory.Json))!.Data!;
        Assert.Equal(2, detail.Rows.Count);
        Assert.Equal(2m, detail.Rows.Single(r => r.ItemId == rice).Quantity);
        Assert.Equal(2m, detail.Rows.Single(r => r.ItemId == sugar).Quantity);
        Assert.Equal(detail.Rows.Sum(r => r.LineTotal) + detail.DeliveryCharge, adjusted.TotalAmount);
        Assert.Equal(adjusted.TotalAmount, detail.Payment!.Amount);
        Assert.Contains(detail.History, h => h.Remarks != null && h.Remarks.StartsWith("Adjusted:") && h.Remarks.Contains("Called the customer"));

        await PutAsync<object>(owner, $"/api/orders/{order.HeaderId}/status", new { status = "Shipped" });
        var tooLate = await owner.PutAsJsonAsync($"/api/orders/{order.HeaderId}/lines", new { lines = new[] { new { itemId = rice, variantId = 0, quantity = 1 } } });
        Assert.Equal(HttpStatusCode.Conflict, tooLate.StatusCode);
    }


    [Fact]
    public async Task A_cash_order_can_be_delivered_now_and_paid_later_and_is_tracked_as_due()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = await ItemIdAsync(owner, "LENT-001"), quantity = 1 });
        var order = await CheckoutAsync(shopper);

        var delivered = await PutAsync<OrderRow>(owner, $"/api/orders/{order.HeaderId}/status", new { status = "Delivered", cashCollected = false });
        Assert.Equal("Delivered", delivered.StatusName);
        Assert.Equal("Pending", delivered.PaymentStatusName);

        var due = (await owner.GetFromJsonAsync<Envelope<PagePayload<OrderListRow>>>("/api/orders?due=true", ApiFactory.Json))!.Data!;
        Assert.Contains(due.Items, o => o.HeaderId == order.HeaderId);
        var summary = (await owner.GetFromJsonAsync<Envelope<DueSummaryRow>>("/api/reports/order-summary", ApiFactory.Json))!.Data!;
        Assert.True(summary.DueCount >= 1);
        Assert.True(summary.DueAmount >= order.TotalAmount);

        var paid = await PostAsync<PaymentRow>(owner, $"/api/payments/order/{order.HeaderId}/confirm-cash", new { });
        Assert.Equal("Paid", paid.StatusName);
        var after = (await owner.GetFromJsonAsync<Envelope<PagePayload<OrderListRow>>>("/api/orders?due=true", ApiFactory.Json))!.Data!;
        Assert.DoesNotContain(after.Items, o => o.HeaderId == order.HeaderId);

        var raw = await owner.GetStringAsync($"/api/orders/{order.HeaderId}");
        Assert.Matches("\"orderDate\":\"[0-9T:.-]+Z\"", raw);
    }

    [Fact]
    public async Task At_the_door_some_items_come_back_and_the_bill_and_the_stock_follow()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var rice = await ItemIdAsync(owner, "RICE-001");
        var lentils = await ItemIdAsync(owner, "LENT-001");
        var riceBefore = await AvailableAsync(owner, rice);

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = rice, quantity = 2 });
        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = lentils, quantity = 1 });
        var order = await CheckoutAsync(shopper);
        await PutAsync<OrderRow>(owner, $"/api/orders/{order.HeaderId}/status", new { status = "OutForDelivery" });

        var before = (await owner.GetFromJsonAsync<Envelope<OrderDetailRow>>($"/api/orders/{order.HeaderId}", ApiFactory.Json))!.Data!;
        var riceRow = before.Rows.Single(r => r.ItemId == rice);
        var lentilRow = before.Rows.Single(r => r.ItemId == lentils);

        var returned = await PostAsync<OrderRow>(owner, $"/api/orders/{order.HeaderId}/returns", new
        {
            lines = new[] { new { rowId = riceRow.RowId, quantity = 1 }, new { rowId = lentilRow.RowId, quantity = 1 } },
            reason = "Did not want the lentils",
        });

        var after = (await owner.GetFromJsonAsync<Envelope<OrderDetailRow>>($"/api/orders/{order.HeaderId}", ApiFactory.Json))!.Data!;
        Assert.Single(after.Rows);
        Assert.Equal(1m, after.Rows.Single().Quantity);
        Assert.True(returned.TotalAmount < before.TotalAmount);
        Assert.Contains(after.History, h => h.Remarks != null && h.Remarks.StartsWith("Returned:"));
        Assert.Equal(returned.TotalAmount, after.Payment!.Amount);
        Assert.Equal(riceBefore - 1, await AvailableAsync(owner, rice));

        var half = Math.Round(returned.TotalAmount / 2, 2);
        var delivered = await PutAsync<OrderRow>(owner, $"/api/orders/{order.HeaderId}/status", new { status = "Delivered", amountPaid = half });
        Assert.Equal("PartiallyPaid", delivered.PaymentStatusName);
        Assert.Equal(half, delivered.Payment!.PaidAmount);

        var due = (await owner.GetFromJsonAsync<Envelope<PagePayload<OrderListRow>>>("/api/orders?due=true", ApiFactory.Json))!.Data!;
        Assert.Contains(due.Items, o => o.HeaderId == order.HeaderId);

        var tooMuch = await owner.PostAsJsonAsync($"/api/payments/order/{order.HeaderId}/confirm-cash", new { amount = returned.TotalAmount });
        Assert.Equal(HttpStatusCode.BadRequest, tooMuch.StatusCode);
        var settled = await PostAsync<PaymentRow>(owner, $"/api/payments/order/{order.HeaderId}/confirm-cash", new { amount = returned.TotalAmount - half });
        Assert.Equal("Paid", settled.StatusName);
        Assert.Equal(returned.TotalAmount, settled.PaidAmount);
    }

    [Fact]
    public async Task Everything_handed_back_at_the_door_makes_the_order_a_return()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var lentils = await ItemIdAsync(owner, "LENT-001");
        var before = await AvailableAsync(owner, lentils);

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = lentils, quantity = 2 });
        var order = await CheckoutAsync(shopper);
        await PutAsync<OrderRow>(owner, $"/api/orders/{order.HeaderId}/status", new { status = "Delivered", cashCollected = false });

        var detail = (await owner.GetFromJsonAsync<Envelope<OrderDetailRow>>($"/api/orders/{order.HeaderId}", ApiFactory.Json))!.Data!;
        var all = await PostAsync<OrderRow>(owner, $"/api/orders/{order.HeaderId}/returns", new { lines = new[] { new { rowId = detail.Rows.Single().RowId, quantity = 2 } } });

        Assert.Equal("Returned", all.StatusName);
        Assert.Equal(0m, all.TotalAmount);
        Assert.Equal(before, await AvailableAsync(owner, lentils));
        var due = (await owner.GetFromJsonAsync<Envelope<PagePayload<OrderListRow>>>("/api/orders?due=true", ApiFactory.Json))!.Data!;
        Assert.DoesNotContain(due.Items, o => o.HeaderId == order.HeaderId);
    }

    [Fact]
    public async Task A_customer_asks_for_what_the_shop_does_not_list_and_the_shop_adds_it_at_its_own_price()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var salt = await ItemIdAsync(owner, "SALT-001");
        var sugar = await ItemIdAsync(owner, "SUGR-001");
        var sugarBefore = await AvailableAsync(owner, sugar);

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = salt, quantity = 1 });
        var placed = await PostAsync<ChangeOrderRow>(shopper, "/api/orders/checkout", new
        {
            address = new { recipientName = "Test Shopper", phone = "01700000000", addressLine1 = "House 1", city = "Dhaka" },
            paymentMethod = "CashOnDelivery",
            requests = new[] { new { name = "Brown sugar 1 kg", quantity = 2 }, new { name = "Olive oil", quantity = 1 }, new { name = "  ", quantity = 1 } },
        });

        Assert.Equal(2, placed.Requests.Count);
        Assert.All(placed.Requests, r => Assert.Equal("Asked", r.StatusName));

        var sugarAsk = placed.Requests.Single(r => r.Name == "Brown sugar 1 kg");
        var added = await PostAsync<ChangeOrderRow>(owner, $"/api/orders/{placed.HeaderId}/requests/{sugarAsk.RequestId}", new { itemId = sugar, variantId = 0, rate = 95.5m });

        var line = added.Rows.Single(r => r.ItemId == sugar);
        Assert.Equal(2m, line.Quantity);
        Assert.Equal(191m, line.LineTotal);
        Assert.Equal("Added", added.Requests.Single(r => r.RequestId == sugarAsk.RequestId).StatusName);
        Assert.Equal(sugarBefore - 2, await AvailableAsync(owner, sugar));
        Assert.Equal(added.TotalAmount, added.Payment!.Amount);

        var twice = await owner.PostAsJsonAsync($"/api/orders/{placed.HeaderId}/requests/{sugarAsk.RequestId}", new { itemId = sugar, rate = 90 });
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);

        var oilAsk = placed.Requests.Single(r => r.Name == "Olive oil");
        var none = await PostAsync<ChangeOrderRow>(owner, $"/api/orders/{placed.HeaderId}/requests/{oilAsk.RequestId}", new { available = false });
        Assert.Equal("NotAvailable", none.Requests.Single(r => r.RequestId == oilAsk.RequestId).StatusName);
        Assert.Equal(added.TotalAmount, none.TotalAmount);

        var stranger = await NewShopperAsync();
        var forbidden = await stranger.PostAsJsonAsync($"/api/orders/{placed.HeaderId}/requests/{oilAsk.RequestId}", new { available = false });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task A_customer_changes_the_items_until_the_shop_accepts_the_order()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var rice = await StockedItemAsync(owner, 80m);
        var tea = await ItemIdAsync(owner, "TEA-001");
        var riceBefore = await AvailableAsync(owner, rice);
        var teaBefore = await AvailableAsync(owner, tea);

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = rice, quantity = 1 });
        var order = await CheckoutAsync(shopper);
        var mine = (await shopper.GetFromJsonAsync<Envelope<ChangeOrderRow>>($"/api/orders/{order.HeaderId}", ApiFactory.Json))!.Data!;
        Assert.True(mine.CanEdit);

        var changed = await PutAsync<ChangeOrderRow>(shopper, $"/api/orders/{order.HeaderId}/mine", new
        {
            lines = new[] { new { itemId = rice, variantId = 0, quantity = 2 }, new { itemId = tea, variantId = 0, quantity = 1 } },
            notes = "Ring the bell twice",
            requests = new[] { new { name = "Fresh coriander", quantity = 1 } },
        });

        Assert.Equal(2, changed.Rows.Count);
        Assert.Single(changed.Requests);
        Assert.Equal(changed.TotalAmount, changed.Payment!.Amount);
        Assert.Equal(riceBefore - 2, await AvailableAsync(owner, rice));
        Assert.Equal(teaBefore - 1, await AvailableAsync(owner, tea));

        var emptied = await shopper.PutAsJsonAsync($"/api/orders/{order.HeaderId}/mine", new { lines = new[] { new { itemId = rice, variantId = 0, quantity = 0 } } });
        Assert.Equal(HttpStatusCode.BadRequest, emptied.StatusCode);

        var stranger = await NewShopperAsync();
        var notTheirs = await stranger.PutAsJsonAsync($"/api/orders/{order.HeaderId}/mine", new { lines = new[] { new { itemId = rice, variantId = 0, quantity = 5 } } });
        Assert.Equal(HttpStatusCode.NotFound, notTheirs.StatusCode);

        await PutAsync<object>(owner, $"/api/orders/{order.HeaderId}/status", new { status = "Confirmed" });
        var accepted = (await shopper.GetFromJsonAsync<Envelope<ChangeOrderRow>>($"/api/orders/{order.HeaderId}", ApiFactory.Json))!.Data!;
        Assert.False(accepted.CanEdit);
        var tooLate = await shopper.PutAsJsonAsync($"/api/orders/{order.HeaderId}/mine", new { lines = new[] { new { itemId = rice, variantId = 0, quantity = 3 } } });
        Assert.Equal(HttpStatusCode.Conflict, tooLate.StatusCode);
    }

    [Fact]
    public async Task A_customer_re_opens_the_order_they_cancelled_but_not_one_the_shop_cancelled()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var tea = await ItemIdAsync(owner, "TEA-001");
        var before = await AvailableAsync(owner, tea);

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = tea, quantity = 2 });
        var order = await CheckoutAsync(shopper);
        var cancelled = await PostAsync<ChangeOrderRow>(shopper, $"/api/orders/{order.HeaderId}/cancel-mine", new { reason = "Oops" });
        Assert.True(cancelled.CanReopen);
        Assert.Equal(before, await AvailableAsync(owner, tea));

        var reopened = await PostAsync<ChangeOrderRow>(shopper, $"/api/orders/{order.HeaderId}/reopen", new { });
        Assert.Equal("Pending", reopened.StatusName);
        Assert.False(reopened.CanReopen);
        Assert.True(reopened.CanEdit);
        Assert.Equal(before - 2, await AvailableAsync(owner, tea));

        var again = await shopper.PostAsJsonAsync($"/api/orders/{order.HeaderId}/reopen", new { });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        await PostAsync<object>(owner, $"/api/orders/{order.HeaderId}/cancel", new { reason = "Closed today" });
        var byShop = (await shopper.GetFromJsonAsync<Envelope<ChangeOrderRow>>($"/api/orders/{order.HeaderId}", ApiFactory.Json))!.Data!;
        Assert.False(byShop.CanReopen);
        var refused = await shopper.PostAsJsonAsync($"/api/orders/{order.HeaderId}/reopen", new { });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
    }

    [Fact]
    public async Task The_shop_rings_up_a_counter_sale_paid_in_cash_with_a_pdf_invoice()
    {
        var owner = await OwnerAsync();
        var rice = await StockedItemAsync(owner, 80m);
        var salt = await StockedItemAsync(owner, 30m);
        var riceBefore = await AvailableAsync(owner, rice);
        var saleId = Guid.NewGuid().ToString("N");

        var body = new
        {
            lines = new[] { new { itemId = rice, variantId = 0, quantity = 2m, rate = (decimal?)null }, new { itemId = salt, variantId = 0, quantity = 1m, rate = (decimal?)25m } },
            discount = 5m,
            clientSaleId = saleId,
        };

        var sale = await PostAsync<ChangeOrderRow>(owner, "/api/orders/counter-sale", body);
        var repeat = await PostAsync<ChangeOrderRow>(owner, "/api/orders/counter-sale", body);

        Assert.Equal(sale.HeaderId, repeat.HeaderId);
        Assert.Equal("Delivered", sale.StatusName);
        Assert.Equal("Paid", sale.PaymentStatusName);
        Assert.Equal(2, sale.Channel);
        Assert.False(sale.CanCancel);
        Assert.Equal(5m, sale.DiscountAmount);
        Assert.Equal(25m, sale.Rows.Single(r => r.ItemId == salt).LineTotal);
        Assert.Equal(sale.Rows.Sum(r => r.LineTotal) - 5m, sale.TotalAmount);
        Assert.Equal(sale.TotalAmount, sale.Payment!.PaidAmount);
        Assert.Equal(riceBefore - 2, await AvailableAsync(owner, rice));

        var pdf = await owner.GetAsync($"/api/orders/{sale.HeaderId}/invoice");
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType!.MediaType);

        var phone = "018" + Random.Shared.NextInt64(10_000_000, 99_999_999);
        var first = await PostAsync<ChangeOrderRow>(owner, "/api/orders/counter-sale", new { name = "Rahim Uddin", phone, lines = new[] { new { itemId = salt, variantId = 0, quantity = 1 } } });
        var second = await PostAsync<ChangeOrderRow>(owner, "/api/orders/counter-sale", new { phone = "+88" + phone, lines = new[] { new { itemId = salt, variantId = 0, quantity = 1 } } });
        Assert.Equal(first.CustomerId, second.CustomerId);
        Assert.NotEqual(sale.CustomerId, first.CustomerId);

        var shopper = await NewShopperAsync();
        var forbidden = await shopper.PostAsJsonAsync("/api/orders/counter-sale", new { lines = new[] { new { itemId = salt, variantId = 0, quantity = 1 } } });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Fact]
    public async Task A_return_on_a_counter_sale_keeps_its_discount_and_adds_no_delivery_charge()
    {
        var owner = await OwnerAsync();
        var tea = await StockedItemAsync(owner, 40m);
        var sale = await PostAsync<ChangeOrderRow>(owner, "/api/orders/counter-sale", new { lines = new[] { new { itemId = tea, variantId = 0, quantity = 3 } }, discount = 10m });
        Assert.Equal(110m, sale.TotalAmount);

        var detail = (await owner.GetFromJsonAsync<Envelope<OrderDetailRow>>($"/api/orders/{sale.HeaderId}", ApiFactory.Json))!.Data!;
        var back = await PostAsync<ChangeOrderRow>(owner, $"/api/orders/{sale.HeaderId}/returns", new { lines = new[] { new { rowId = detail.Rows.Single().RowId, quantity = 1 } } });

        var after = (await owner.GetFromJsonAsync<Envelope<OrderDetailRow>>($"/api/orders/{sale.HeaderId}", ApiFactory.Json))!.Data!;
        Assert.Equal(0m, after.DeliveryCharge);
        Assert.Equal(10m, back.DiscountAmount);
        Assert.Equal(70m, back.TotalAmount);
    }

    [Fact]
    public async Task Re_opening_twice_at_once_takes_the_stock_only_once()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var item = await StockedItemAsync(owner, 50m, 10m);

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = item, quantity = 2 });
        var order = await CheckoutAsync(shopper);
        await PostAsync<ChangeOrderRow>(shopper, $"/api/orders/{order.HeaderId}/cancel-mine", new { reason = "Oops" });
        Assert.Equal(10m, await AvailableAsync(owner, item));

        var results = await Task.WhenAll(
            shopper.PostAsJsonAsync($"/api/orders/{order.HeaderId}/reopen", new { }),
            shopper.PostAsJsonAsync($"/api/orders/{order.HeaderId}/reopen", new { }));

        Assert.Equal(1, results.Count(r => r.IsSuccessStatusCode));
        Assert.Equal(8m, await AvailableAsync(owner, item));
    }

    [Fact]
    public async Task The_counter_finds_a_customer_who_added_their_phone_after_signing_up_by_email()
    {
        var owner = await OwnerAsync();
        var salt = await StockedItemAsync(owner, 30m);
        var client = _factory.CreateClient();
        var email = $"late-{Guid.NewGuid():N}"[..22] + "@example.com";
        var registered = await client.PostAsJsonAsync("/api/auth/register", new { accountCode = TestDatabase.FirstAccountCode, fullName = "Email First", email, password = "Shopper@123" });
        registered.EnsureSuccessStatusCode();
        var session = (await registered.Content.ReadFromJsonAsync<Envelope<SessionPayload>>(ApiFactory.Json))!.Data!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var me = (await client.GetFromJsonAsync<Envelope<CustomerIdRow>>("/api/customers/me", ApiFactory.Json))!.Data!;

        var phone = "019" + Random.Shared.NextInt64(10_000_000, 99_999_999);
        (await client.PutAsJsonAsync("/api/auth/phone", new { phone })).EnsureSuccessStatusCode();

        var sale = await PostAsync<ChangeOrderRow>(owner, "/api/orders/counter-sale", new { phone, lines = new[] { new { itemId = salt, variantId = 0, quantity = 1 } } });
        Assert.Equal(me.CustomerId, sale.CustomerId);
    }

    [Fact]
    public async Task A_request_answered_twice_at_once_adds_the_item_only_once()
    {
        var shopper = await NewShopperAsync();
        var owner = await OwnerAsync();
        var salt = await StockedItemAsync(owner, 30m);
        var found = await StockedItemAsync(owner, 55m, 10m);

        await PostAsync<CartRow>(shopper, "/api/cart/items", new { itemId = salt, quantity = 1 });
        var placed = await PostAsync<ChangeOrderRow>(shopper, "/api/orders/checkout", new
        {
            address = new { recipientName = "Test Shopper", phone = "01700000000", addressLine1 = "House 1", city = "Dhaka" },
            paymentMethod = "CashOnDelivery",
            requests = new[] { new { name = "Mustard oil", quantity = 2 } },
        });

        var url = $"/api/orders/{placed.HeaderId}/requests/{placed.Requests.Single().RequestId}";
        var results = await Task.WhenAll(
            owner.PostAsJsonAsync(url, new { itemId = found, rate = 60m }),
            owner.PostAsJsonAsync(url, new { itemId = found, rate = 60m }));

        Assert.Equal(1, results.Count(r => r.IsSuccessStatusCode));
        var detail = (await owner.GetFromJsonAsync<Envelope<ChangeOrderRow>>($"/api/orders/{placed.HeaderId}", ApiFactory.Json))!.Data!;
        Assert.Single(detail.Rows, r => r.ItemId == found);
        Assert.Equal(8m, await AvailableAsync(owner, found));
    }

    private Task<HttpClient> OwnerAsync() =>
        _factory.CreateSignedInClientAsync(TestDatabase.FirstAccountCode, TestDatabase.FirstAccountOwner, TestDatabase.Password);

    private async Task<HttpClient> NewShopperAsync()
    {
        var client = _factory.CreateClient();
        var email = $"buyer-{Guid.NewGuid():N}"[..22] + "@example.com";

        var response = await client.PostAsJsonAsync("/api/auth/register", new { accountCode = TestDatabase.FirstAccountCode, fullName = "Test Shopper", email, phone = "017" + Random.Shared.NextInt64(10_000_000, 99_999_999), password = "Shopper@123" });
        response.EnsureSuccessStatusCode();

        var session = (await response.Content.ReadFromJsonAsync<Envelope<SessionPayload>>(ApiFactory.Json))!.Data!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        return client;
    }

    private static Task<OrderRow> CheckoutAsync(HttpClient shopper) =>
        PostAsync<OrderRow>(shopper, "/api/orders/checkout", new
        {
            address = new { recipientName = "Test Shopper", phone = "01700000000", addressLine1 = "House 1", city = "Dhaka" },
            paymentMethod = "CashOnDelivery",
        });

    private static async Task<T> PostAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} -> {(int)response.StatusCode}: {text}");

        return System.Text.Json.JsonSerializer.Deserialize<Envelope<T>>(text, ApiFactory.Json)!.Data!;
    }

    private static async Task<T> PutAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PutAsJsonAsync(url, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{url} -> {(int)response.StatusCode}: {text}");

        return System.Text.Json.JsonSerializer.Deserialize<Envelope<T>>(text, ApiFactory.Json)!.Data!;
    }

    private static async Task<int> ItemIdAsync(HttpClient client, string code)
    {
        var page = await client.GetFromJsonAsync<Envelope<PagePayload<ItemRow>>>($"/api/items?search={code}", ApiFactory.Json);

        return page!.Data!.Items.Single(i => i.Code == code).ItemId;
    }

    private static async Task<decimal> AvailableAsync(HttpClient owner, int itemId)
    {
        var warehouseId = await DefaultWarehouseAsync(owner);
        var levels = (await owner.GetFromJsonAsync<Envelope<IReadOnlyList<StockRow>>>($"/api/stock/item/{itemId}", ApiFactory.Json))!.Data!;

        return levels.Where(l => l.WarehouseId == warehouseId && l.VariantId == 0).Select(l => l.AvailableQuantity).FirstOrDefault();
    }

    private static async Task<int> DefaultWarehouseAsync(HttpClient owner)
    {
        var warehouses = (await owner.GetFromJsonAsync<Envelope<PagePayload<WarehouseRow>>>("/api/warehouses?pageSize=100", ApiFactory.Json))!.Data!.Items;

        return warehouses.Single(w => w.WarehouseCode == "JSB-MAIN").WarehouseId;
    }

    // Its own item with its own stock, so the test does not depend on what the demo shelves have left.
    private static async Task<int> StockedItemAsync(HttpClient owner, decimal price, decimal quantity = 50m)
    {
        var itemId = await NewItemAsync(owner, price);
        var warehouseId = await DefaultWarehouseAsync(owner);
        await PostAsync<object>(owner, "/api/inventory/opening-stock", new { warehouseId, lines = new[] { new { itemId, variantId = 0, quantity, rate = price } } });

        return itemId;
    }

    private static async Task<int> NewItemAsync(HttpClient owner, decimal price)
    {
        var categories = (await owner.GetFromJsonAsync<Envelope<IReadOnlyList<CategoryRow>>>("/api/categories", ApiFactory.Json))!.Data!;
        var tag = $"{Guid.NewGuid():N}"[..12].ToUpperInvariant();

        var created = await owner.PostAsJsonAsync("/api/items", new
        {
            name = $"Test item {tag}",
            categoryId = categories.First(c => c.ParentCategoryId != 0).CategoryId,
            brandId = 0,
            unitId = 0,
            sellingPrice = price,
            mrp = price,
            isSellableOnline = true,
        });

        var text = await created.Content.ReadAsStringAsync();
        Assert.True(created.IsSuccessStatusCode, text);

        return System.Text.Json.JsonSerializer.Deserialize<Envelope<ItemDetailRow>>(text, ApiFactory.Json)!.Data!.Item.ItemId;
    }
}

public sealed record CartRow(int CartId, IReadOnlyList<CartLineRow> Items, IReadOnlyList<CartIssueRow> Issues, CartSummaryRow Summary, bool CanCheckout);

public sealed record CartLineRow(int CartItemId, int ItemId, decimal Quantity, decimal Rate, decimal LineAmount, decimal DiscountAmount, string? PromotionName, decimal LineTotal, decimal Available);

public sealed record CartIssueRow(int CartItemId, string Code, string Message);

public sealed record CartSummaryRow(decimal SubTotal, string? CouponCode, decimal CouponDiscount, string? CouponMessage, decimal DeliveryCharge, decimal Total, decimal Savings);

public sealed record OrderRow(int HeaderId, string OrderNo, string StatusName, decimal DiscountAmount, string? CouponCode, decimal TotalAmount, string PaymentStatusName, IReadOnlyList<HistoryRow> History, DeliveryRow? Delivery, PaymentRow? Payment);

public sealed record HistoryRow(string ToStatusName, DateTime At);

public sealed record DeliveryRow(int DeliveryId, string StatusName);

public sealed record PaymentRow(int PaymentId, string StatusName, decimal PaidAmount, decimal Amount);

public sealed record OrderDetailRow(int HeaderId, decimal DeliveryCharge, decimal TotalAmount, IReadOnlyList<OrderDetailLine> Rows, IReadOnlyList<HistoryDetailRow> History, PaymentRow? Payment);

public sealed record ChangeOrderRow(int HeaderId, int CustomerId, string StatusName, string PaymentStatusName, byte Channel, bool CanCancel, bool CanEdit, bool CanReopen, decimal DiscountAmount, decimal TotalAmount, IReadOnlyList<OrderDetailLine> Rows, IReadOnlyList<RequestRow> Requests, PaymentRow? Payment);

public sealed record CustomerIdRow(int CustomerId);

public sealed record RequestRow(int RequestId, string Name, decimal Quantity, string StatusName, decimal? Rate);

public sealed record OrderDetailLine(int RowId, int ItemId, decimal Quantity, decimal LineTotal);

public sealed record HistoryDetailRow(string ToStatusName, string? Remarks);

public sealed record OrderListRow(int HeaderId, string OrderNo, string StatusName, decimal TotalAmount);

public sealed record DueSummaryRow(int AwaitingConfirmation, int DueCount, decimal DueAmount);

public sealed record TrackingRow(string OrderNo, IReadOnlyList<TrackingStepRow> Steps);

public sealed record TrackingStepRow(string StatusName, bool Done, bool Current);

public sealed record InitiatedRow(int PaymentId, string Provider, string ProviderReference);

public sealed record StockRow(int WarehouseId, int ItemId, int VariantId, decimal AvailableQuantity);

public sealed record MovementRow(string TransactionTypeName, decimal Quantity, short Direction);

public sealed record InventoryRow(int HeaderId, string TransactionTypeName, int? CounterHeaderId);

public sealed record SupplierRow(int SupplierId, string Code);

public sealed record PurchaseRow(int HeaderId, string PurchaseNo, byte Status, decimal TotalAmount);

public sealed record SalesSummaryRow(int Orders, decimal Revenue);

public sealed record TopItemRow(int ItemId, string Name, decimal Quantity);

public sealed record PurchaseSummaryRow(int Purchases, decimal Amount);
