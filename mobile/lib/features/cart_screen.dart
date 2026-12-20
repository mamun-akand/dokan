import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/language_toggle.dart';
import '../core/layout.dart';
import '../core/theme.dart';
import '../models/commerce.dart';
import '../state/providers.dart';
import 'checkout_screen.dart';
import 'login_screen.dart';
import 'bottom_bar.dart';
import 'order_requests.dart';
import 'shop_widgets.dart';

class CartScreen extends ConsumerWidget {
  const CartScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final cartAsync = ref.watch(cartProvider);
    final l10n = context.l10n;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.cart),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: ChromeFolder(
        child: cartAsync.when(
          loading: () => const ListSkeleton(),
          error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
          data: (cart) => cart.isEmpty
              ? EmptyState(
                  icon: Icons.shopping_basket_outlined,
                  title: l10n.cartEmpty,
                  hint: l10n.cartEmptyHint,
                  action: FilledButton(onPressed: () => ref.read(homeTabProvider.notifier).go(HomeTab.shop), child: Text(l10n.startShopping)),
                )
              : _CartBody(cart: cart),
        ),
      )),
      bottomNavigationBar: cartAsync.value?.isEmpty ?? true ? null : _CheckoutBar(cart: cartAsync.value!),
    );
  }
}

class _CartBody extends ConsumerWidget {
  const _CartBody({required this.cart});

  final Cart cart;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final summary = cart.summary;
    final blocked = cart.issues.where((i) => i.blocksCheckout).toList();
    final priceChanged = cart.issues.any((i) => !i.blocksCheckout);

    return RefreshIndicator(
      onRefresh: () => ref.read(cartProvider.notifier).refresh(),
      child: ListView(
        padding: const EdgeInsets.fromLTRB(16, 4, 16, BottomBar.clearance),
        children: [
          if (blocked.isNotEmpty) _Notice(icon: Icons.error_outline, text: l10n.fixCartFirst, tone: _Tone.warn),
          if (priceChanged && blocked.isEmpty) _Notice(icon: Icons.info_outline, text: l10n.priceChangedNotice, tone: _Tone.info),
          if (summary.toFreeDelivery case final gap?)
            _Notice(
              icon: Icons.local_shipping_outlined,
              text: l10n.addMoreForFreeDelivery(formatMoney(gap, bangla: bangla)),
              tone: _Tone.lime,
            )
          else if (summary.deliveryCharge == 0 && summary.freeDeliveryAbove != null)
            _Notice(icon: Icons.local_shipping_outlined, text: l10n.freeDelivery, tone: _Tone.lime),
          Card(
            child: Column(
              children: [
                for (var i = 0; i < cart.items.length; i++) ...[
                  if (i > 0) const Divider(indent: 88),
                  _CartLineTile(line: cart.items[i], issues: cart.issuesFor(cart.items[i].cartItemId)),
                ],
              ],
            ),
          ),
          const SizedBox(height: 12),
          // Not on the shelf? Asked here, it goes with the order.
          AskTheShop(controller: ref.watch(askTheShopProvider)),
          const SizedBox(height: 12),
          _CouponCard(cart: cart),
          const SizedBox(height: 12),
          Card(
            child: Padding(
              padding: const EdgeInsets.fromLTRB(18, 14, 18, 14),
              child: Column(
                children: [
                  _Row(
                    label: l10n.subtotal,
                    value: formatMoney(summary.subTotal + summary.lineDiscount, bangla: bangla),
                  ),
                  if (summary.lineDiscount > 0)
                    _Row(
                      label: l10n.discount,
                      value: '- ${formatMoney(summary.lineDiscount, bangla: bangla)}',
                      accent: true,
                    ),
                  if (summary.couponDiscount > 0)
                    _Row(
                      label: '${l10n.coupon} · ${summary.couponCode}',
                      value: '- ${formatMoney(summary.couponDiscount, bangla: bangla)}',
                      accent: true,
                    ),
                  if (summary.taxAmount > 0)
                    _Row(
                      label: l10n.tax,
                      value: formatMoney(summary.taxAmount, bangla: bangla),
                    ),
                  _Row(
                    label: l10n.deliveryFee,
                    value: summary.deliveryCharge == 0 ? l10n.freeDelivery : formatMoney(summary.deliveryCharge, bangla: bangla),
                    accent: summary.deliveryCharge == 0,
                  ),
                  const Divider(height: 20),
                  _Row(
                    label: l10n.total,
                    value: formatMoney(summary.total, bangla: bangla),
                    bold: true,
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _CartLineTile extends ConsumerWidget {
  const _CartLineTile({required this.line, required this.issues});

  final CartLine line;
  final List<CartIssue> issues;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final bangla = context.isBangla;
    final l10n = context.l10n;
    final name = context.pick(line.name, line.nameBn);
    final variant = line.variantName == null ? null : context.pick(line.variantName!, line.variantNameBn);
    final blocking = issues.where((i) => i.blocksCheckout).firstOrNull;

    const meta = TextStyle(color: AppColors.muted, fontSize: 13, height: 1.3);

    return Padding(
      padding: const EdgeInsets.all(12),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          ClipRRect(
            borderRadius: BorderRadius.circular(12),
            child: SizedBox(width: 64, height: 64, child: ProductImage(url: line.imageUrl)),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                ExpandableName(name),
                if (variant != null) Text(variant, style: meta),
                const SizedBox(height: 2),
                Text(l10n.quantityTimesPrice(localizeDigits(_qty(line.quantity), bangla), formatMoney(line.rate, bangla: bangla)), style: meta),
                if (line.promotionName != null && line.discountAmount > 0)
                  Text(
                    '${context.pick(line.promotionName!, line.promotionNameBn)} · -${formatMoney(line.discountAmount, bangla: bangla)}',
                    style: const TextStyle(color: AppColors.forest, fontSize: 13, fontWeight: FontWeight.w600),
                  ),
                if (blocking != null)
                  Padding(
                    padding: const EdgeInsets.only(top: 2),
                    child: Text(
                      blocking.code == 'OutOfStock'
                          ? l10n.outOfStock
                          : blocking.code == 'InsufficientStock'
                          ? l10n.onlyLeft(localizeDigits(_qty(blocking.available ?? 0), bangla))
                          : blocking.message,
                      style: const TextStyle(color: Color(0xFFB42318), fontSize: 13, fontWeight: FontWeight.w600),
                    ),
                  ),
                const SizedBox(height: 8),
                Row(
                  children: [
                    Expanded(
                      child: Text(formatMoney(line.lineTotal, bangla: bangla), style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700, fontSize: 16)),
                    ),
                    AddControl(itemId: line.itemId, variantId: line.variantId, isSellable: true),
                  ],
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  static String _qty(double q) => q == q.roundToDouble() ? q.toStringAsFixed(0) : q.toStringAsFixed(2);
}

class _CouponCard extends ConsumerStatefulWidget {
  const _CouponCard({required this.cart});

  final Cart cart;

  @override
  ConsumerState<_CouponCard> createState() => _CouponCardState();
}

class _CouponCardState extends ConsumerState<_CouponCard> {
  final _code = TextEditingController();
  bool _open = false;
  bool _busy = false;

  @override
  void dispose() {
    _code.dispose();
    super.dispose();
  }

  Future<void> _apply(String? code) async {
    setState(() => _busy = true);
    try {
      await ref.read(cartProvider.notifier).applyCoupon(code);
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final summary = widget.cart.summary;
    final applied = summary.couponDiscount > 0;
    final rejected = summary.couponCode != null && !applied;

    if (applied) {
      return Card(
        child: ListTile(
          leading: const Icon(Icons.local_offer, color: AppColors.forest),
          title: Text(summary.couponCode!, style: const TextStyle(fontWeight: FontWeight.w700)),
          subtitle: Text(
            l10n.youSave(formatMoney(summary.couponDiscount, bangla: context.isBangla)),
            style: const TextStyle(color: AppColors.forest),
          ),
          trailing: TextButton(onPressed: _busy ? null : () => _apply(null), child: Text(l10n.remove)),
        ),
      );
    }

    return Card(
      child: Column(
        children: [
          ListTile(
            leading: const Icon(Icons.local_offer_outlined),
            title: Text(l10n.haveACoupon),
            trailing: Icon(_open ? Icons.expand_less : Icons.expand_more),
            onTap: () => setState(() => _open = !_open),
          ),
          if (_open || rejected)
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Row(
                    children: [
                      Expanded(
                        child: TextField(
                          controller: _code,
                          textCapitalization: TextCapitalization.characters,
                          decoration: InputDecoration(hintText: l10n.couponCode, contentPadding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12)),
                          onSubmitted: (v) => _apply(v),
                        ),
                      ),
                      const SizedBox(width: 10),
                      FilledButton(
                        onPressed: _busy ? null : () => _apply(_code.text),
                        style: FilledButton.styleFrom(minimumSize: const Size(90, 48)),
                        child: Text(l10n.apply),
                      ),
                    ],
                  ),
                  if (rejected && summary.couponMessage != null)
                    Padding(
                      padding: const EdgeInsets.only(top: 8),
                      child: Text(summary.couponMessage!, style: const TextStyle(color: Color(0xFFB42318))),
                    ),
                ],
              ),
            ),
        ],
      ),
    );
  }
}

class _CheckoutBar extends ConsumerWidget {
  const _CheckoutBar({required this.cart});

  final Cart cart;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final guest = ref.watch(authControllerProvider).isGuest;
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final barVisible = !isWide(context) && ref.watch(chromeVisibleProvider);
    final inset = MediaQuery.paddingOf(context).bottom;
    final reserve = barVisible ? math.max(92.0, inset) : inset + 14;

    return Container(
      decoration: const BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.vertical(top: Radius.circular(24)),
        boxShadow: [BoxShadow(color: Color(0x14000000), blurRadius: 16, offset: Offset(0, -4))],
      ),
      padding: const EdgeInsets.fromLTRB(20, 14, 20, 0),
      child: AnimatedPadding(
        duration: const Duration(milliseconds: 260),
        curve: Curves.easeOutCubic,
        padding: EdgeInsets.only(bottom: reserve),
        child: ReadingColumn(child: Row(
          children: [
            Expanded(
              flex: 2,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisSize: MainAxisSize.min,
                children: [
                  Text(l10n.total, style: const TextStyle(color: AppColors.muted, fontSize: 13)),
                  FittedBox(
                    fit: BoxFit.scaleDown,
                    alignment: Alignment.centerLeft,
                    child: Text(formatMoney(cart.summary.total, bangla: bangla), style: const TextStyle(color: AppColors.forest, fontSize: 20, fontWeight: FontWeight.w800)),
                  ),
                  if (cart.summary.savings > 0)
                    Text(
                      l10n.youSave(formatMoney(cart.summary.savings, bangla: bangla)),
                      style: const TextStyle(color: AppColors.forest, fontSize: 12, fontWeight: FontWeight.w600),
                    ),
                ],
              ),
            ),
            const SizedBox(width: 12),
            Expanded(
              flex: 3,
              child: guest
                  ? BuyButton(label: l10n.signInToOrder, icon: Icons.login, onPressed: cart.isEmpty ? null : () => _signInThenCheckout(context, ref))
                  : BuyButton(
                      label: l10n.checkout,
                      icon: Icons.arrow_forward,
                      onPressed: cart.canCheckout ? () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const CheckoutScreen())) : null,
                    ),
            ),
          ],
        )),
      ),
    );
  }
}

Future<void> _signInThenCheckout(BuildContext context, WidgetRef ref) async {
  final ok = await AuthScreen.open(context);
  if (!ok || !context.mounted) return;

  final cart = await ref.read(cartProvider.future);
  if (!context.mounted || !cart.canCheckout) return;

  Navigator.of(context).push(MaterialPageRoute(builder: (_) => const CheckoutScreen()));
}

enum _Tone { warn, info, lime }

class _Notice extends StatelessWidget {
  const _Notice({required this.icon, required this.text, required this.tone});

  final IconData icon;
  final String text;
  final _Tone tone;

  @override
  Widget build(BuildContext context) {
    final (bg, fg) = switch (tone) {
      _Tone.warn => (const Color(0xFFFEE4E2), const Color(0xFFB42318)),
      _Tone.info => (const Color(0xFFE8F1FB), const Color(0xFF1D6FB8)),
      _Tone.lime => (AppColors.limeSoft, AppColors.forest),
    };

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
      decoration: BoxDecoration(color: bg, borderRadius: BorderRadius.circular(14)),
      child: Row(
        children: [
          Icon(icon, color: fg, size: 20),
          const SizedBox(width: 10),
          Expanded(
            child: Text(
              text,
              style: TextStyle(color: fg, fontWeight: FontWeight.w600, fontSize: 14),
            ),
          ),
        ],
      ),
    );
  }
}

class _Row extends StatelessWidget {
  const _Row({required this.label, required this.value, this.bold = false, this.accent = false});

  final String label;
  final String value;
  final bool bold;
  final bool accent;

  @override
  Widget build(BuildContext context) {
    final style = TextStyle(
      fontSize: bold ? 18 : 15,
      fontWeight: bold ? FontWeight.w700 : FontWeight.w500,
      color: accent ? AppColors.forest : (bold ? AppColors.ink : AppColors.muted),
    );

    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 4),
      child: Row(
        children: [
          Expanded(
            child: Text(label, style: style.copyWith(color: bold ? AppColors.ink : AppColors.muted)),
          ),
          Text(value, style: style.copyWith(color: accent ? AppColors.forest : (bold ? AppColors.forest : AppColors.ink))),
        ],
      ),
    );
  }
}
