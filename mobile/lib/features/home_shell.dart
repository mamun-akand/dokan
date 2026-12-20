import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/sounds.dart';
import '../core/toast.dart';
import '../models/session.dart';
import '../state/providers.dart';
import '../state/update.dart';
import 'bottom_bar.dart';
import 'cart_bag.dart';
import 'cart_screen.dart';
import 'offers_screen.dart';
import 'orders_screen.dart';
import 'products_screen.dart';
import 'profile_screen.dart';
import 'shop_widgets.dart';

class HomeShell extends ConsumerStatefulWidget {
  const HomeShell({super.key});

  @override
  ConsumerState<HomeShell> createState() => _HomeShellState();
}

class _HomeShellState extends ConsumerState<HomeShell> with WidgetsBindingObserver {
  // Push tells us about new orders when it is set up; this keeps the numbers honest when it is not.
  static const _tick = Duration(seconds: 60);
  Timer? _timer;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    _timer = Timer.periodic(_tick, (_) => _refreshOrders());
  }

  @override
  void dispose() {
    _timer?.cancel();
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) _refreshOrders();
  }

  void _refreshOrders() {
    if (ref.read(authControllerProvider).isSignedIn) ref.ordersChanged();
  }

  /// The shop's bell while the app is open. Push rings it when the app is away, but push needs
  /// Firebase set up on the server and permission on the device - the count coming back higher is
  /// proof enough that an order arrived, so the counter hears it either way.
  void _ringOnNewOrder(int? before, int now) {
    if (before == null || now <= before) return;
    final sound = ref.read(tokenStoreProvider).orderSound;
    if (sound != orderSoundOff) playOrderSound(sound);
  }

  @override
  Widget build(BuildContext context) {
    final session = ref.watch(authControllerProvider).session;
    final index = ref.watch(homeTabProvider);

    // Coming back to Orders or More shows fresh numbers, not the ones from the last visit.
    ref.listen(homeTabProvider, (previous, next) {
      if (previous != next && (next == HomeTab.orders || next == HomeTab.more)) _refreshOrders();
      // More holds the update row: look again on the way in, so a fresh release is there to tap.
      if (previous != next && next == HomeTab.more) ref.read(updateControllerProvider.notifier).checkIfStale();
    });

    if (session?.can('order.read') ?? false) {
      ref.watch(pendingOrdersCountProvider);
      ref.listen(pendingOrdersCountProvider, (previous, next) => _ringOnNewOrder(previous?.value, next.value ?? 0));
    }

    final orders = (session?.can('order.read') ?? false) ? const ShopOrdersScreen() : const MyOrdersScreen();
    final wide = isWide(context);

    return Center(
      child: ConstrainedBox(
        constraints: BoxConstraints(maxWidth: wide ? pageWidth : 640),
        child: Scaffold(
          extendBody: true,
          body: LayoutBuilder(
            builder: (context, box) => Stack(
              children: [
                IndexedStack(
                  index: index,
                  children: [const ProductsScreen(), const OffersScreen(), const CartScreen(), orders, const ProfileScreen()],
                ),
                // On every screen size; only inside the cart itself is there nothing for it to open.
                if (index != HomeTab.cart) CartBag(area: box.biggest),
              ],
            ),
          ),
          bottomNavigationBar: wide ? null : BottomBar(index: index, onTap: ref.read(homeTabProvider.notifier).go),
        ),
      ),
    );
  }
}

Future<void> showBranchSwitcher(BuildContext context, WidgetRef ref) async {
  final session = ref.read(storefrontProvider);
  if (session == null) return;

  final chosen = await showModalBottomSheet<BranchOption>(
    context: context,
    showDragHandle: true,
    builder: (context) => SafeArea(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(20, 4, 8, 8),
            child: Row(
              children: [
                Expanded(
                  child: Text(
                    context.l10n.switchBranch,
                    style: Theme.of(context).textTheme.titleLarge,
                  ),
                ),
                const SheetClose(),
              ],
            ),
          ),
          for (final branch in session.branches)
            ListTile(
              leading: Icon(
                branch.branchId == session.activeBranchId
                    ? Icons.radio_button_checked
                    : Icons.radio_button_unchecked,
                color: branch.branchId == session.activeBranchId
                    ? Theme.of(context).colorScheme.primary
                    : null,
              ),
              title: Text(context.pick(branch.name, branch.nameBn)),
              subtitle: branch.isDefault
                  ? Text(context.l10n.defaultLabel)
                  : null,
              onTap: () => Navigator.of(context).pop(branch),
            ),
          const SizedBox(height: 8),
        ],
      ),
    ),
  );

  if (chosen == null || chosen.branchId == session.activeBranchId || !context.mounted) {
    return;
  }

  final messenger = ScaffoldMessenger.of(context);
  final confirmation = context.l10n.nowWorkingIn(
    context.pick(chosen.name, chosen.nameBn),
  );

  try {
    await ref
        .read(authControllerProvider.notifier)
        .switchBranch(chosen.branchId);
    showToast(title: confirmation, icon: Icons.storefront_outlined);
  } catch (error) {
    if (!context.mounted) return;
    messenger.showSnackBar(
      SnackBar(content: Text(describeError(context, error))),
    );
  }
}
