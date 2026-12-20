import 'dart:typed_data';

import '../core/api_client.dart';
import '../core/api_exception.dart';
import '../models/admin.dart';
import '../models/branch.dart';
import '../models/catalog.dart';
import '../models/commerce.dart';
import '../models/item_check.dart';
import '../models/item_scan.dart';
import '../models/session.dart';


class AuthService {
  AuthService(this._api);

  final ApiClient _api;

  Future<AuthResult> signIn({
    required String accountCode,
    required String userNameOrEmail,
    required String password,
  }) async {
    final data = await _api.post('/api/auth/login', authenticated: false, body: {
      'accountCode': accountCode,
      'userNameOrEmail': userNameOrEmail,
      'password': password,
    });

    return AuthResult.fromJson(data as Map<String, dynamic>);
  }

  Future<AuthResult> register({
    required String accountCode,
    required String fullName,
    String? email,
    String? phone,
    required String password,
  }) async {
    final data = await _api.post('/api/auth/register', authenticated: false, body: {
      'accountCode': accountCode,
      'fullName': fullName,
      'email': ?email,
      'phone': ?phone,
      'password': password,
    });

    return AuthResult.fromJson(data as Map<String, dynamic>);
  }

  Future<AuthResult> google({required String accountCode, required String idToken}) async {
    final data = await _api.post('/api/auth/google', authenticated: false, body: {'accountCode': accountCode, 'idToken': idToken});
    return AuthResult.fromJson(data as Map<String, dynamic>);
  }

  Future<Session> setPhone(String phone) async => Session.fromJson(await _api.put('/api/auth/phone', body: {'phone': phone}) as Map<String, dynamic>);

  Future<Verification> sendCode() async => Verification.fromJson(await _api.post('/api/auth/send-code') as Map<String, dynamic>);

  Future<void> verifyCode(String code) => _api.post('/api/auth/verify-code', body: {'code': code});

  ApiRequest<Session> meRequest() => ApiRequest('/api/auth/me', parse: (raw) => Session.fromJson(raw as Map<String, dynamic>));

  Future<Session> me() => _api.fetch(meRequest());

  Future<AuthResult> switchBranch(int branchId) async {
    final data = await _api.post('/api/auth/switch-branch', body: {'branchId': branchId});
    return AuthResult.fromJson(data as Map<String, dynamic>);
  }

  Future<void> signOut(String refreshToken) =>
      _api.post('/api/auth/logout', body: {'refreshToken': refreshToken});

  Future<void> changePassword({required String currentPassword, required String newPassword}) =>
      _api.post('/api/auth/change-password', body: {
        'currentPassword': currentPassword,
        'newPassword': newPassword,
      });
}

class AuthResult {
  AuthResult({required this.accessToken, required this.refreshToken, required this.session, this.verification, this.raw = const {}});

  final String accessToken;
  final String refreshToken;
  final Session session;

  final Verification? verification;

  /// The reply as received - it is also what /api/auth/me returns, so it seeds that cache entry.
  final Map<String, dynamic> raw;

  factory AuthResult.fromJson(Map<String, dynamic> json) => AuthResult(
        raw: json,
        accessToken: json['accessToken'] as String,
        refreshToken: json['refreshToken'] as String,
        session: Session.fromJson(json),
        verification: json['verification'] is Map<String, dynamic> ? Verification.fromJson(json['verification'] as Map<String, dynamic>) : null,
      );
}

class Verification {
  Verification({required this.channel, required this.target, required this.devCode});

  final String channel;
  final String target;

  final String? devCode;

  factory Verification.fromJson(Map<String, dynamic> json) => Verification(
        channel: json['channel'] as String,
        target: json['target'] as String,
        devCode: json['devCode'] as String?,
      );
}

class StorefrontService {
  StorefrontService(this._api);

  final ApiClient _api;

  ApiRequest<ShopInfo> shopRequest() => ApiRequest('/api/shop', parse: (raw) => ShopInfo.fromJson(raw as Map<String, dynamic>));

  Future<ShopInfo> shop() => _api.fetch(shopRequest());

  Future<Paged<TeamMember>> team() async =>
      Paged.fromJson(await _api.get('/api/users', query: {'pageSize': 100}) as Map<String, dynamic>, TeamMember.fromJson);

  Future<List<RoleOption>> roles() async {
    final data = await _api.get('/api/roles', query: {'pageSize': 100});
    final items = data is Map<String, dynamic> ? data['items'] as List? ?? const [] : data as List;
    return items.map((e) => RoleOption.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<TeamMember> addMember({
    required String userName,
    required String fullName,
    String? email,
    String? phone,
    required String password,
    required int homeBranchId,
    required int roleId,
  }) async {
    final created = TeamMember.fromJson(await _api.post('/api/users', body: {
      'userName': userName,
      'fullName': fullName,
      'email': ?email,
      'phone': ?phone,
      'password': password,
      'homeBranchId': homeBranchId,
    }) as Map<String, dynamic>);

    await _api.put('/api/users/${created.userId}/roles', body: {'roleIds': [roleId]});

    return created;
  }

  Future<void> setActive(TeamMember member, bool active) => _api.put('/api/users/${member.userId}', body: {
        'userName': member.userName,
        'email': ?member.email,
        'phone': ?member.phone,
        'fullName': member.fullName,
        'homeBranchId': member.homeBranchId,
        'isActive': active,
      });
}

class BranchService {
  BranchService(this._api);

  final ApiClient _api;

  Future<Paged<Branch>> list({String? search}) async {
    final data = await _api.get('/api/branches', query: {
      'pageSize': 100,
      if (search != null && search.isNotEmpty) 'search': search,
    });

    return Paged.fromJson(data as Map<String, dynamic>, Branch.fromJson);
  }

  /// Puts the shop on the map; both null takes it off.
  Future<void> setLocation(int branchId, {required double? latitude, required double? longitude}) =>
      _api.put('/api/branches/$branchId/location', body: {'latitude': latitude, 'longitude': longitude});
}

class WarehouseService {
  WarehouseService(this._api);

  final ApiClient _api;

  Future<Paged<Warehouse>> list({int? branchId}) async {
    final data = await _api.get('/api/warehouses', query: {
      'pageSize': 100,
      'branchId': ?branchId,
    });

    return Paged.fromJson(data as Map<String, dynamic>, Warehouse.fromJson);
  }
}

class CatalogService {
  CatalogService(this._api);

  final ApiClient _api;

  /// The shelf: only what is switched on, for shoppers and staff alike (staff manage the rest in Setup).
  ApiRequest<Paged<Product>> itemsRequest({
    int? categoryId,
    Set<int> categoryIds = const {},
    Set<int> brandIds = const {},
    String? search,
    int pageNumber = 1,
    bool onSale = false,
    int pageSize = 30,
  }) =>
      ApiRequest('/api/items', query: {
        'pageNumber': pageNumber,
        'pageSize': pageSize,
        'isActive': true,
        // Everything priced below its MRP, biggest saving first - checked across the whole shop.
        if (onSale) 'onSale': true,
        if (onSale) 'sortBy': 'discount',
        'categoryId': ?categoryId,
        if (categoryIds.isNotEmpty) 'categoryIds': categoryIds.toList(),
        if (brandIds.isNotEmpty) 'brandIds': brandIds.toList(),
        if (search != null && search.isNotEmpty) 'search': search,
      }, parse: (raw) => Paged.fromJson(raw as Map<String, dynamic>, Product.fromJson));

  Future<Paged<Product>> items({
    int? categoryId,
    Set<int> categoryIds = const {},
    Set<int> brandIds = const {},
    String? search,
    int pageNumber = 1,
    bool onSale = false,
    int pageSize = 30,
  }) =>
      _api.fetch(itemsRequest(categoryId: categoryId, categoryIds: categoryIds, brandIds: brandIds, search: search, pageNumber: pageNumber, onSale: onSale, pageSize: pageSize));

  ApiRequest<List<Brand>> brandsRequest() =>
      ApiRequest('/api/brands', query: {'activeOnly': true}, parse: (raw) => (raw as List).map((e) => Brand.fromJson(e as Map<String, dynamic>)).toList());

  Future<List<Brand>> brands() => _api.fetch(brandsRequest());

  ApiRequest<ProductDetail> detailRequest(int itemId) => ApiRequest('/api/items/$itemId', parse: (raw) => ProductDetail.fromJson(raw as Map<String, dynamic>));

  Future<ProductDetail> detail(int itemId) => _api.fetch(detailRequest(itemId));

  ApiRequest<List<Category>> categoriesRequest() =>
      ApiRequest('/api/categories', query: {'activeOnly': true}, parse: (raw) => (raw as List).map((e) => Category.fromJson(e as Map<String, dynamic>)).toList());

  Future<List<Category>> categories() => _api.fetch(categoriesRequest());
}

class CartService {
  CartService(this._api);

  final ApiClient _api;

  Future<Cart> get() async => Cart.fromJson(await _api.get('/api/cart') as Map<String, dynamic>);

  Future<Cart> add({required int itemId, int variantId = 0, double quantity = 1}) async => Cart.fromJson(
        await _api.post('/api/cart/items', body: {'itemId': itemId, 'variantId': variantId, 'quantity': quantity}) as Map<String, dynamic>,
      );

  Future<Cart> setQuantity(int cartItemId, double quantity) async => Cart.fromJson(
        await _api.put('/api/cart/items/$cartItemId', body: {'quantity': quantity}) as Map<String, dynamic>,
      );

  Future<Cart> remove(int cartItemId) async => Cart.fromJson(await _api.delete('/api/cart/items/$cartItemId') as Map<String, dynamic>);

  Future<Cart> clear() async => Cart.fromJson(await _api.delete('/api/cart') as Map<String, dynamic>);

  Future<Cart> applyCoupon(String? code) async =>
      Cart.fromJson(await _api.post('/api/cart/coupon', body: {'code': code}) as Map<String, dynamic>);

  Future<Cart> quote(List<Map<String, dynamic>> lines, {String? couponCode}) async =>
      Cart.fromJson(await _api.post('/api/cart/quote', body: {'lines': lines, 'couponCode': ?couponCode}) as Map<String, dynamic>);

  Future<Cart> merge(List<Map<String, dynamic>> lines) async =>
      Cart.fromJson(await _api.post('/api/cart/merge', body: {'lines': lines}) as Map<String, dynamic>);
}

class OfferService {
  OfferService(this._api);

  final ApiClient _api;

  ApiRequest<List<OfferBanner>> bannersRequest() =>
      ApiRequest('/api/offers', parse: (raw) => (raw as List).map((e) => OfferBanner.fromJson(e as Map<String, dynamic>)).toList());

  Future<List<OfferBanner>> banners() => _api.fetch(bannersRequest());
}

class CustomerService {
  CustomerService(this._api);

  final ApiClient _api;

  ApiRequest<Customer> meRequest() => ApiRequest('/api/customers/me', parse: (raw) => Customer.fromJson(raw as Map<String, dynamic>));

  Future<Customer> me() => _api.fetch(meRequest());

  Future<Customer> setEmailInvoices(bool enabled) async =>
      Customer.fromJson(await _api.put('/api/customers/me/invoice-email', body: {'enabled': enabled}) as Map<String, dynamic>);

  ApiRequest<List<Address>> addressesRequest() =>
      ApiRequest('/api/customers/me/addresses', parse: (raw) => (raw as List).map((e) => Address.fromJson(e as Map<String, dynamic>)).toList());

  Future<List<Address>> addresses() => _api.fetch(addressesRequest());

  Future<Address> saveAddress(Map<String, dynamic> body, {int? addressId}) async {
    final data = addressId == null
        ? await _api.post('/api/customers/me/addresses', body: body)
        : await _api.put('/api/customers/me/addresses/$addressId', body: body);

    return Address.fromJson(data as Map<String, dynamic>);
  }

  Future<void> deleteAddress(int addressId) => _api.delete('/api/customers/me/addresses/$addressId');
}

class OrderService {
  OrderService(this._api);

  final ApiClient _api;

  Future<Order> checkout({int? addressId, Map<String, dynamic>? address, required String paymentMethod, String? notes, List<Map<String, dynamic>> requests = const [], bool acknowledgePriceChanges = false, String? clientOrderId}) async {
    final data = await _api.post('/api/orders/checkout', body: {
      'addressId': ?addressId,
      'address': ?address,
      'paymentMethod': paymentMethod,
      'notes': ?notes,
      if (requests.isNotEmpty) 'requests': requests,
      'acknowledgePriceChanges': acknowledgePriceChanges,
      'clientOrderId': ?clientOrderId,
    });

    return Order.fromJson(data as Map<String, dynamic>);
  }

  ApiRequest<Paged<OrderSummary>> mineRequest({int pageNumber = 1}) => ApiRequest('/api/orders/mine',
      query: {'pageNumber': pageNumber, 'pageSize': 30}, parse: (raw) => Paged.fromJson(raw as Map<String, dynamic>, OrderSummary.fromJson));

  Future<Paged<OrderSummary>> mine({int pageNumber = 1}) => _api.fetch(mineRequest(pageNumber: pageNumber));

  ApiRequest<Paged<OrderSummary>> allRequest({int? status, bool due = false, String? search, int pageNumber = 1}) => ApiRequest('/api/orders', query: {
        'pageNumber': pageNumber,
        'pageSize': 30,
        'status': ?status,
        if (due) 'due': true,
        if (search != null && search.isNotEmpty) 'search': search,
      }, parse: (raw) => Paged.fromJson(raw as Map<String, dynamic>, OrderSummary.fromJson));

  Future<Paged<OrderSummary>> all({int? status, bool due = false, String? search, int pageNumber = 1}) =>
      _api.fetch(allRequest(status: status, due: due, search: search, pageNumber: pageNumber));

  ApiRequest<Order> getRequest(int headerId) => ApiRequest('/api/orders/$headerId', parse: (raw) => Order.fromJson(raw as Map<String, dynamic>));

  Future<Order> get(int headerId) => _api.fetch(getRequest(headerId));

  Future<Uint8List> invoice(int headerId) => _api.getBytes('/api/orders/$headerId/invoice');

  Future<Order> cancelMine(int headerId, {String? reason}) async =>
      Order.fromJson(await _api.post('/api/orders/$headerId/cancel-mine', body: {'reason': ?reason}) as Map<String, dynamic>);

  Future<Order> updateStatus(int headerId, String status, {String? remarks, double? amountPaid}) async =>
      Order.fromJson(await _api.put('/api/orders/$headerId/status', body: {
        'status': status,
        'remarks': ?remarks,
        'cashCollected': amountPaid == null || amountPaid > 0,
        'amountPaid': ?amountPaid,
      }) as Map<String, dynamic>);

  Future<void> recordCash(int headerId, {double? amount}) => _api.post('/api/payments/order/$headerId/confirm-cash', body: {'amount': ?amount});

  Future<Order> returnItems(int headerId, List<Map<String, dynamic>> lines, {String? reason}) async =>
      Order.fromJson(await _api.post('/api/orders/$headerId/returns', body: {'lines': lines, 'reason': ?reason}) as Map<String, dynamic>);

  Future<Order> adjust(int headerId, List<Map<String, dynamic>> lines, {String? reason}) async =>
      Order.fromJson(await _api.put('/api/orders/$headerId/lines', body: {'lines': lines, 'reason': ?reason}) as Map<String, dynamic>);

  Future<Order> cancel(int headerId, {String? reason}) async =>
      Order.fromJson(await _api.post('/api/orders/$headerId/cancel', body: {'reason': ?reason}) as Map<String, dynamic>);

  /// The customer's own change before the shop accepts: the full list they want now.
  Future<Order> editMine(int headerId, List<Map<String, dynamic>> lines, {String? notes, List<Map<String, dynamic>> requests = const []}) async =>
      Order.fromJson(await _api.put('/api/orders/$headerId/mine', body: {
        'lines': lines,
        'notes': ?notes,
        if (requests.isNotEmpty) 'requests': requests,
      }) as Map<String, dynamic>);

  Future<Order> reopen(int headerId) async => Order.fromJson(await _api.post('/api/orders/$headerId/reopen') as Map<String, dynamic>);

  /// Staff answer a customer's request: add it (an item, quantity and price) or say it is not available.
  Future<Order> resolveRequest(int headerId, int requestId, {bool available = true, int? itemId, int variantId = 0, double? quantity, double? rate}) async =>
      Order.fromJson(await _api.post('/api/orders/$headerId/requests/$requestId', body: {
        'available': available,
        'itemId': ?itemId,
        'variantId': variantId,
        'quantity': ?quantity,
        'rate': ?rate,
      }) as Map<String, dynamic>);

  Future<Order> counterSale({int? customerId, String? name, String? phone, required List<Map<String, dynamic>> lines, double discount = 0, String? notes, required String clientSaleId}) async =>
      Order.fromJson(await _api.post('/api/orders/counter-sale', body: {
        'customerId': ?customerId,
        'name': ?name,
        'phone': ?phone,
        'lines': lines,
        'discount': discount,
        'notes': ?notes,
        'clientSaleId': clientSaleId,
      }) as Map<String, dynamic>);

  /// Registered customers by mobile number, name or code (staff).
  Future<List<Customer>> findCustomers(String search) async {
    final raw = await _api.get('/api/customers', query: {'search': search, 'pageSize': 8}) as Map<String, dynamic>;
    return (raw['items'] as List? ?? []).map((e) => Customer.fromJson(e as Map<String, dynamic>)).toList();
  }
}

class ShopService {
  ShopService(this._api);

  final ApiClient _api;

  ApiRequest<Paged<StockLevel>> stockRequest({bool lowOnly = false, String? search, int? warehouseId}) => ApiRequest(lowOnly ? '/api/stock/low' : '/api/stock', query: {
        'pageSize': 100,
        'warehouseId': ?warehouseId,
        if (search != null && search.isNotEmpty) 'search': search,
      }, parse: (raw) => Paged.fromJson(raw as Map<String, dynamic>, StockLevel.fromJson));

  Future<Paged<StockLevel>> stock({bool lowOnly = false, String? search, int? warehouseId}) =>
      _api.fetch(stockRequest(lowOnly: lowOnly, search: search, warehouseId: warehouseId));

  Future<void> adjust({required int warehouseId, required int itemId, required int variantId, required double quantity, required bool increase, required String reason}) =>
      _api.post('/api/inventory/adjustment', body: {
        'warehouseId': warehouseId,
        'isIncrease': increase,
        'reason': reason,
        'lines': [
          {'itemId': itemId, 'variantId': variantId, 'quantity': quantity}
        ],
      });

  Future<DaySummary> daySummary() async => DaySummary.fromJson(await _api.get('/api/reports/order-summary') as Map<String, dynamic>);

  Future<SalesSummary> salesSummary() async => SalesSummary.fromJson(await _api.get('/api/reports/sales-summary') as Map<String, dynamic>);

  Future<List<TopItem>> topItems() async {
    final data = await _api.get('/api/reports/top-items', query: {'take': 5});
    return (data as List).map((e) => TopItem.fromJson(e as Map<String, dynamic>)).toList();
  }
}

class AdminService {
  AdminService(this._api);

  final ApiClient _api;


  Future<List<Category>> categories() async {
    final data = await _api.get('/api/categories', query: {'activeOnly': false});
    return (data as List).map((e) => Category.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Category> saveCategory({int? categoryId, required String name, String? nameBn, int parentId = 0, String? imageUrl, bool isActive = true}) async {
    final body = {'parentCategoryId': parentId, 'name': name, 'nameBn': nameBn, 'imageUrl': imageUrl, 'isActive': isActive};
    final data = categoryId == null ? await _api.post('/api/categories', body: body) : await _api.put('/api/categories/$categoryId', body: body);
    return Category.fromJson(data as Map<String, dynamic>);
  }

  Future<Category> setCategoryActive(int categoryId, bool isActive) async {
    final data = await _api.put('/api/categories/$categoryId/active', body: {'isActive': isActive});
    return Category.fromJson(data as Map<String, dynamic>);
  }

  Future<List<Brand>> brands() async {
    final data = await _api.get('/api/brands', query: {'activeOnly': false});
    return (data as List).map((e) => Brand.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Brand> saveBrand({int? brandId, required String name, String? nameBn, bool isActive = true}) async {
    final body = {'name': name, 'nameBn': (nameBn ?? '').isEmpty ? null : nameBn, 'isActive': isActive};
    final data = brandId == null ? await _api.post('/api/brands', body: body) : await _api.put('/api/brands/$brandId', body: body);
    return Brand.fromJson(data as Map<String, dynamic>);
  }

  Future<String?> suggestName(String text, {required String to}) async {
    final data = await _api.get('/api/translate', query: {'text': text, 'to': to});
    return (data as Map<String, dynamic>)['suggestion'] as String?;
  }

  Future<List<Unit>> units() async {
    final data = await _api.get('/api/units', query: {'activeOnly': false});
    return (data as List).map((e) => Unit.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<Unit> saveUnit({int? unitId, required String name, required String shortName, String? nameBn, String? shortNameBn, int decimalPlaces = 0}) async {
    final body = {'name': name, 'shortName': shortName, 'nameBn': (nameBn ?? '').isEmpty ? null : nameBn, 'shortNameBn': shortNameBn, 'decimalPlaces': decimalPlaces, 'isActive': true};
    final data = unitId == null ? await _api.post('/api/units', body: body) : await _api.put('/api/units/$unitId', body: body);
    return Unit.fromJson(data as Map<String, dynamic>);
  }


  Future<Paged<Product>> items({String? search, int pageNumber = 1, int pageSize = 50, bool? isActive, bool? hasBarcode}) async {
    final data = await _api.get('/api/items', query: {
      'pageNumber': pageNumber,
      'pageSize': pageSize,
      'sortBy': 'name',
      'isActive': ?isActive,
      'hasBarcode': ?hasBarcode,
      if (search != null && search.isNotEmpty) 'search': search,
    });
    return Paged.fromJson(data as Map<String, dynamic>, Product.fromJson);
  }

  /// How many items the shop holds, how many are switched on and how many carry a barcode; one row is
  /// fetched of each (together), the answer is the count that comes back with it.
  Future<({int total, int active, int withBarcode})> itemCounts() async {
    final pages = await Future.wait([items(pageSize: 1), items(pageSize: 1, isActive: true), items(pageSize: 1, hasBarcode: true)]);
    return (total: pages[0].totalCount, active: pages[1].totalCount, withBarcode: pages[2].totalCount);
  }

  Future<AdminItem> item(int itemId) async => AdminItem.fromJson(await _api.get('/api/items/$itemId') as Map<String, dynamic>);

  Future<void> setItemActive(int itemId, bool isActive) => _api.put('/api/items/$itemId/active', body: {'isActive': isActive});

  Future<void> setItemBarcode(int itemId, String? barcode) => _api.put('/api/items/$itemId/barcode', body: {'barcode': barcode});

  /// The scan engine: ours, like one of ours, known to the reference list, or new. Null when this server
  /// has no scan engine yet, so the caller falls back to the plain barcode lookup.
  Future<ItemScan?> scanItem(String code) async {
    try {
      return ItemScan.fromJson(await _api.get('/api/items/scan/${Uri.encodeComponent(code)}') as Map<String, dynamic>);
    } on ApiException catch (error) {
      if (error.statusCode == 404) return null;
      rethrow;
    }
  }

  /// Every source's word on an item as staff are about to save it (or as it is saved): the reference list,
  /// other Dokan shops, the free product databases. Null when this server cannot check yet.
  Future<ItemCheck?> checkItem({int? itemId, required String barcode, String? name, int? brandId, String? imageUrl}) async {
    try {
      final data = await _api.post('/api/items/check', body: {
        'itemId': itemId,
        'barcode': barcode,
        'name': name,
        'brandId': brandId,
        'imageUrl': imageUrl,
      });
      return ItemCheck.fromJson(data as Map<String, dynamic>);
    } on ApiException catch (error) {
      if (error.statusCode == 404) return null;
      rethrow;
    }
  }

  /// "Use this picture": the server copies a product database's picture of the pack into the shop's own store.
  Future<String> useSourcePicture(String url, {String? name}) async {
    final data = await _api.post('/api/items/check/picture', body: {'url': url, 'name': name}) as Map<String, dynamic>;
    return data['url'] as String;
  }

  Future<Product?> byBarcode(String barcode) async {
    try {
      return Product.fromJson(await _api.get('/api/items/barcode/$barcode') as Map<String, dynamic>);
    } on ApiException catch (error) {
      if (error.statusCode == 404) return null;
      rethrow;
    }
  }

  Future<AdminItem> createItem(Map<String, dynamic> body) async => AdminItem.fromJson(await _api.post('/api/items', body: body) as Map<String, dynamic>);

  Future<AdminItem> updateItem(int itemId, Map<String, dynamic> body) async => AdminItem.fromJson(await _api.put('/api/items/$itemId', body: body) as Map<String, dynamic>);

  Future<List<PriceChange>> priceHistory(int itemId) async {
    final data = await _api.get('/api/items/$itemId/price-history');
    return (data as List).map((e) => PriceChange.fromJson(e as Map<String, dynamic>)).toList();
  }


  Future<void> openingStock({required int warehouseId, required List<Map<String, dynamic>> lines, String? remarks}) =>
      _api.post('/api/inventory/opening-stock', body: {'warehouseId': warehouseId, 'remarks': ?remarks, 'lines': lines});


  Future<Uint8List> template(String kind) => _api.getBytes('/api/imports/$kind/template');

  Future<ImportOutcome> upload(String kind, Uint8List bytes, String fileName) async =>
      ImportOutcome.fromJson(await _api.postFile('/api/imports/$kind', bytes: bytes, fileName: fileName) as Map<String, dynamic>);

  /// A photo from the phone. The API stores it (sized for a phone) and answers with the address to show it from.
  Future<String> uploadImage(Uint8List bytes, String fileName, {String folder = 'items', String? name}) async {
    final query = name == null || name.isEmpty ? '' : '&name=${Uri.encodeQueryComponent(name)}';
    final data = await _api.postFile('/api/uploads/images?folder=$folder$query', bytes: bytes, fileName: fileName) as Map<String, dynamic>;
    return data['url'] as String;
  }
}
