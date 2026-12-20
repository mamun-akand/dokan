import 'package:flutter/cupertino.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/brand_mark.dart';
import '../core/keys.dart';
import '../core/l10n.dart';
import '../core/language_toggle.dart';
import '../core/layout.dart';
import '../core/theme.dart';
import '../models/commerce.dart';
import '../state/providers.dart';
import 'counter_sale_screen.dart';
import 'products_screen.dart';
import 'shop_finder_screen.dart';

class WebHeader extends StatelessWidget {
  const WebHeader({super.key});

  static const height = 64.0;

  @override
  Widget build(BuildContext context) {
    return Container(
      height: height,
      decoration: BoxDecoration(
        gradient: const LinearGradient(begin: Alignment.centerLeft, end: Alignment.centerRight, colors: [AppColors.forest, AppColors.forestLight]),
        boxShadow: [BoxShadow(color: AppColors.forest.withValues(alpha: 0.25), blurRadius: 16, offset: const Offset(0, 4))],
      ),
      child: Material(
        color: Colors.transparent,
        child: Overlay(initialEntries: [OverlayEntry(builder: (_) => const _Bar())]),
      ),
    );
  }
}

class _Bar extends ConsumerWidget {
  const _Bar();

  static const compactBelow = 1080.0;

  void _go(WidgetRef ref, int index) {
    navigatorKey.currentState?.popUntil((route) => route.isFirst);
    ref.read(homeTabProvider.notifier).go(index);
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final session = ref.watch(storefrontProvider);
    final index = ref.watch(homeTabProvider);
    final cart = ref.watch(cartProvider).value ?? const Cart.empty();
    final l10n = context.l10n;
    final isStaff = ref.watch(authControllerProvider).session?.can('order.update') ?? false;
    if (session == null) return const SizedBox.shrink();

    final branch = session.activeBranch;
    final phone = session.phone;

    final links = <(int, IconData, IconData, String)>[
      (HomeTab.shop, Icons.storefront_outlined, Icons.storefront, l10n.navHome),
      (HomeTab.offers, Icons.local_offer_outlined, Icons.local_offer, l10n.navOffers),
      (HomeTab.orders, Icons.receipt_long_outlined, Icons.receipt_long, l10n.navOrders),
      (HomeTab.more, Icons.person_outline, Icons.person, l10n.navMore),
    ];

    return Center(
      child: ConstrainedBox(
        constraints: const BoxConstraints(maxWidth: pageWidth),
        child: LayoutBuilder(
          builder: (context, constraints) {
            final compact = constraints.maxWidth < compactBelow;

            return Padding(
              padding: const EdgeInsets.symmetric(horizontal: 20),
              child: Row(
                children: [
                  _Brand(name: context.pick(session.name, session.nameBn), maxWidth: compact ? 160 : 240, onTap: () => _go(ref, HomeTab.shop)),
                  if (branch != null) ...[
                    const SizedBox(width: 10),
                    _BranchPill(
                      label: context.pick(branch.name, branch.nameBn),
                      canSwitch: session.canSwitch,
                      onTap: openShopFinder,
                    ),
                  ],
                  if (!compact && phone != null && phone.isNotEmpty) ...[const SizedBox(width: 6), CallChip(phone: phone, tooltip: false)],
                  const Spacer(),
                  for (final link in links)
                    _Link(icon: link.$2, activeIcon: link.$3, label: link.$4, compact: compact, selected: index == link.$1, onTap: () => _go(ref, link.$1)),
                  // Staff sell at the counter and can still order for themselves: both, side by side.
                  // (The theme's filled buttons are full width; in a Row that is infinite - hence the size.)
                  if (isStaff) ...[
                    const SizedBox(width: 8),
                    FilledButton.icon(
                      // The header sits above the app's navigator, so it pushes through the key.
                      onPressed: () => navigatorKey.currentState?.push(MaterialPageRoute(builder: (_) => const CounterSaleScreen())),
                      icon: const Icon(Icons.point_of_sale, size: 18),
                      label: Text(compact ? l10n.newSale : '+ ${l10n.newSale}', maxLines: 1),
                      style: FilledButton.styleFrom(
                        backgroundColor: Colors.white,
                        foregroundColor: AppColors.forest,
                        minimumSize: const Size(0, 40),
                        padding: const EdgeInsets.symmetric(horizontal: 14),
                        textStyle: const TextStyle(fontSize: 14, fontWeight: FontWeight.w700),
                        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(20)),
                      ),
                    ),
                  ],
                  const SizedBox(width: 10),
                  _CartButton(count: cart.items.length, selected: index == HomeTab.cart, onTap: () => _go(ref, HomeTab.cart)),
                  const SizedBox(width: 12),
                  const LanguageToggle(onDark: true),
                ],
              ),
            );
          },
        ),
      ),
    );
  }
}

class _Brand extends StatelessWidget {
  const _Brand({required this.name, required this.maxWidth, required this.onTap});

  final String name;
  final double maxWidth;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => InkWell(
    onTap: onTap,
    borderRadius: BorderRadius.circular(12),
    child: Padding(
      padding: const EdgeInsets.symmetric(horizontal: 4, vertical: 4),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          const BrandMark(size: 38),
          const SizedBox(width: 10),
          ConstrainedBox(
            constraints: BoxConstraints(maxWidth: maxWidth),
            child: Text(
              name,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: const TextStyle(color: Colors.white, fontSize: 17, fontWeight: FontWeight.w700),
            ),
          ),
        ],
      ),
    ),
  );
}

class _BranchPill extends StatelessWidget {
  const _BranchPill({required this.label, required this.canSwitch, required this.onTap});

  final String label;
  final bool canSwitch;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) => InkWell(
    onTap: onTap,
    borderRadius: BorderRadius.circular(10),
    child: Container(
      padding: const EdgeInsets.fromLTRB(8, 4, 6, 4),
      decoration: BoxDecoration(color: Colors.white.withValues(alpha: 0.14), borderRadius: BorderRadius.circular(10)),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          // The way into the shop map on the website: the branch pin, with a quiet live dot.
          const SizedBox(
            width: 15,
            height: 15,
            child: Stack(
              clipBehavior: Clip.none,
              children: [
                Icon(Icons.location_on, color: AppColors.lime, size: 15),
                Positioned(right: -2, top: -1, child: LiveDot(size: 6)),
              ],
            ),
          ),
          const SizedBox(width: 5),
          ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 140),
            child: Text(
              label,
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: const TextStyle(color: Colors.white, fontSize: 12, fontWeight: FontWeight.w600),
            ),
          ),
          if (canSwitch) const Icon(Icons.expand_more, color: Colors.white70, size: 16),
        ],
      ),
    ),
  );
}

class _Link extends StatelessWidget {
  const _Link({required this.icon, required this.activeIcon, required this.label, required this.compact, required this.selected, required this.onTap});

  final IconData icon;
  final IconData activeIcon;
  final String label;
  final bool compact;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final color = selected ? Colors.white : Colors.white.withValues(alpha: 0.72);

    final weight = selected ? FontWeight.w700 : FontWeight.w500;

    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(18),
      child: AnimatedContainer(
        duration: const Duration(milliseconds: 200),
        curve: Curves.easeOutCubic,
        margin: const EdgeInsets.symmetric(horizontal: 2),
        padding: EdgeInsets.symmetric(horizontal: compact ? 8 : 12, vertical: compact ? 5 : 8),
        decoration: BoxDecoration(color: selected ? Colors.white.withValues(alpha: 0.16) : Colors.transparent, borderRadius: BorderRadius.circular(18)),
        child: compact
            ? Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(selected ? activeIcon : icon, color: color, size: 20),
                  const SizedBox(height: 2),
                  Text(
                    label,
                    style: TextStyle(color: color, fontSize: 10.5, fontWeight: weight, height: 1.1),
                  ),
                ],
              )
            : Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(selected ? activeIcon : icon, color: color, size: 20),
                  const SizedBox(width: 6),
                  Text(
                    label,
                    style: TextStyle(color: color, fontSize: 14, fontWeight: weight),
                  ),
                ],
              ),
      ),
    );
  }
}

class _CartButton extends StatelessWidget {
  const _CartButton({required this.count, required this.selected, required this.onTap});

  final int count;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => InkWell(
    onTap: onTap,
    customBorder: const CircleBorder(),
    child: AnimatedScale(
      scale: selected ? 1.06 : 1,
      duration: const Duration(milliseconds: 200),
      child: Stack(
        clipBehavior: Clip.none,
        children: [
          Container(
            width: 42,
            height: 42,
            decoration: BoxDecoration(
              color: AppColors.lime,
              shape: BoxShape.circle,
              boxShadow: [BoxShadow(color: Colors.black.withValues(alpha: 0.18), blurRadius: 10, offset: const Offset(0, 4))],
            ),
            child: Icon(selected ? CupertinoIcons.cart_fill : CupertinoIcons.cart, color: AppColors.forest, size: 21),
          ),
          if (count > 0)
            Positioned(
              top: -4,
              right: -6,
              child: AnimatedSwitcher(
                duration: const Duration(milliseconds: 220),
                transitionBuilder: (child, a) => ScaleTransition(scale: a, child: child),
                child: Container(
                  key: ValueKey(count),
                  constraints: const BoxConstraints(minWidth: 20),
                  height: 20,
                  padding: const EdgeInsets.symmetric(horizontal: 5),
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(10),
                    border: Border.all(color: AppColors.forest, width: 1.5),
                  ),
                  child: Center(
                    child: Text(
                      localizeDigits('$count', context.isBangla),
                      style: const TextStyle(color: AppColors.forest, fontSize: 11, fontWeight: FontWeight.w800, height: 1),
                    ),
                  ),
                ),
              ),
            ),
        ],
      ),
    ),
  );
}
