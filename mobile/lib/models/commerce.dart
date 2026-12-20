library;


double _d(dynamic v) => (v as num?)?.toDouble() ?? 0;

class CartLine {
  CartLine({
    required this.cartItemId,
    required this.itemId,
    required this.variantId,
    required this.name,
    required this.nameBn,
    required this.variantName,
    required this.variantNameBn,
    required this.imageUrl,
    required this.unitShortName,
    required this.unitShortNameBn,
    required this.quantity,
    required this.rate,
    required this.mrp,
    required this.priceChanged,
    required this.lineAmount,
    required this.discountAmount,
    required this.promotionName,
    required this.promotionNameBn,
    required this.lineTotal,
    required this.available,
    required this.isSellable,
  });

  final int cartItemId;
  final int itemId;
  final int variantId;
  final String name;
  final String? nameBn;
  final String? variantName;
  final String? variantNameBn;
  final String? imageUrl;
  final String? unitShortName;
  final String? unitShortNameBn;
  final double quantity;
  final double rate;
  final double mrp;
  final bool priceChanged;
  final double lineAmount;
  final double discountAmount;
  final String? promotionName;
  final String? promotionNameBn;
  final double lineTotal;
  final double available;
  final bool isSellable;

  bool get hasSaving => mrp > rate;

  factory CartLine.fromJson(Map<String, dynamic> j) => CartLine(
        cartItemId: j['cartItemId'] as int,
        itemId: j['itemId'] as int,
        variantId: j['variantId'] as int,
        name: j['name'] as String,
        nameBn: j['nameBn'] as String?,
        variantName: j['variantName'] as String?,
        variantNameBn: j['variantNameBn'] as String?,
        imageUrl: j['imageUrl'] as String?,
        unitShortName: j['unitShortName'] as String?,
        unitShortNameBn: j['unitShortNameBn'] as String?,
        quantity: _d(j['quantity']),
        rate: _d(j['rate']),
        mrp: _d(j['mrp']),
        priceChanged: j['priceChanged'] as bool? ?? false,
        lineAmount: _d(j['lineAmount']),
        discountAmount: _d(j['discountAmount']),
        promotionName: j['promotionName'] as String?,
        promotionNameBn: j['promotionNameBn'] as String?,
        lineTotal: _d(j['lineTotal']),
        available: _d(j['available']),
        isSellable: j['isSellable'] as bool? ?? true,
      );
}

class CartIssue {
  CartIssue({required this.cartItemId, required this.code, required this.message, required this.available});

  final int cartItemId;
  final String code;
  final String message;
  final double? available;

  bool get blocksCheckout => code != 'PriceChanged';

  factory CartIssue.fromJson(Map<String, dynamic> j) => CartIssue(
        cartItemId: j['cartItemId'] as int,
        code: j['code'] as String,
        message: j['message'] as String,
        available: (j['available'] as num?)?.toDouble(),
      );
}

class CartSummary {
  CartSummary({
    required this.itemCount,
    required this.subTotal,
    required this.lineDiscount,
    required this.couponCode,
    required this.couponDiscount,
    required this.couponMessage,
    required this.taxAmount,
    required this.deliveryCharge,
    required this.freeDeliveryAbove,
    required this.total,
    required this.savings,
  });

  const CartSummary.empty()
      : itemCount = 0,
        subTotal = 0,
        lineDiscount = 0,
        couponCode = null,
        couponDiscount = 0,
        couponMessage = null,
        taxAmount = 0,
        deliveryCharge = 0,
        freeDeliveryAbove = null,
        total = 0,
        savings = 0;

  final int itemCount;
  final double subTotal;
  final double lineDiscount;
  final String? couponCode;
  final double couponDiscount;
  final String? couponMessage;
  final double taxAmount;
  final double deliveryCharge;
  final double? freeDeliveryAbove;
  final double total;
  final double savings;

  double? get toFreeDelivery {
    final threshold = freeDeliveryAbove;
    if (threshold == null || deliveryCharge == 0) return null;
    final gap = threshold - (subTotal - couponDiscount);
    return gap > 0 ? gap : null;
  }

  factory CartSummary.fromJson(Map<String, dynamic> j) => CartSummary(
        itemCount: j['itemCount'] as int? ?? 0,
        subTotal: _d(j['subTotal']),
        lineDiscount: _d(j['lineDiscount']),
        couponCode: j['couponCode'] as String?,
        couponDiscount: _d(j['couponDiscount']),
        couponMessage: j['couponMessage'] as String?,
        taxAmount: _d(j['taxAmount']),
        deliveryCharge: _d(j['deliveryCharge']),
        freeDeliveryAbove: (j['freeDeliveryAbove'] as num?)?.toDouble(),
        total: _d(j['total']),
        savings: _d(j['savings']),
      );
}

class Cart {
  Cart({required this.cartId, required this.items, required this.issues, required this.summary, required this.canCheckout});

  const Cart.empty()
      : cartId = 0,
        items = const [],
        issues = const [],
        summary = const CartSummary.empty(),
        canCheckout = false;

  final int cartId;
  final List<CartLine> items;
  final List<CartIssue> issues;
  final CartSummary summary;
  final bool canCheckout;

  bool get isEmpty => items.isEmpty;

  double get units => items.fold(0, (sum, l) => sum + l.quantity);

  CartLine? lineFor(int itemId, int variantId) {
    for (final l in items) {
      if (l.itemId == itemId && l.variantId == variantId) return l;
    }
    return null;
  }

  List<CartIssue> issuesFor(int cartItemId) => issues.where((i) => i.cartItemId == cartItemId).toList();

  factory Cart.fromJson(Map<String, dynamic> j) => Cart(
        cartId: j['cartId'] as int,
        items: (j['items'] as List? ?? []).map((e) => CartLine.fromJson(e as Map<String, dynamic>)).toList(),
        issues: (j['issues'] as List? ?? []).map((e) => CartIssue.fromJson(e as Map<String, dynamic>)).toList(),
        summary: CartSummary.fromJson(j['summary'] as Map<String, dynamic>),
        canCheckout: j['canCheckout'] as bool? ?? false,
      );
}

class Customer {
  Customer({required this.customerId, required this.name, required this.email, required this.phone, required this.emailInvoices});

  final int customerId;
  final String name;
  final String? email;
  final String? phone;

  final bool emailInvoices;

  factory Customer.fromJson(Map<String, dynamic> j) => Customer(
        customerId: j['customerId'] as int,
        name: j['name'] as String,
        email: (j['email'] as String?)?.trim().isEmpty ?? true ? null : j['email'] as String,
        phone: j['phone'] as String?,
        emailInvoices: j['emailInvoices'] as bool? ?? false,
      );
}

class Address {
  Address({
    required this.addressId,
    required this.label,
    required this.recipientName,
    required this.phone,
    required this.addressLine1,
    required this.addressLine2,
    required this.area,
    required this.city,
    required this.postalCode,
    required this.isDefaultShipping,
  });

  final int addressId;
  final String label;
  final String recipientName;
  final String phone;
  final String addressLine1;
  final String? addressLine2;
  final String? area;
  final String city;
  final String? postalCode;
  final bool isDefaultShipping;

  String get oneLine => [addressLine1, if (addressLine2 != null && addressLine2!.isNotEmpty) addressLine2, if (area != null && area!.isNotEmpty) area, city].join(', ');

  factory Address.fromJson(Map<String, dynamic> j) => Address(
        addressId: j['addressId'] as int,
        label: j['label'] as String? ?? '',
        recipientName: j['recipientName'] as String? ?? '',
        phone: j['phone'] as String? ?? '',
        addressLine1: j['addressLine1'] as String? ?? '',
        addressLine2: j['addressLine2'] as String?,
        area: j['area'] as String?,
        city: j['city'] as String? ?? '',
        postalCode: j['postalCode'] as String?,
        isDefaultShipping: j['isDefaultShipping'] as bool? ?? false,
      );
}

class OrderLine {
  OrderLine({
    required this.rowId,
    required this.variantId,
    required this.itemId,
    required this.itemName,
    required this.itemNameBn,
    required this.variantName,
    required this.variantNameBn,
    required this.imageUrl,
    required this.quantity,
    required this.rate,
    required this.lineTotal,
  });

  final int rowId;
  final int variantId;
  final int itemId;
  final String itemName;
  final String? itemNameBn;
  final String? variantName;
  final String? variantNameBn;
  final String? imageUrl;
  final double quantity;
  final double rate;
  final double lineTotal;

  factory OrderLine.fromJson(Map<String, dynamic> j) => OrderLine(
        rowId: (j['rowId'] as num?)?.toInt() ?? 0,
        variantId: j['variantId'] as int? ?? 0,
        itemId: j['itemId'] as int,
        itemName: j['itemName'] as String,
        itemNameBn: j['itemNameBn'] as String?,
        variantName: j['variantName'] as String?,
        variantNameBn: j['variantNameBn'] as String?,
        imageUrl: j['imageUrl'] as String?,
        quantity: _d(j['quantity']),
        rate: _d(j['rate']),
        lineTotal: _d(j['lineTotal']),
      );
}

/// An item the customer asked for that the shop does not list; staff add it or say it is not available.
class OrderRequest {
  OrderRequest({required this.requestId, required this.name, required this.quantity, required this.status, required this.addedQuantity, required this.rate});

  final int requestId;
  final String name;
  final double quantity;

  /// 1 asked, 2 added to the order, 3 not available.
  final int status;
  final double? addedQuantity;
  final double? rate;

  bool get isAsked => status == 1;
  bool get isAdded => status == 2;

  factory OrderRequest.fromJson(Map<String, dynamic> j) => OrderRequest(
        requestId: j['requestId'] as int,
        name: j['name'] as String? ?? '',
        quantity: _d(j['quantity']),
        status: j['status'] as int? ?? 1,
        addedQuantity: (j['addedQuantity'] as num?)?.toDouble(),
        rate: (j['rate'] as num?)?.toDouble(),
      );
}

class StatusStep {
  StatusStep({required this.toStatus, required this.toStatusName, required this.at, required this.remarks});

  final int toStatus;
  final String toStatusName;
  final DateTime at;
  final String? remarks;

  factory StatusStep.fromJson(Map<String, dynamic> j) => StatusStep(
        toStatus: j['toStatus'] as int,
        toStatusName: j['toStatusName'] as String,
        at: DateTime.parse(j['at'] as String).toLocal(),
        remarks: j['remarks'] as String?,
      );
}

class Delivery {
  Delivery({required this.deliveryId, required this.status, required this.statusName, required this.riderName, required this.riderPhone, required this.expectedAt});

  final int deliveryId;
  final int status;
  final String statusName;
  final String? riderName;
  final String? riderPhone;
  final DateTime? expectedAt;

  factory Delivery.fromJson(Map<String, dynamic> j) => Delivery(
        deliveryId: j['deliveryId'] as int,
        status: j['status'] as int,
        statusName: j['statusName'] as String,
        riderName: j['riderName'] as String?,
        riderPhone: j['riderPhone'] as String?,
        expectedAt: j['expectedAt'] == null ? null : DateTime.parse(j['expectedAt'] as String).toLocal(),
      );
}

class Order {
  Order({
    this.raw = const {},
    required this.headerId,
    required this.orderNo,
    required this.orderDate,
    required this.status,
    required this.statusName,
    required this.branchName,
    required this.branchNameBn,
    required this.customerName,
    required this.customerPhone,
    required this.subTotal,
    required this.discountAmount,
    required this.couponCode,
    required this.taxAmount,
    required this.deliveryCharge,
    required this.totalAmount,
    required this.paymentMethod,
    required this.paymentStatus,
    required this.shippingName,
    required this.shippingPhone,
    required this.shippingAddress,
    required this.notes,
    required this.cancelReason,
    required this.canCancel,
    this.canEdit = false,
    this.canReopen = false,
    this.channel = 1,
    this.requests = const [],
    required this.rows,
    required this.history,
    required this.delivery,
    required this.paidAmount,
  });

  final int headerId;
  final String orderNo;
  final DateTime orderDate;
  final int status;
  final String statusName;
  final String branchName;
  final String? branchNameBn;
  final String customerName;
  final String? customerPhone;
  final double subTotal;
  final double discountAmount;
  final String? couponCode;
  final double taxAmount;
  final double deliveryCharge;
  final double totalAmount;
  final int paymentMethod;
  final int paymentStatus;
  final String shippingName;
  final String shippingPhone;
  final String shippingAddress;
  final String? notes;
  final String? cancelReason;
  final bool canCancel;

  /// The customer may still change the items (the shop has not accepted it yet).
  final bool canEdit;

  /// The customer cancelled it themselves and may bring it back.
  final bool canReopen;

  /// 1 ordered in the app, 2 sold at the counter.
  final int channel;

  /// Things the customer asked for that the shop does not list.
  final List<OrderRequest> requests;
  final List<OrderLine> rows;
  final List<StatusStep> history;
  final Delivery? delivery;

  final double paidAmount;

  double get dueAmount => (totalAmount - paidAmount).clamp(0, double.infinity);

  bool get isCashOnDelivery => paymentMethod == 1;
  bool get isPaid => paymentStatus == 2;
  bool get isPartlyPaid => paymentStatus == 6;
  bool get isReturned => status == OrderStatuses.returned;

  bool get isDue => isDelivered && isCashOnDelivery && dueAmount > 0 && (paymentStatus == 1 || paymentStatus == 6);

  bool get canReturn => status == OrderStatuses.shipped || status == OrderStatuses.outForDelivery || status == OrderStatuses.delivered;

  bool get isCancelled => status == 9;
  bool get isCounterSale => channel == 2;
  bool get hasOpenRequests => requests.any((r) => r.isAsked);
  bool get isDelivered => status == 7 || status == 8;

  bool get canAdjust => status == OrderStatuses.pending || status == OrderStatuses.confirmed || status == OrderStatuses.processing;

  /// The reply as received, so a write's answer can be kept as the cached detail.
  final Map<String, dynamic> raw;

  /// The same order as a list row - what a push carries and what the lists cache.
  Map<String, dynamic> get summary => {
        'headerId': headerId,
        'orderNo': orderNo,
        'orderDate': orderDate.toUtc().toIso8601String(),
        'status': status,
        'statusName': statusName,
        'customerName': customerName,
        'totalAmount': totalAmount,
        'itemCount': rows.length,
        'paymentMethod': paymentMethod,
        'paymentStatus': paymentStatus,
        'paidAmount': paidAmount,
        'firstImageUrl': rows.isEmpty ? null : rows.first.imageUrl,
      };

  factory Order.fromJson(Map<String, dynamic> j) {
    final shipping = j['shipping'] as Map<String, dynamic>? ?? {};
    final parts = [shipping['addressLine1'], shipping['addressLine2'], shipping['area'], shipping['city']]
        .whereType<String>()
        .where((s) => s.isNotEmpty)
        .toList();

    return Order(
      raw: j,
      headerId: j['headerId'] as int,
      orderNo: j['orderNo'] as String,
      orderDate: DateTime.parse(j['orderDate'] as String).toLocal(),
      status: j['status'] as int,
      statusName: j['statusName'] as String,
      branchName: j['branchName'] as String? ?? '',
      branchNameBn: j['branchNameBn'] as String?,
      customerName: j['customerName'] as String? ?? '',
      customerPhone: j['customerPhone'] as String?,
      subTotal: _d(j['subTotal']),
      discountAmount: _d(j['discountAmount']),
      couponCode: j['couponCode'] as String?,
      taxAmount: _d(j['taxAmount']),
      deliveryCharge: _d(j['deliveryCharge']),
      totalAmount: _d(j['totalAmount']),
      paymentMethod: j['paymentMethod'] as int,
      paymentStatus: j['paymentStatus'] as int,
      shippingName: shipping['name'] as String? ?? '',
      shippingPhone: shipping['phone'] as String? ?? '',
      shippingAddress: parts.join(', '),
      notes: j['notes'] as String?,
      cancelReason: j['cancelReason'] as String?,
      canCancel: j['canCancel'] as bool? ?? false,
      canEdit: j['canEdit'] as bool? ?? false,
      canReopen: j['canReopen'] as bool? ?? false,
      channel: j['channel'] as int? ?? 1,
      requests: (j['requests'] as List? ?? []).map((e) => OrderRequest.fromJson(e as Map<String, dynamic>)).toList(),
      rows: (j['rows'] as List? ?? []).map((e) => OrderLine.fromJson(e as Map<String, dynamic>)).toList(),
      history: (j['history'] as List? ?? []).map((e) => StatusStep.fromJson(e as Map<String, dynamic>)).toList(),
      delivery: j['delivery'] == null ? null : Delivery.fromJson(j['delivery'] as Map<String, dynamic>),
      paidAmount: _d((j['payment'] as Map<String, dynamic>?)?['paidAmount']),
    );
  }
}

class OrderSummary {
  OrderSummary({
    required this.headerId,
    required this.orderNo,
    required this.orderDate,
    required this.status,
    required this.statusName,
    required this.customerName,
    required this.totalAmount,
    required this.itemCount,
    required this.paymentMethod,
    required this.paymentStatus,
    required this.paidAmount,
    required this.firstImageUrl,
  });

  final int headerId;
  final String orderNo;
  final DateTime orderDate;
  final int status;
  final String statusName;
  final String customerName;
  final double totalAmount;
  final int itemCount;
  final int paymentMethod;
  final int paymentStatus;
  final double paidAmount;
  final String? firstImageUrl;

  bool get isPaid => paymentStatus == 2;

  double get dueAmount => (totalAmount - paidAmount).clamp(0, double.infinity);

  bool get isDue => (status == OrderStatuses.delivered || status == OrderStatuses.completed) && (paymentStatus == 1 || paymentStatus == 6) && dueAmount > 0;

  bool get isLive => status != OrderStatuses.delivered && status != OrderStatuses.completed && status != OrderStatuses.cancelled;

  factory OrderSummary.fromJson(Map<String, dynamic> j) => OrderSummary(
        headerId: j['headerId'] as int,
        orderNo: j['orderNo'] as String,
        orderDate: DateTime.parse(j['orderDate'] as String).toLocal(),
        status: j['status'] as int,
        statusName: j['statusName'] as String,
        customerName: j['customerName'] as String? ?? '',
        totalAmount: _d(j['totalAmount']),
        itemCount: j['itemCount'] as int? ?? 0,
        paymentMethod: j['paymentMethod'] as int? ?? 1,
        paymentStatus: j['paymentStatus'] as int? ?? 1,
        paidAmount: _d(j['paidAmount']),
        firstImageUrl: j['firstImageUrl'] as String?,
      );
}

class OrderStatuses {
  const OrderStatuses._();

  static const pending = 2;
  static const confirmed = 3;
  static const processing = 4;
  static const shipped = 5;
  static const outForDelivery = 6;
  static const delivered = 7;
  static const returned = 10;
  static const completed = 8;
  static const cancelled = 9;

  static const path = [pending, confirmed, processing, outForDelivery, delivered];

  static int? next(int status) => switch (status) {
        pending => confirmed,
        confirmed => processing,
        processing => outForDelivery,
        shipped => outForDelivery,
        outForDelivery => delivered,
        delivered => completed,
        _ => null,
      };

  static String name(int status) => switch (status) {
        pending => 'Pending',
        confirmed => 'Confirmed',
        processing => 'Processing',
        shipped => 'Shipped',
        outForDelivery => 'OutForDelivery',
        delivered => 'Delivered',
        completed => 'Completed',
        cancelled => 'Cancelled',
        10 => 'Returned',
        _ => 'Draft',
      };
}


class StockLevel {
  StockLevel({
    required this.warehouseId,
    required this.warehouseName,
    required this.warehouseNameBn,
    required this.itemId,
    required this.itemCode,
    required this.itemName,
    required this.itemNameBn,
    required this.variantId,
    required this.variantName,
    required this.variantNameBn,
    required this.unitShortName,
    required this.unitShortNameBn,
    required this.available,
    required this.reorderLevel,
  });

  final int warehouseId;
  final String warehouseName;
  final String? warehouseNameBn;
  final int itemId;
  final String itemCode;
  final String itemName;
  final String? itemNameBn;
  final int variantId;
  final String? variantName;
  final String? variantNameBn;
  final String? unitShortName;
  final String? unitShortNameBn;
  final double available;
  final double reorderLevel;

  bool get isLow => available <= reorderLevel;
  bool get isOut => available <= 0;

  factory StockLevel.fromJson(Map<String, dynamic> j) => StockLevel(
        warehouseId: j['warehouseId'] as int,
        warehouseName: j['warehouseName'] as String? ?? '',
        warehouseNameBn: j['warehouseNameBn'] as String?,
        itemId: j['itemId'] as int,
        itemCode: j['itemCode'] as String? ?? '',
        itemName: j['itemName'] as String? ?? '',
        itemNameBn: j['itemNameBn'] as String?,
        variantId: j['variantId'] as int? ?? 0,
        variantName: j['variantName'] as String?,
        variantNameBn: j['variantNameBn'] as String?,
        unitShortName: j['unitShortName'] as String?,
        unitShortNameBn: j['unitShortNameBn'] as String?,
        available: _d(j['availableQuantity']),
        reorderLevel: _d(j['reorderLevel']),
      );
}

class DaySummary {
  DaySummary({required this.today, required this.todayRevenue, required this.awaitingConfirmation, required this.outForDelivery, required this.dueCount, required this.dueAmount, required this.byStatus});

  final int today;
  final double todayRevenue;
  final int awaitingConfirmation;
  final int outForDelivery;
  final int dueCount;
  final double dueAmount;
  final Map<int, int> byStatus;

  factory DaySummary.fromJson(Map<String, dynamic> j) => DaySummary(
        today: j['today'] as int? ?? 0,
        todayRevenue: _d(j['todayRevenue']),
        awaitingConfirmation: j['awaitingConfirmation'] as int? ?? 0,
        outForDelivery: j['outForDelivery'] as int? ?? 0,
        dueCount: j['dueCount'] as int? ?? 0,
        dueAmount: _d(j['dueAmount']),
        byStatus: {for (final r in (j['byStatus'] as List? ?? [])) (r as Map<String, dynamic>)['status'] as int: r['count'] as int},
      );
}

class TopItem {
  TopItem({required this.itemId, required this.name, required this.nameBn, required this.imageUrl, required this.quantity, required this.revenue});

  final int itemId;
  final String name;
  final String? nameBn;
  final String? imageUrl;
  final double quantity;
  final double revenue;

  factory TopItem.fromJson(Map<String, dynamic> j) => TopItem(
        itemId: j['itemId'] as int,
        name: j['name'] as String,
        nameBn: j['nameBn'] as String?,
        imageUrl: j['imageUrl'] as String?,
        quantity: _d(j['quantity']),
        revenue: _d(j['revenue']),
      );
}

class SalesSummary {
  SalesSummary({required this.orders, required this.revenue, required this.cancelled, required this.averageOrder});

  final int orders;
  final double revenue;
  final int cancelled;
  final double averageOrder;

  factory SalesSummary.fromJson(Map<String, dynamic> j) => SalesSummary(
        orders: j['orders'] as int? ?? 0,
        revenue: _d(j['revenue']),
        cancelled: j['cancelledOrders'] as int? ?? 0,
        averageOrder: _d(j['averageOrder']),
      );
}

class OfferBanner {
  OfferBanner({required this.kind, required this.title, required this.titleBn, required this.subtitle, required this.subtitleBn, required this.code, this.endsAt});

  final String kind;
  final String title;
  final String? titleBn;
  final String subtitle;
  final String? subtitleBn;
  final String? code;
  final DateTime? endsAt;

  factory OfferBanner.fromJson(Map<String, dynamic> j) => OfferBanner(
        endsAt: j['endsAt'] == null ? null : DateTime.parse(j['endsAt'] as String).toLocal(),
        kind: j['kind'] as String? ?? '',
        title: j['title'] as String? ?? '',
        titleBn: j['titleBn'] as String?,
        subtitle: j['subtitle'] as String? ?? '',
        subtitleBn: j['subtitleBn'] as String?,
        code: j['code'] as String?,
      );
}
