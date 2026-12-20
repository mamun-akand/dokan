import 'package:ecommerce_saas/core/api_client.dart';
import 'package:ecommerce_saas/core/theme.dart';
import 'package:ecommerce_saas/core/token_store.dart';
import 'package:ecommerce_saas/features/products_screen.dart';
import 'package:ecommerce_saas/l10n/app_localizations.dart';
import 'package:ecommerce_saas/models/branch.dart';
import 'package:ecommerce_saas/models/catalog.dart';
import 'package:ecommerce_saas/models/commerce.dart';
import 'package:ecommerce_saas/models/session.dart';
import 'package:ecommerce_saas/services/api_services.dart';
import 'package:ecommerce_saas/state/providers.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _SignedIn extends AuthController {
  @override
  AuthState build() => AuthState(
        status: AuthStatus.signedIn,
        session: Session.fromJson({
          'user': {'userId': 1, 'fullName': 'Test Shopper', 'email': 't@example.com', 'userType': 'Customer'},
          'account': {'accountId': 1, 'name': 'Noakhali General Store', 'nameBn': 'নোয়াখালী জেনারেল স্টোর', 'currencyCode': 'BDT'},
          'roles': ['Customer'],
          'permissions': ['item.read'],
          'branches': [
            {'branchId': 1, 'name': 'Joar Shahara', 'nameBn': 'জোয়ার সাহারা', 'isDefault': true}
          ],
          'hasAllBranches': false,
          'activeBranchId': 1,
        }),
      );
}

class _FakeCatalog extends CatalogService {
  _FakeCatalog(super.api);

  @override
  Future<Paged<Product>> items({int? categoryId, Set<int> categoryIds = const {}, Set<int> brandIds = const {}, String? search, int pageNumber = 1, bool onSale = false, int pageSize = 30}) async => Paged(
        items: [
          Product.fromJson({'itemId': 1, 'name': 'Miniket Rice 5kg', 'nameBn': 'মিনিকেট চাল ৫ কেজি', 'code': 'RICE-001', 'brandName': 'Fresh', 'price': 415, 'mrp': 460, 'hasVariant': true, 'isSellableOnline': true, 'isActive': true}),
          Product.fromJson({'itemId': 2, 'name': 'Farm Eggs', 'nameBn': 'ডিম', 'code': 'EGG-001', 'brandName': 'Fresh', 'price': 150, 'mrp': 150, 'hasVariant': false, 'isSellableOnline': true, 'isActive': true}),
        ],
        totalCount: 2,
      );

  @override
  Future<List<Category>> categories() async => [
        Category.fromJson({'categoryId': 1, 'parentCategoryId': 0, 'name': 'Kitchen', 'nameBn': 'রান্নাঘর'}),
        Category.fromJson({'categoryId': 2, 'parentCategoryId': 1, 'name': 'Rice & Grains', 'nameBn': 'চাল ও শস্য'}),
      ];
}

class _FakeOffers extends OfferService {
  _FakeOffers(super.api);

  @override
  Future<List<OfferBanner>> banners() async => [
        OfferBanner.fromJson({'kind': 'coupon', 'title': '10% off', 'titleBn': '১০% ছাড়', 'subtitle': 'Use code WELCOME10', 'code': 'WELCOME10'}),
        OfferBanner.fromJson({'kind': 'delivery', 'title': 'Free delivery', 'subtitle': 'Over 500'}),
      ];
}

class _EmptyCart extends CartController {
  @override
  Future<Cart> build() async => const Cart.empty();
}

void main() {
  testWidgets('the shop shows cards with a price and an add button', (tester) async {
    SharedPreferences.setMockInitialValues({});
    final prefs = await SharedPreferences.getInstance();
    final api = ApiClient(TokenStore(prefs));
    // The header's live location pin breathes forever; with reduced motion it stands still, so the screen can settle.
    tester.platformDispatcher.accessibilityFeaturesTestValue = const FakeAccessibilityFeatures(disableAnimations: true);
    addTearDown(tester.platformDispatcher.clearAccessibilityFeaturesTestValue);

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          tokenStoreProvider.overrideWithValue(TokenStore(prefs)),
          authControllerProvider.overrideWith(_SignedIn.new),
          catalogServiceProvider.overrideWithValue(_FakeCatalog(api)),
          offerServiceProvider.overrideWithValue(_FakeOffers(api)),
          cartProvider.overrideWith(_EmptyCart.new),
        ],
        child: MaterialApp(
          theme: buildTheme(),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          home: const ProductsScreen(),
        ),
      ),
    );

    await tester.pumpAndSettle();

    expect(find.text('Miniket Rice 5kg'), findsOneWidget);
    expect(find.text('10% off'), findsOneWidget);
    expect(find.text('WELCOME10'), findsOneWidget);
    expect(find.text('Farm Eggs'), findsOneWidget);
    expect(find.byIcon(Icons.add), findsNWidgets(2));
    expect(find.text('Kitchen'), findsOneWidget);
    expect(find.text('Rice & Grains'), findsNothing);
    expect(find.byIcon(Icons.tune_rounded), findsOneWidget);
  });
}
