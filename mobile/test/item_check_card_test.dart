import 'package:ecommerce_saas/features/setup/item_check_card.dart';
import 'package:ecommerce_saas/l10n/app_localizations.dart';
import 'package:ecommerce_saas/models/item_check.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

ItemCheck _check(List<Map<String, dynamic>> findings) => ItemCheck.fromJson({
      'barcode': '3017624010701',
      'barcodeValid': true,
      'originName': 'France',
      'originNameBn': 'ফ্রান্স',
      'confidence': 'high',
      'suggested': {'name': 'Nutella 400g', 'size': '400g', 'brandName': 'Ferrero'},
      'sources': [
        {'source': 'openfoodfacts', 'name': 'Nutella', 'brand': 'Ferrero', 'size': '400g', 'agrees': true},
        {'source': 'upcitemdb', 'name': 'Ferrero Nutella Family Pack 1kg', 'size': '1kg', 'agrees': true},
      ],
      'findings': findings,
    });

Future<List<String>> _pump(WidgetTester tester, ItemCheck check, {String locale = 'en'}) async {
  final used = <String>[];
  await tester.pumpWidget(MaterialApp(
    localizationsDelegates: AppLocalizations.localizationsDelegates,
    supportedLocales: const [Locale('en'), Locale('bn')],
    locale: Locale(locale),
    home: Scaffold(
      body: ItemCheckCard(
        check: check,
        checking: false,
        onUseName: (name) => used.add('name:$name'),
        onUseBrand: (id) => used.add('brand:$id'),
        onUsePicture: (url) => used.add('picture:$url'),
        onRecheck: () => used.add('recheck'),
      ),
    ),
  ));
  await tester.pumpAndSettle();
  return used;
}

void main() {
  testWidgets('a wrong size is a warning with its fix one tap away', (tester) async {
    final used = await _pump(tester, _check([
      {'code': 'size-conflict', 'severity': 'info', 'value': '400g / 1kg', 'suggestion': '400g'},
      {'code': 'size-mismatch', 'severity': 'warn', 'value': '750g', 'suggestion': 'Nutella 400g'},
      {'code': 'brand-missing', 'severity': 'info', 'suggestion': 'Ferrero'},
    ]));

    expect(find.text('Please check'), findsOneWidget);
    expect(find.text('Barcode registered in France'), findsOneWidget);
    expect(find.text('The size looks wrong (750g). The pack is "Nutella 400g".'), findsOneWidget);
    // Not one of the shop's brands: a hint, nothing to tap.
    expect(find.text('The maker is Ferrero - add it as a brand to use it.'), findsOneWidget);
    // The sources' own small disagreement stays out of the card.
    expect(find.textContaining('different sizes'), findsNothing);

    await tester.tap(find.text('Use'));
    expect(used, ['name:Nutella 400g']);
  });

  testWidgets('a verified item is green and says how many sources agree; the sources open on a tap', (tester) async {
    await _pump(tester, _check([
      {'code': 'brand-missing', 'severity': 'info', 'suggestion': 'Ferrero', 'brandId': 4},
      {'code': 'verified', 'severity': 'ok', 'count': 2},
    ]));

    expect(find.text('Matches 2 sources'), findsOneWidget);
    expect(find.text('Brand: Ferrero.'), findsOneWidget);
    expect(find.textContaining('Family Pack'), findsNothing);

    await tester.tap(find.text('What each source says (2)'));
    await tester.pumpAndSettle();
    expect(find.textContaining('Family Pack'), findsOneWidget);
    expect(find.textContaining('Open Food Facts'), findsOneWidget);
  });

  testWidgets('a duplicate barcode is an error to fix first, in Bangla too', (tester) async {
    await _pump(
      tester,
      _check([
        {'code': 'barcode-duplicate', 'severity': 'error', 'value': 'Nutella 400g (ITM-000051)'},
      ]),
      locale: 'bn',
    );

    expect(find.text('সংরক্ষণের আগে ঠিক করুন'), findsOneWidget);
    expect(find.text('এই বারকোড আগেই Nutella 400g (ITM-000051)-এ আছে।'), findsOneWidget);
    expect(find.text('বারকোড নিবন্ধিত: ফ্রান্স'), findsOneWidget);
    expect(find.text('কোন উৎস কী বলছে (২)'), findsOneWidget);
  });
}
