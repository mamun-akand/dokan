import 'package:flutter/cupertino.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/l10n.dart';
import '../core/theme.dart';
import '../models/commerce.dart';
import '../state/providers.dart';
import '../state/update.dart';
import 'counter_sale_screen.dart';

class BottomBar extends ConsumerWidget {
  const BottomBar({super.key, required this.index, required this.onTap});

  final int index;
  final ValueChanged<int> onTap;

  static const cartIndex = 2;

  static const clearance = 96.0;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final cart = ref.watch(cartProvider).value ?? const Cart.empty();
    final visible = ref.watch(chromeVisibleProvider);
    final isStaff = ref.watch(authControllerProvider).session?.can('order.update') ?? false;
    final updateWaiting = ref.watch(updateControllerProvider.select((s) => s.hasUpdate));

    final items = <(IconData, IconData, String)>[
      (Icons.storefront_outlined, Icons.storefront, l10n.navHome),
      (Icons.local_offer_outlined, Icons.local_offer, l10n.navOffers),
      (CupertinoIcons.cart, CupertinoIcons.cart_fill, l10n.cart),
      (Icons.receipt_long_outlined, Icons.receipt_long, l10n.navOrders),
      (Icons.person_outline, Icons.person, l10n.navMore),
    ];

    return AnimatedSlide(
      duration: const Duration(milliseconds: 260),
      curve: Curves.easeOutCubic,
      offset: visible ? Offset.zero : const Offset(0, 1.6),
      child: SafeArea(
        top: false,
        minimum: const EdgeInsets.fromLTRB(16, 0, 16, 12),
        child: SizedBox(
          height: 64,
          child: Stack(
            clipBehavior: Clip.none,
            alignment: Alignment.topCenter,
            children: [
              Container(
                decoration: BoxDecoration(
                  gradient: const LinearGradient(
                    begin: Alignment.topLeft,
                    end: Alignment.bottomRight,
                    colors: [AppColors.forestLight, AppColors.forest],
                  ),
                  borderRadius: BorderRadius.circular(32),
                  boxShadow: [BoxShadow(color: AppColors.forest.withValues(alpha: 0.28), blurRadius: 22, offset: const Offset(0, 10))],
                ),
                child: Row(
                  children: [
                    for (var i = 0; i < items.length; i++)
                      Expanded(
                        child: i == cartIndex
                            ? const SizedBox.shrink()
                            : _Stop(icon: items[i].$1, activeIcon: items[i].$2, label: items[i].$3, selected: index == i, dot: i == items.length - 1 && updateWaiting, onTap: () => _select(i)),
                      ),
                  ],
                ),
              ),
              Positioned(
                top: -14,
                child: GestureDetector(
                  onTap: isStaff ? () => _newSale(context) : () => _select(cartIndex),
                  child: AnimatedScale(
                    scale: index == cartIndex ? 1.06 : 1,
                    duration: const Duration(milliseconds: 200),
                    child: Stack(
                      clipBehavior: Clip.none,
                      children: [
                        Container(
                          width: 56,
                          height: 56,
                          decoration: BoxDecoration(
                            color: AppColors.lime,
                            shape: BoxShape.circle,
                            border: Border.all(color: Colors.white, width: 3),
                            boxShadow: [BoxShadow(color: AppColors.forest.withValues(alpha: 0.35), blurRadius: 14, offset: const Offset(0, 6))],
                          ),
                          child: isStaff
                              ? const Icon(Icons.point_of_sale, color: AppColors.forest, size: 26)
                              : Icon(index == cartIndex ? CupertinoIcons.cart_fill : CupertinoIcons.cart, color: AppColors.forest, size: 26),
                        ),
                        if (!isStaff && cart.items.isNotEmpty)
                          Positioned(
                            top: -2,
                            right: -6,
                            child: AnimatedSwitcher(
                              duration: const Duration(milliseconds: 220),
                              transitionBuilder: (child, a) => ScaleTransition(scale: a, child: child),
                              child: Container(
                                key: ValueKey(cart.items.length),
                                constraints: const BoxConstraints(minWidth: 22),
                                height: 22,
                                padding: const EdgeInsets.symmetric(horizontal: 6),
                                decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(11), border: Border.all(color: AppColors.forest, width: 1.5)),
                                child: Center(
                                  child: Text(
                                    localizeDigits('${cart.items.length}', context.isBangla),
                                    style: const TextStyle(color: AppColors.forest, fontSize: 12, fontWeight: FontWeight.w800, height: 1),
                                  ),
                                ),
                              ),
                            ),
                          ),
                      ],
                    ),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  void _select(int i) {
    HapticFeedback.selectionClick();
    onTap(i);
  }

  void _newSale(BuildContext context) {
    HapticFeedback.selectionClick();
    Navigator.of(context).push(MaterialPageRoute(builder: (_) => const CounterSaleScreen()));
  }
}

class _Stop extends StatelessWidget {
  const _Stop({required this.icon, required this.activeIcon, required this.label, required this.selected, required this.onTap, this.dot = false});

  /// A lime dot on the icon: something waits there (an app update on More).
  final bool dot;
  final IconData icon;
  final IconData activeIcon;
  final String label;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      behavior: HitTestBehavior.opaque,
      onTap: onTap,
      child: Center(
        child: AnimatedContainer(
          duration: const Duration(milliseconds: 220),
          curve: Curves.easeOutCubic,
          padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
          decoration: BoxDecoration(
            color: selected ? Colors.white.withValues(alpha: 0.16) : Colors.transparent,
            borderRadius: BorderRadius.circular(18),
          ),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Stack(
                clipBehavior: Clip.none,
                children: [
                  Icon(selected ? activeIcon : icon, color: selected ? Colors.white : Colors.white.withValues(alpha: 0.7), size: 22),
                  if (dot)
                    Positioned(
                      top: -1,
                      right: -3,
                      child: Container(
                        width: 10,
                        height: 10,
                        decoration: BoxDecoration(color: AppColors.lime, shape: BoxShape.circle, border: Border.all(color: AppColors.forest, width: 1.5)),
                      ),
                    ),
                ],
              ),
              const SizedBox(height: 2),
              Text(
                label,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: TextStyle(color: selected ? Colors.white : Colors.white.withValues(alpha: 0.7), fontSize: 10.5, fontWeight: selected ? FontWeight.w700 : FontWeight.w500, height: 1.1),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
