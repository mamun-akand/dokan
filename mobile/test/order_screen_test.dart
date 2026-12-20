import 'package:ecommerce_saas/core/token_store.dart';
import 'package:ecommerce_saas/features/order_screen.dart';
import 'package:ecommerce_saas/l10n/app_localizations.dart';
import 'package:ecommerce_saas/models/commerce.dart';
import 'package:ecommerce_saas/models/session.dart';
import 'package:ecommerce_saas/state/providers.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _Owner extends AuthController {
  @override
  AuthState build() => AuthState(
        status: AuthStatus.signedIn,
        session: Session.fromJson({
          'user': {'userId': 1, 'fullName': 'Nurul Islam', 'email': 'owner@example.com', 'userType': 'Staff'},
          'account': {'accountId': 1, 'name': 'Noakhali General Store', 'currencyCode': 'BDT'},
          'roles': ['AccountOwner'],
          'permissions': ['order.read', 'order.update', 'payment.confirm'],
          'branches': [
            {'branchId': 1, 'name': 'Joar Shahara', 'isDefault': true}
          ],
          'hasAllBranches': true,
          'activeBranchId': 1,
        }),
      );
}

Order _order({required int status, required List<int> reached, int paymentStatus = 1}) => Order.fromJson({
      'headerId': 7,
      'orderNo': 'JSB-ORD-000007',
      'orderDate': '2026-09-11T19:45:48.519Z',
      'status': status,
      'statusName': 'x',
      'paymentMethod': 1,
      'paymentStatus': paymentStatus,
      'subTotal': 95,
      'taxAmount': 0,
      'deliveryCharge': 30,
      'discountAmount': 0,
      'totalAmount': 125,
      'canCancel': status == 1,
      'shipping': {'name': 'Rina', 'phone': '01711000000', 'addressLine1': 'House 1', 'city': 'Dhaka'},
      'rows': [],
      'history': [
        for (final s in reached) {'toStatus': s, 'toStatusName': 'x', 'at': '2026-09-11T19:45:48.519Z'},
      ],
    });

Future<void> _pump(WidgetTester tester, Order order) async {
  SharedPreferences.setMockInitialValues({'last_shop_code': 'NGS'});
  final prefs = await SharedPreferences.getInstance();

  await tester.pumpWidget(
    ProviderScope(
      overrides: [
        tokenStoreProvider.overrideWithValue(TokenStore(prefs)),
        authControllerProvider.overrideWith(_Owner.new),
        orderProvider.overrideWith((ref, id) async => order),
      ],
      child: const MaterialApp(
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: [Locale('en')],
        home: OrderScreen(headerId: 7),
      ),
    ),
  );
  await tester.pump();
  await tester.pump(const Duration(milliseconds: 500));
  await tester.pump(const Duration(milliseconds: 500));
}

void main() {
  testWidgets('a fresh order shows the step in progress and the ones ahead', (tester) async {
    await _pump(tester, _order(status: OrderStatuses.pending, reached: [OrderStatuses.pending]));

    expect(find.text('Order JSB-ORD-000007'), findsOneWidget);
    expect(find.text('Order placed'), findsOneWidget);
    expect(find.text('Confirmed'), findsOneWidget);
    expect(find.text('Delivered'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  testWidgets('an order out for delivery keeps moving, and a delivered one is still', (tester) async {
    await _pump(tester, _order(status: OrderStatuses.outForDelivery, reached: [1, 2, 3, OrderStatuses.outForDelivery]));
    expect(tester.takeException(), isNull);

    await _pump(tester, _order(status: OrderStatuses.delivered, reached: [1, 2, 3, 5, 7]));
    expect(find.text('Delivered'), findsOneWidget);
    expect(tester.takeException(), isNull);
  });
}
