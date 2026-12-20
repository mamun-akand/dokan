import 'dart:convert';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_client.dart';
import '../core/api_exception.dart';
import '../core/read_cache.dart';
import '../core/token_store.dart';
import '../models/admin.dart';
import '../models/branch.dart';
import '../models/catalog.dart';
import '../models/commerce.dart';
import '../models/session.dart';
import '../services/api_services.dart';
import 'cache_first.dart';
import 'push.dart';

final tokenStoreProvider = Provider<TokenStore>((ref) => throw UnimplementedError());

final readCacheProvider = Provider<ReadCache?>((ref) => null);

final apiClientProvider = Provider<ApiClient>((ref) => ApiClient(ref.watch(tokenStoreProvider), cache: ref.watch(readCacheProvider)));

final authServiceProvider = Provider<AuthService>((ref) => AuthService(ref.watch(apiClientProvider)));

final storefrontServiceProvider = Provider<StorefrontService>((ref) => StorefrontService(ref.watch(apiClientProvider)));

final branchServiceProvider = Provider<BranchService>((ref) => BranchService(ref.watch(apiClientProvider)));

final warehouseServiceProvider =
    Provider<WarehouseService>((ref) => WarehouseService(ref.watch(apiClientProvider)));

enum AuthStatus { checking, noShop, guest, signedIn }

class AuthState {
  const AuthState({required this.status, this.session, this.shop, this.error, this.busy = false});

  const AuthState.checking() : this(status: AuthStatus.checking);

  final AuthStatus status;
  final Session? session;

  final ShopInfo? shop;

  final ApiException? error;
  final bool busy;

  bool get isSignedIn => status == AuthStatus.signedIn && session != null;

  bool get isGuest => status == AuthStatus.guest;

  AuthState copyWith({ApiException? error, bool clearError = false, bool? busy}) => AuthState(
        status: status,
        session: session,
        shop: shop,
        error: clearError ? null : (error ?? this.error),
        busy: busy ?? this.busy,
      );
}

class AuthController extends Notifier<AuthState> {
  @override
  AuthState build() => const AuthState.checking();

  AuthService get _auth => ref.read(authServiceProvider);

  StorefrontService get _storefront => ref.read(storefrontServiceProvider);

  TokenStore get _tokens => ref.read(tokenStoreProvider);

  String? get shopCode {
    final fromLink = Uri.base.queryParameters['shop']?.trim();
    if (fromLink != null && fromLink.isNotEmpty) return fromLink.toUpperCase();

    final saved = _tokens.lastShopCode;
    if (saved != null && saved.isNotEmpty) return saved;

    return builtInShopCode.isEmpty ? null : builtInShopCode;
  }

  Future<void> restore() async {
    final code = shopCode;

    if (code == null) {
      state = const AuthState(status: AuthStatus.noShop);
      return;
    }

    if (_tokens.lastShopCode != code) await _tokens.saveShopCode(code);

    final api = ref.read(apiClientProvider);

    if (_tokens.hasSession) {
      final request = _auth.meRequest();
      final cached = api.cache?.peek(api.cacheKey(request.path, request.query));
      if (cached != null) {
        // Trusted until the server says otherwise: the shop is on screen at once.
        state = AuthState(status: AuthStatus.signedIn, session: request.parse(cached.raw));
        _refreshSession();
        return;
      }
      try {
        final session = await liveWithWake(ref.read(serverStateProvider.notifier), _auth.me);
        await _tokens.saveActiveBranch(session.activeBranchId);
        await _tokens.saveUserId(session.user.userId);
        state = AuthState(status: AuthStatus.signedIn, session: session);
        return;
      } on ApiException catch (error) {
        // Only the server saying "this session is over" signs out. A waking server, no signal, or
        // "too many requests" keeps the session: the next launch or pull to refresh tries again.
        if (!error.isUnauthorized) {
          state = AuthState(status: AuthStatus.guest, error: error);
          return;
        }
        await _tokens.clear();
      }
    }

    await _openShop(code);
  }

  /// Behind a cached sign-in: confirm it with the server, and only a real "no" signs the user out.
  /// Re-reads the signed-in session, e.g. after a branch moved on the map.
  Future<void> reloadSession() => _refreshSession();

  Future<void> _refreshSession() async {
    try {
      final session = await _auth.me();
      await _tokens.saveActiveBranch(session.activeBranchId);
      await _tokens.saveUserId(session.user.userId);
      if (state.status == AuthStatus.signedIn) state = AuthState(status: AuthStatus.signedIn, session: session);
      ref.read(serverStateProvider.notifier).set(ServerState.ok);
    } on ApiException catch (error) {
      if (error.kind != ApiErrorKind.server) {
        ref.read(serverStateProvider.notifier).set(ServerState.offline);
        return;
      }
      if (error.isUnauthorized) {
        await ref.read(apiClientProvider).cache?.remove(ref.read(apiClientProvider).cacheScope);
        await _tokens.clear();
        await _openShop(shopCode ?? '');
      }
    }
  }

  Future<bool> enterShop(String code) async {
    final trimmed = code.trim().toUpperCase();
    state = const AuthState(status: AuthStatus.noShop, busy: true);

    await _tokens.saveShopCode(trimmed);
    ref.invalidate(apiClientProvider);
    await _openShop(trimmed);

    if (state.status == AuthStatus.guest && state.shop != null) return true;

    final error = state.error;
    await _tokens.saveShopCode('');
    state = AuthState(status: AuthStatus.noShop, error: error);
    return false;
  }

  Future<void> _openShop(String code) async {
    final api = ref.read(apiClientProvider);
    final request = _storefront.shopRequest();
    final cached = api.cache?.peek(api.cacheKey(request.path, request.query));
    if (cached != null) {
      state = AuthState(status: AuthStatus.guest, shop: request.parse(cached.raw));
      _refreshShop();
      return;
    }
    try {
      final shop = await liveWithWake(ref.read(serverStateProvider.notifier), _storefront.shop);
      state = AuthState(status: AuthStatus.guest, shop: shop);
    } on ApiException catch (error) {
      state = AuthState(status: AuthStatus.guest, error: error);
    }
  }

  Future<void> _refreshShop() async {
    try {
      final shop = await _storefront.shop();
      if (state.status == AuthStatus.guest) state = AuthState(status: AuthStatus.guest, shop: shop);
      ref.read(serverStateProvider.notifier).set(ServerState.ok);
    } on ApiException catch (error) {
      if (error.kind != ApiErrorKind.server) ref.read(serverStateProvider.notifier).set(ServerState.offline);
    }
  }

  Future<bool> signIn({required String userNameOrEmail, required String password}) => _establish(() => _auth.signIn(
        accountCode: shopCode ?? '',
        userNameOrEmail: userNameOrEmail.trim(),
        password: password,
      ));

  Future<AuthResult?> register({required String fullName, String? email, String? phone, required String password}) async {
    AuthResult? result;

    final ok = await _establish(() async => result = await _auth.register(
          accountCode: shopCode ?? '',
          fullName: fullName.trim(),
          email: email,
          phone: phone,
          password: password,
        ));

    return ok ? result : null;
  }

  Future<bool> signInWithGoogle(String idToken) => _establish(() => _auth.google(accountCode: shopCode ?? '', idToken: idToken));

  Future<bool> _establish(Future<AuthResult> Function() attempt) async {
    state = state.copyWith(busy: true, clearError: true);

    try {
      final result = await attempt();

      await _tokens.saveTokens(accessToken: result.accessToken, refreshToken: result.refreshToken);
      await _tokens.saveActiveBranch(result.session.activeBranchId);
      await _tokens.saveUserId(result.session.user.userId);
      await _rememberSession(result);
      await ref.read(guestBasketProvider.notifier).mergeInto(ref.read(cartServiceProvider));

      state = AuthState(status: AuthStatus.signedIn, session: result.session);
      return true;
    } on ApiException catch (error) {
      state = state.copyWith(busy: false, error: error);
      return false;
    }
  }

  Future<void> switchBranch(int branchId) async {
    if (!state.isSignedIn) {
      await _tokens.saveActiveBranch(branchId);
      await _openShop(shopCode ?? '');
      return;
    }

    final result = await _auth.switchBranch(branchId);

    await _tokens.saveTokens(accessToken: result.accessToken, refreshToken: result.refreshToken);
    await _tokens.saveActiveBranch(result.session.activeBranchId);
    await _rememberSession(result);

    state = AuthState(status: AuthStatus.signedIn, session: result.session);
  }

  /// The sign-in reply is also the /api/auth/me reply - keep it so the next launch paints at once.
  Future<void> _rememberSession(AuthResult result) async {
    final api = ref.read(apiClientProvider);
    final request = _auth.meRequest();
    await api.cache?.put(api.cacheKey(request.path, request.query), result.raw);
  }

  Future<void> signOut() async {
    await ref.read(pushControllerProvider.notifier).forget();

    final refreshToken = _tokens.refreshToken;

    if (refreshToken != null && refreshToken.isNotEmpty) {
      try {
        await _auth.signOut(refreshToken);
      } on ApiException {
      }
    }

    final api = ref.read(apiClientProvider);
    await api.cache?.remove(api.cacheScope);
    await _tokens.clear();
    state = const AuthState(status: AuthStatus.checking);
    await _openShop(shopCode ?? '');

    ref.read(homeTabProvider.notifier).go(HomeTab.shop);
  }

  Future<void> setPhone(String phone) async {
    final session = await _auth.setPhone(phone.trim());
    state = AuthState(status: AuthStatus.signedIn, session: session);
  }

  void dismissError() => state = state.copyWith(clearError: true);
}

final authControllerProvider =
    NotifierProvider<AuthController, AuthState>(AuthController.new);

final storefrontProvider = Provider<Storefront?>((ref) {
  final auth = ref.watch(authControllerProvider);
  final session = auth.session;
  if (session != null) {
    return Storefront(name: session.account.name, nameBn: session.account.nameBn, branches: session.branches, activeBranchId: session.activeBranchId, phone: session.account.phone);
  }
  final shop = auth.shop;
  if (shop != null) {
    return Storefront(name: shop.name, nameBn: shop.nameBn, branches: shop.branches, activeBranchId: shop.activeBranchId, phone: shop.phone);
  }
  return null;
});


final branchesProvider = FutureProvider.autoDispose<Paged<Branch>>((ref) {
  ref.watch(authControllerProvider);
  return ref.watch(branchServiceProvider).list();
});

final warehousesProvider = FutureProvider.autoDispose.family<Paged<Warehouse>, int?>((ref, branchId) {
  ref.watch(authControllerProvider);
  return ref.watch(warehouseServiceProvider).list(branchId: branchId);
});

final catalogServiceProvider = Provider<CatalogService>((ref) => CatalogService(ref.watch(apiClientProvider)));

class CatalogQuery {
  const CatalogQuery({this.categoryId, this.subCategoryIds = const {}, this.brandIds = const {}, this.search = ''});

  final int? categoryId;

  final Set<int> subCategoryIds;
  final Set<int> brandIds;
  final String search;

  int? get effectiveCategoryId => subCategoryIds.isEmpty ? categoryId : null;

  int get filterCount => subCategoryIds.length + brandIds.length;

  CatalogQuery copyWith({int? categoryId, bool clearCategory = false, Set<int>? subCategoryIds, Set<int>? brandIds, String? search}) =>
      CatalogQuery(
        categoryId: clearCategory ? null : (categoryId ?? this.categoryId),
        subCategoryIds: subCategoryIds ?? this.subCategoryIds,
        brandIds: brandIds ?? this.brandIds,
        search: search ?? this.search,
      );

  @override
  bool operator ==(Object other) =>
      other is CatalogQuery &&
      other.categoryId == categoryId &&
      other.search == search &&
      other.subCategoryIds.length == subCategoryIds.length &&
      other.subCategoryIds.containsAll(subCategoryIds) &&
      other.brandIds.length == brandIds.length &&
      other.brandIds.containsAll(brandIds);

  @override
  int get hashCode => Object.hash(categoryId, search, Object.hashAllUnordered(subCategoryIds), Object.hashAllUnordered(brandIds));
}

class CatalogQueryController extends Notifier<CatalogQuery> {
  @override
  CatalogQuery build() => const CatalogQuery();

  void search(String term) => state = state.copyWith(search: term);

  void category(int? categoryId) => state = categoryId == null
      ? state.copyWith(clearCategory: true, subCategoryIds: const {})
      : state.copyWith(categoryId: categoryId, subCategoryIds: const {});

  void filters({required Set<int> subCategoryIds, required Set<int> brandIds}) =>
      state = state.copyWith(subCategoryIds: subCategoryIds, brandIds: brandIds);
}

final catalogQueryProvider = NotifierProvider<CatalogQueryController, CatalogQuery>(CatalogQueryController.new);

final categoriesProvider = FutureProvider.autoDispose<List<Category>>((ref) {
  ref.watch(authControllerProvider);
  final catalog = ref.watch(catalogServiceProvider);
  return cacheFirst(ref, catalog.categoriesRequest(), catalog.categories);
});

/// The shop's list as the shopper scrolls it: what is on screen so far, and whether more is coming.
class ProductList {
  const ProductList({required this.items, required this.totalCount, this.loadingMore = false, this.moreFailed = false});

  final List<Product> items;
  final int totalCount;

  /// The next page is on its way.
  final bool loadingMore;

  /// The next page could not be fetched; the shopper can ask again.
  final bool moreFailed;

  bool get hasMore => items.length < totalCount;

  ProductList copyWith({bool? loadingMore, bool? moreFailed}) =>
      ProductList(items: items, totalCount: totalCount, loadingMore: loadingMore ?? this.loadingMore, moreFailed: moreFailed ?? this.moreFailed);
}

/// A list that grows as it is scrolled: [build] settles page 1, [loadMore] fetches the next page
/// and appends it, so nobody waits at the bottom. When page 1 arrives again (a background refresh
/// or a retry) the top of the list is replaced and the pages already scrolled to are kept, unless
/// [reset] was called first.
abstract class ScrollingListController extends AsyncNotifier<ProductList> {
  ProductList? _list;
  int _pages = 0;

  /// Bumped whenever the list is rebuilt from page 1, so a page still in flight for the old list
  /// is dropped instead of being appended to the new one.
  int _generation = 0;

  /// Page [page] of this list, straight from the server.
  Future<Paged<Product>> fetchPage(int page);

  /// Folds a fresh page 1 into what is already on screen.
  ProductList settle(Paged<Product> first) {
    final kept = _list;
    _generation++;
    if (kept == null) {
      _pages = 1;
      return _list = ProductList(items: first.items, totalCount: first.totalCount);
    }

    final seen = first.items.map((p) => p.itemId).toSet();
    final items = [...first.items, ...kept.items.skip(first.items.length).where((p) => seen.add(p.itemId))];
    return _list = ProductList(items: items, totalCount: first.totalCount);
  }

  /// Forgets the pages scrolled to, so the next [build] starts from page 1 alone.
  void reset() {
    _list = null;
    _pages = 0;
    _generation++;
  }

  /// Fetches the next page and appends it. Does nothing while a page is already on its way or
  /// when the list is complete.
  Future<void> loadMore() async {
    final current = _list;
    if (current == null || !current.hasMore || current.loadingMore) return;

    final generation = _generation;
    final page = _pages + 1;
    state = AsyncData(_list = current.copyWith(loadingMore: true, moreFailed: false));
    try {
      final next = await fetchPage(page);
      final sofar = _list;
      if (!ref.mounted || generation != _generation || sofar == null) return;

      final seen = sofar.items.map((p) => p.itemId).toSet();
      final items = [...sofar.items, ...next.items.where((p) => seen.add(p.itemId))];
      _pages = page;
      // An empty page means the list is complete whatever the count said.
      state = AsyncData(_list = ProductList(items: items, totalCount: next.items.isEmpty ? items.length : next.totalCount));
    } on ApiException {
      final sofar = _list;
      if (!ref.mounted || generation != _generation || sofar == null) return;
      state = AsyncData(_list = sofar.copyWith(loadingMore: false, moreFailed: true));
    }
  }

  /// Starts over from page 1 (pull-to-refresh).
  Future<void> refresh() {
    reset();
    ref.invalidateSelf();
    return future;
  }

  /// Replaces one item in place - a quick change shows at once, no refetch.
  void patch(int itemId, Product Function(Product item) update) {
    final current = _list;
    if (current == null) return;
    final items = [for (final p in current.items) p.itemId == itemId ? update(p) : p];
    state = AsyncData(_list = ProductList(items: items, totalCount: current.totalCount, loadingMore: current.loadingMore, moreFailed: current.moreFailed));
  }
}

/// The shop's grid. Page 1 answers from the phone's copy at once (cache-first, seed included);
/// a change of category, filter or search starts a new list.
class ProductListController extends ScrollingListController {
  CatalogQuery? _query;
  String? _scope;

  @override
  Future<ProductList> build() async {
    ref.watch(authControllerProvider);
    final query = ref.watch(catalogQueryProvider);
    final catalog = ref.watch(catalogServiceProvider);
    final scope = ref.read(apiClientProvider).cacheScope;

    if (_query != query || _scope != scope) reset();
    _query = query;
    _scope = scope;

    return settle(await cacheFirst(ref, _request(catalog, query, 1), () => _fetch(catalog, query, 1)));
  }

  @override
  Future<Paged<Product>> fetchPage(int page) => _fetch(ref.read(catalogServiceProvider), _query ?? const CatalogQuery(), page);

  ApiRequest<Paged<Product>> _request(CatalogService catalog, CatalogQuery query, int page) => catalog.itemsRequest(
      categoryId: query.effectiveCategoryId, categoryIds: query.subCategoryIds, brandIds: query.brandIds, search: query.search, pageNumber: page);

  Future<Paged<Product>> _fetch(CatalogService catalog, CatalogQuery query, int page) =>
      catalog.items(categoryId: query.effectiveCategoryId, categoryIds: query.subCategoryIds, brandIds: query.brandIds, search: query.search, pageNumber: page);
}

final productsProvider = AsyncNotifierProvider.autoDispose<ProductListController, ProductList>(ProductListController.new);

/// After staff change what is on the shelf (an item saved, switched on or off, a sheet imported):
/// the phone's copies of the shop's lists are stale, so the grid starts over from a fresh page 1.
void shelfChanged(WidgetRef ref) {
  final api = ref.read(apiClientProvider);
  api.cache?.expire('${api.cacheScope}/api/items');
  if (ref.exists(productsProvider)) ref.read(productsProvider.notifier).refresh();
}

/// [shelfChanged], and the staff lists refetch what they have open.
void itemsChanged(WidgetRef ref) {
  shelfChanged(ref);
  ref.invalidate(adminItemsProvider);
  ref.invalidate(itemCountsProvider);
}

final shopBrandsProvider = FutureProvider.autoDispose<List<Brand>>((ref) {
  ref.watch(authControllerProvider);
  final catalog = ref.watch(catalogServiceProvider);
  return cacheFirst(ref, catalog.brandsRequest(), catalog.brands);
});

final productDetailProvider = FutureProvider.autoDispose.family<ProductDetail, int>((ref, itemId) {
  ref.watch(authControllerProvider);
  final catalog = ref.watch(catalogServiceProvider);
  return cacheFirst(ref, catalog.detailRequest(itemId), () => catalog.detail(itemId));
});


final cartServiceProvider = Provider<CartService>((ref) => CartService(ref.watch(apiClientProvider)));

final customerServiceProvider = Provider<CustomerService>((ref) => CustomerService(ref.watch(apiClientProvider)));

final orderServiceProvider = Provider<OrderService>((ref) => OrderService(ref.watch(apiClientProvider)));

class BasketLine {
  const BasketLine({required this.itemId, required this.variantId, required this.quantity});

  final int itemId;
  final int variantId;
  final double quantity;

  Map<String, dynamic> toJson() => {'itemId': itemId, 'variantId': variantId, 'quantity': quantity};

  factory BasketLine.fromJson(Map<String, dynamic> j) =>
      BasketLine(itemId: j['itemId'] as int, variantId: j['variantId'] as int? ?? 0, quantity: (j['quantity'] as num).toDouble());
}

class GuestBasket extends Notifier<List<BasketLine>> {
  @override
  List<BasketLine> build() {
    final raw = ref.read(tokenStoreProvider).guestBasket;
    if (raw == null || raw.isEmpty) return const [];

    try {
      return (jsonDecode(raw) as List).map((e) => BasketLine.fromJson(e as Map<String, dynamic>)).toList();
    } on FormatException {
      return const [];
    }
  }

  String? couponCode;

  List<Map<String, dynamic>> get wire => state.map((l) => l.toJson()).toList();

  void add(int itemId, int variantId, double quantity) {
    final index = state.indexWhere((l) => l.itemId == itemId && l.variantId == variantId);
    if (index < 0) {
      _set([...state, BasketLine(itemId: itemId, variantId: variantId, quantity: quantity)]);
    } else {
      setLine(index + 1, state[index].quantity + quantity);
    }
  }

  void setLine(int lineNo, double quantity) {
    final index = lineNo - 1;
    if (index < 0 || index >= state.length) return;
    final next = [...state];
    if (quantity <= 0) {
      next.removeAt(index);
    } else {
      next[index] = BasketLine(itemId: next[index].itemId, variantId: next[index].variantId, quantity: quantity);
    }
    _set(next);
  }

  void clear() {
    couponCode = null;
    _set(const []);
  }

  Future<void> mergeInto(CartService service) async {
    if (state.isEmpty) return;
    try {
      await service.merge(wire);
    } on ApiException {
      return;
    }
    clear();
  }

  void _set(List<BasketLine> lines) {
    state = lines;
    ref.read(tokenStoreProvider).saveGuestBasket(lines.isEmpty ? null : jsonEncode(lines.map((l) => l.toJson()).toList()));
  }
}

final guestBasketProvider = NotifierProvider<GuestBasket, List<BasketLine>>(GuestBasket.new);

class CartController extends AsyncNotifier<Cart> {
  @override
  Future<Cart> build() async {
    final auth = ref.watch(authControllerProvider);

    if (auth.isSignedIn) return ref.read(cartServiceProvider).get();

    if (auth.isGuest) {
      final lines = ref.watch(guestBasketProvider);
      if (lines.isEmpty) return const Cart.empty();
      return _service.quote(lines.map((l) => l.toJson()).toList(), couponCode: ref.read(guestBasketProvider.notifier).couponCode);
    }

    return const Cart.empty();
  }

  CartService get _service => ref.read(cartServiceProvider);

  bool get _guest => ref.read(authControllerProvider).isGuest;

  GuestBasket get _basket => ref.read(guestBasketProvider.notifier);

  Future<void> _apply(Future<Cart> Function() change) async {
    final previous = state.value;
    try {
      state = AsyncData(await change());
    } on ApiException {
      if (previous != null) state = AsyncData(previous);
      rethrow;
    }
  }

  Future<Cart> _requote() => _basket.state.isEmpty
      ? Future.value(const Cart.empty())
      : _service.quote(_basket.wire, couponCode: _basket.couponCode);

  Future<void> add(int itemId, {int variantId = 0, double quantity = 1}) {
    return _guest
      ? _apply(() {
          _basket.add(itemId, variantId, quantity);
          return _requote();
        })
      : _apply(() => _service.add(itemId: itemId, variantId: variantId, quantity: quantity));
  }

  Future<void> setQuantity(int cartItemId, double quantity) => _guest
      ? _apply(() {
          _basket.setLine(cartItemId, quantity);
          return _requote();
        })
      : _apply(() => _service.setQuantity(cartItemId, quantity));

  Future<void> remove(int cartItemId) => setQuantity(cartItemId, 0);

  Future<void> clear() => _guest
      ? _apply(() {
          _basket.clear();
          return _requote();
        })
      : _apply(_service.clear);

  Future<void> applyCoupon(String? code) => _guest
      ? _apply(() {
          _basket.couponCode = (code ?? '').trim().isEmpty ? null : code!.trim();
          return _requote();
        })
      : _apply(() => _service.applyCoupon(code));

  Future<void> refresh() => _guest ? _apply(_requote) : _apply(_service.get);

  /// Several lines at once (an earlier order again); the server skips what it no longer sells.
  Future<void> addLines(List<Map<String, dynamic>> lines) => _apply(() => _service.merge(lines));

  void emptied() => state = const AsyncData(Cart.empty());
}

final cartProvider = AsyncNotifierProvider<CartController, Cart>(CartController.new);

final addressesProvider = FutureProvider.autoDispose<List<Address>>((ref) {
  ref.watch(authControllerProvider);
  final customers = ref.watch(customerServiceProvider);
  return cacheFirst(ref, customers.addressesRequest(), customers.addresses);
});

final myCustomerProvider = FutureProvider.autoDispose<Customer>((ref) {
  ref.watch(authControllerProvider);
  final customers = ref.watch(customerServiceProvider);
  return cacheFirst(ref, customers.meRequest(), customers.me);
});

final myOrdersProvider = FutureProvider.autoDispose<Paged<OrderSummary>>((ref) {
  ref.watch(authControllerProvider);
  final orders = ref.watch(orderServiceProvider);
  return cacheFirst(ref, orders.mineRequest(), orders.mine);
});

final orderProvider = FutureProvider.autoDispose.family<Order, int>((ref, headerId) {
  ref.watch(authControllerProvider);
  final orders = ref.watch(orderServiceProvider);
  return cacheFirst(ref, orders.getRequest(headerId), () => orders.get(headerId));
});

class ShopOrderFilter {
  const ShopOrderFilter({this.status, this.due = false});

  final int? status;
  final bool due;

  @override
  bool operator ==(Object other) => other is ShopOrderFilter && other.status == status && other.due == due;

  @override
  int get hashCode => Object.hash(status, due);
}

final shopOrdersProvider = FutureProvider.autoDispose.family<Paged<OrderSummary>, ShopOrderFilter>((ref, filter) {
  ref.watch(authControllerProvider);
  final orders = ref.watch(orderServiceProvider);
  return cacheFirst(ref, orders.allRequest(status: filter.status, due: filter.due), () => orders.all(status: filter.status, due: filter.due));
});

final pendingOrdersCountProvider = FutureProvider.autoDispose<int>((ref) async {
  ref.watch(authControllerProvider);
  final orders = ref.watch(orderServiceProvider);
  return (await cacheFirst(ref, orders.allRequest(status: OrderStatuses.pending), () => orders.all(status: OrderStatuses.pending))).totalCount;
});

/// Every list and count that shows orders. Anything that places, adjusts or moves an order calls this,
/// and the shell calls it on tab change, app resume and a slow tick, so the "waiting" number is never stale.
/// Unwatched providers cost nothing to invalidate: only the screen on show actually refetches.
extension OrdersChanged on WidgetRef {
  /// [updated] is the order a write just returned: it is written into the cached lists and detail
  /// first, so the screens change on the next frame, and the refetch only confirms.
  Future<void> ordersChanged({Order? updated}) async {
    final api = read(apiClientProvider);
    final cache = api.cache;
    if (updated != null && cache != null) {
      await cache.put(api.cacheKey('/api/orders/${updated.headerId}'), updated.raw);
      await cache.applyOrder(api.cacheScope, updated.summary);
    }
    cache?.expire('${api.cacheScope}/api/orders');
    invalidate(shopOrdersProvider);
    invalidate(pendingOrdersCountProvider);
    invalidate(myOrdersProvider);
  }
}


final shopServiceProvider = Provider<ShopService>((ref) => ShopService(ref.watch(apiClientProvider)));

final stockProvider = FutureProvider.autoDispose.family<Paged<StockLevel>, bool>((ref, lowOnly) {
  ref.watch(authControllerProvider);
  final shop = ref.watch(shopServiceProvider);
  return cacheFirst(ref, shop.stockRequest(lowOnly: lowOnly), () => shop.stock(lowOnly: lowOnly));
});

final daySummaryProvider = FutureProvider.autoDispose<DaySummary>((ref) {
  ref.watch(authControllerProvider);
  return ref.watch(shopServiceProvider).daySummary();
});

final salesSummaryProvider = FutureProvider.autoDispose<SalesSummary>((ref) {
  ref.watch(authControllerProvider);
  return ref.watch(shopServiceProvider).salesSummary();
});

final topItemsProvider = FutureProvider.autoDispose<List<TopItem>>((ref) {
  ref.watch(authControllerProvider);
  return ref.watch(shopServiceProvider).topItems();
});

final teamProvider = FutureProvider.autoDispose<List<TeamMember>>((ref) async {
  ref.watch(authControllerProvider);
  return (await ref.watch(storefrontServiceProvider).team()).items;
});

final rolesProvider = FutureProvider.autoDispose<List<RoleOption>>((ref) {
  ref.watch(authControllerProvider);
  return ref.watch(storefrontServiceProvider).roles();
});

final offersProvider = FutureProvider.autoDispose<List<Product>>((ref) async {
  ref.watch(authControllerProvider);
  // Asked of the server across the whole shop - not just the most popular first page, which left
  // most reduced items out. Biggest saving first; the filter below only guards a stale reply.
  final catalog = ref.watch(catalogServiceProvider);
  final all = <Product>[];
  // 100 a page (the server's most); a few pages at most, so a long sale is never cut short.
  for (var pageNumber = 1; pageNumber <= 5; pageNumber++) {
    final page = await catalog.items(onSale: true, pageSize: 100, pageNumber: pageNumber);
    all.addAll(page.items);
    if (page.items.isEmpty || all.length >= page.totalCount) break;
  }
  return all.where((p) => p.hasSaving).toList();
});

class HomeTab extends Notifier<int> {
  static const shop = 0;
  static const offers = 1;
  static const cart = 2;
  static const orders = 3;
  static const more = 4;

  @override
  int build() => shop;

  void go(int index) {
    state = index;
    ref.read(chromeVisibleProvider.notifier).show();
  }
}

final homeTabProvider = NotifierProvider<HomeTab, int>(HomeTab.new);

class Chrome extends Notifier<bool> {
  @override
  bool build() => true;

  void show() => state = true;

  void hide() => state = false;
}

final chromeVisibleProvider = NotifierProvider<Chrome, bool>(Chrome.new);

final offerServiceProvider = Provider<OfferService>((ref) => OfferService(ref.watch(apiClientProvider)));

final offerBannersProvider = FutureProvider.autoDispose<List<OfferBanner>>((ref) {
  ref.watch(authControllerProvider);
  final offers = ref.watch(offerServiceProvider);
  return cacheFirst(ref, offers.bannersRequest(), offers.banners);
});


final adminServiceProvider = Provider<AdminService>((ref) => AdminService(ref.watch(apiClientProvider)));

final adminCategoriesProvider = FutureProvider.autoDispose<List<Category>>((ref) {
  ref.watch(authControllerProvider);
  return ref.watch(adminServiceProvider).categories();
});

final brandsProvider = FutureProvider.autoDispose<List<Brand>>((ref) {
  ref.watch(authControllerProvider);
  return ref.watch(adminServiceProvider).brands();
});

final unitsProvider = FutureProvider.autoDispose<List<Unit>>((ref) {
  ref.watch(authControllerProvider);
  return ref.watch(adminServiceProvider).units();
});

/// One staff item list: a search term, and optionally only items on/off the shelf, with/without a barcode.
typedef AdminItemQuery = ({String search, bool? isActive, bool? hasBarcode});

/// The staff item list (Shop setup, opening stock): alphabetical, one query per list.
class AdminItemListController extends ScrollingListController {
  AdminItemListController(this.query);

  final AdminItemQuery query;

  /// Every page open so far is fetched again (in parallel), so an item edited far down the list
  /// shows its change where the staff member left off.
  @override
  Future<ProductList> build() async {
    ref.watch(authControllerProvider);
    ref.watch(adminServiceProvider);
    final pages = _pages < 1 ? 1 : _pages;
    final fetched = await Future.wait([for (var page = 1; page <= pages; page++) fetchPage(page)]);

    final seen = <int>{};
    final items = [for (final page in fetched) ...page.items.where((p) => seen.add(p.itemId))];
    _pages = pages;
    _generation++;
    return _list = ProductList(items: items, totalCount: fetched.last.totalCount);
  }

  @override
  Future<Paged<Product>> fetchPage(int page) =>
      ref.read(adminServiceProvider).items(search: query.search, pageNumber: page, isActive: query.isActive, hasBarcode: query.hasBarcode);
}

final adminItemsProvider = AsyncNotifierProvider.autoDispose.family<AdminItemListController, ProductList, AdminItemQuery>(AdminItemListController.new);

/// How many items the shop holds, how many of those are on the shelf and how many carry a barcode.
final itemCountsProvider = FutureProvider.autoDispose<({int total, int active, int withBarcode})>((ref) {
  ref.watch(authControllerProvider);
  return ref.watch(adminServiceProvider).itemCounts();
});

final adminItemProvider = FutureProvider.autoDispose.family<AdminItem, int>((ref, itemId) {
  ref.watch(authControllerProvider);
  return ref.watch(adminServiceProvider).item(itemId);
});

final priceHistoryProvider = FutureProvider.autoDispose.family<List<PriceChange>, int>((ref, itemId) {
  ref.watch(authControllerProvider);
  return ref.watch(adminServiceProvider).priceHistory(itemId);
});

final setupCountsProvider = FutureProvider.autoDispose<SetupCounts>((ref) async {
  ref.watch(authControllerProvider);
  final admin = ref.watch(adminServiceProvider);
  final categories = await admin.categories();
  final units = await admin.units();
  final items = await admin.items();
  var stocked = 0;
  try {
    stocked = (await ref.watch(shopServiceProvider).stock()).items.where((s) => s.available > 0).length;
  } on ApiException {
  }
  return SetupCounts(categories: categories.length, units: units.length, items: items.totalCount, stocked: stocked);
});
