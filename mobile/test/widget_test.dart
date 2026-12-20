import 'package:ecommerce_saas/core/read_cache.dart';
import 'package:ecommerce_saas/core/token_store.dart';
import 'package:ecommerce_saas/features/login_screen.dart';
import 'package:ecommerce_saas/l10n/app_localizations.dart';
import 'package:ecommerce_saas/main.dart';
import 'package:ecommerce_saas/models/session.dart';
import 'package:ecommerce_saas/state/providers.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

Future<void> _pumpApp(WidgetTester tester, Map<String, Object> stored) async {
  SharedPreferences.setMockInitialValues(stored);
  final prefs = await SharedPreferences.getInstance();
  // The header's live location pin breathes forever; with reduced motion it stands still, so the screen can settle.
  tester.platformDispatcher.accessibilityFeaturesTestValue = const FakeAccessibilityFeatures(disableAnimations: true);
  addTearDown(tester.platformDispatcher.clearAccessibilityFeaturesTestValue);

  await tester.pumpWidget(
    ProviderScope(
      overrides: [tokenStoreProvider.overrideWithValue(TokenStore(prefs)), readCacheProvider.overrideWithValue(ReadCache(prefs))],
      child: const EcommerceApp(),
    ),
  );

  await tester.pumpAndSettle();
}

class _Guest extends AuthController {
  @override
  AuthState build() => AuthState(
        status: AuthStatus.guest,
        shop: ShopInfo.fromJson({
          'accountId': 1,
          'code': 'NGS',
          'name': 'Noakhali General Store',
          'nameBn': 'নোয়াখালী জেনারেল স্টোর',
          'currencyCode': 'BDT',
          'branches': [
            {'branchId': 1, 'name': 'Joar Shahara', 'isDefault': true}
          ],
          'activeBranchId': 1,
          'deliveryCharge': 60,
        }),
      );
}

void main() {
  testWidgets('asks for the shop first when the phone does not know one', (tester) async {
    await _pumpApp(tester, {'language': 'en'});

    expect(find.text('Welcome'), findsOneWidget);
    expect(find.textContaining('Shop code', findRichText: true), findsOneWidget);
    expect(find.text('Open shop'), findsOneWidget);
    expect(find.text('Sign in'), findsNothing);
  });

  testWidgets('a remembered shop opens straight into the shelf, signed in or not', (tester) async {
    // The phone keeps the shop's last reply; that copy is what the first frame is painted from.
    const shop = '{"accountId":1,"code":"NGS","name":"Noakhali General Store","currencyCode":"BDT","branches":[{"branchId":1,"name":"Joar Shahara","isDefault":true}],"activeBranchId":1,"deliveryCharge":60}';
    await _pumpApp(tester, {
      'language': 'en',
      'last_shop_code': 'NGS',
      'rc_index': '{"sNGS/b0/api/shop":{"t":1,"s":200}}',
      'rc:sNGS/b0/api/shop': shop,
    });

    expect(find.text('Welcome'), findsNothing);
    expect(find.text('Shop code'), findsNothing);
    expect(find.text('Home'), findsOneWidget);
    expect(find.text('More'), findsOneWidget);
  });

  testWidgets('the first screen is in Bangla unless English was chosen', (tester) async {
    await _pumpApp(tester, {});

    expect(find.text('স্বাগতম'), findsOneWidget);
    expect(find.textContaining('দোকানের কোড', findRichText: true), findsOneWidget);
    expect(find.text('দোকানে ঢুকুন'), findsOneWidget);
    expect(find.text('Welcome'), findsNothing);
  });

  testWidgets('the sign-in screen offers an account with a name, phone or email, and password', (tester) async {
    SharedPreferences.setMockInitialValues({'last_shop_code': 'NGS'});
    final prefs = await SharedPreferences.getInstance();

    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          tokenStoreProvider.overrideWithValue(TokenStore(prefs)),
          authControllerProvider.overrideWith(_Guest.new),
        ],
        child: const MaterialApp(
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: [Locale('en')],
          home: AuthScreen(),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Noakhali General Store'), findsOneWidget);
    expect(find.textContaining('Phone, email or user name', findRichText: true), findsOneWidget);
    expect(find.textContaining('Your name', findRichText: true), findsNothing);

    await tester.tap(find.text('Create account').first);
    await tester.pumpAndSettle();

    expect(find.textContaining('Your name', findRichText: true), findsOneWidget);
    expect(find.textContaining('Phone number or email', findRichText: true), findsOneWidget);
    expect(find.text('Continue with Google'), findsNothing);
  });
}
