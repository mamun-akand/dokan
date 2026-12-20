import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/toast.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../models/commerce.dart';
import '../state/providers.dart';
import 'orders_screen.dart';
import 'shop_widgets.dart';

class TodayScreen extends ConsumerWidget {
  const TodayScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final day = ref.watch(daySummaryProvider);
    final sales = ref.watch(salesSummaryProvider);
    final top = ref.watch(topItemsProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.shopToday),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: RefreshIndicator(
        onRefresh: () async {
          ref.invalidate(daySummaryProvider);
          ref.invalidate(salesSummaryProvider);
          ref.invalidate(topItemsProvider);
        },
        child: ListView(
          padding: const EdgeInsets.fromLTRB(16, 4, 16, 32),
          children: [
            day.when(
              loading: () => const Padding(padding: EdgeInsets.all(32), child: Center(child: CircularProgressIndicator())),
              error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
              data: (d) => Column(
                children: [
                  Row(
                    children: [
                      Expanded(child: _Tile(label: l10n.ordersToday, value: localizeDigits('${d.today}', bangla), dark: true)),
                      const SizedBox(width: 12),
                      Expanded(child: _Tile(label: l10n.salesToday, value: formatMoney(d.todayRevenue, bangla: bangla), dark: true)),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: _Tile(
                          label: l10n.awaitingConfirmation,
                          value: localizeDigits('${d.awaitingConfirmation}', bangla),
                          urgent: d.awaitingConfirmation > 0,
                          onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const ShopOrdersScreen(initialStatus: OrderStatuses.pending))),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: _Tile(
                          label: l10n.outOnTheRoad,
                          value: localizeDigits('${d.outForDelivery}', bangla),
                          onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const ShopOrdersScreen(initialStatus: OrderStatuses.outForDelivery))),
                        ),
                      ),
                    ],
                  ),
                  if (d.dueCount > 0) ...[
                    const SizedBox(height: 12),
                    _Tile(
                      label: '${l10n.moneyDue} · ${localizeDigits(l10n.ordersCount(d.dueCount), bangla)}',
                      value: formatMoney(d.dueAmount, bangla: bangla),
                      urgent: true,
                      onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const ShopOrdersScreen(initialDue: true))),
                    ),
                  ],
                ],
              ),
            ),
            const SizedBox(height: 20),
            sales.maybeWhen(
              data: (s) => Card(
                child: ListTile(
                  leading: const Icon(Icons.trending_up, color: AppColors.forest),
                  title: Text(l10n.last30Days, style: const TextStyle(fontWeight: FontWeight.w600)),
                  subtitle: Text('${l10n.ordersCount(s.orders)} · ${l10n.averageOrder} ${formatMoney(s.averageOrder, bangla: bangla)}'),
                  trailing: Text(formatMoney(s.revenue, bangla: bangla), style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700, fontSize: 16)),
                ),
              ),
              orElse: () => const SizedBox.shrink(),
            ),
            const SizedBox(height: 20),
            Padding(
              padding: const EdgeInsets.fromLTRB(4, 0, 4, 8),
              child: Text(l10n.topItems, style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.w700)),
            ),
            top.maybeWhen(
              data: (items) => items.isEmpty
                  ? Card(child: ListTile(title: Text(l10n.noOrdersYet, style: const TextStyle(color: AppColors.muted))))
                  : Card(
                      child: Column(
                        children: [
                          for (var i = 0; i < items.length; i++) ...[
                            if (i > 0) const Divider(height: 1, indent: 72),
                            ListTile(
                              leading: ClipRRect(borderRadius: BorderRadius.circular(10), child: SizedBox(width: 44, height: 44, child: ProductImage(url: items[i].imageUrl))),
                              title: Text(context.pick(items[i].name, items[i].nameBn), maxLines: 1, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w600)),
                              subtitle: Text(localizeDigits('× ${_qty(items[i].quantity)}', bangla)),
                              trailing: Text(formatMoney(items[i].revenue, bangla: bangla), style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700)),
                            ),
                          ],
                        ],
                      ),
                    ),
              orElse: () => const SizedBox.shrink(),
            ),
          ],
        ),
      )),
    );
  }

  static String _qty(double q) => q == q.roundToDouble() ? q.toStringAsFixed(0) : q.toStringAsFixed(2);
}

class _Tile extends StatelessWidget {
  const _Tile({required this.label, required this.value, this.dark = false, this.urgent = false, this.onTap});

  final String label;
  final String value;
  final bool dark;
  final bool urgent;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final bg = dark ? AppColors.forest : (urgent ? AppColors.lime : Colors.white);
    final fg = dark ? Colors.white : AppColors.forest;

    return Material(
      color: bg,
      borderRadius: BorderRadius.circular(18),
      child: InkWell(
        borderRadius: BorderRadius.circular(18),
        onTap: onTap,
        child: Padding(
          padding: const EdgeInsets.fromLTRB(16, 14, 16, 14),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(label, style: TextStyle(color: dark ? Colors.white70 : AppColors.muted, fontSize: 12, fontWeight: FontWeight.w600)),
              const SizedBox(height: 4),
              Row(
                children: [
                  Expanded(child: Text(value, style: TextStyle(color: fg, fontSize: 24, fontWeight: FontWeight.w700))),
                  if (onTap != null) Icon(Icons.chevron_right, color: fg.withValues(alpha: 0.6)),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class StockScreen extends ConsumerStatefulWidget {
  const StockScreen({super.key});

  @override
  ConsumerState<StockScreen> createState() => _StockScreenState();
}

class _StockScreenState extends ConsumerState<StockScreen> {
  bool _lowOnly = true;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final stock = ref.watch(stockProvider(_lowOnly));
    final canAdjust = ref.watch(authControllerProvider).session?.can('inventory.adjust') ?? false;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.stock),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 0, 16, 8),
            child: Row(
              children: [
                for (final (low, label) in [(true, l10n.lowStock), (false, l10n.allStock)])
                  Padding(
                    padding: const EdgeInsets.only(right: 8),
                    child: ChoiceChip(
                      label: Text(label),
                      selected: _lowOnly == low,
                      showCheckmark: false,
                      selectedColor: AppColors.forest,
                      backgroundColor: Colors.white,
                      labelStyle: TextStyle(color: _lowOnly == low ? Colors.white : AppColors.ink, fontWeight: FontWeight.w500),
                      onSelected: (_) => setState(() => _lowOnly = low),
                    ),
                  ),
              ],
            ),
          ),
          Expanded(
            child: stock.when(
              loading: () => const ListSkeleton(),
              error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
              data: (page) => page.items.isEmpty
                  ? EmptyState(icon: Icons.inventory_2_outlined, title: _lowOnly ? l10n.allStock : l10n.noStockYet)
                  : RefreshIndicator(
                      onRefresh: () async => ref.invalidate(stockProvider(_lowOnly)),
                      child: ListView.separated(
                        padding: const EdgeInsets.fromLTRB(16, 4, 16, 24),
                        itemCount: page.items.length,
                        separatorBuilder: (_, _) => const SizedBox(height: 8),
                        itemBuilder: (context, i) => _StockTile(
                          level: page.items[i],
                          onTap: canAdjust ? () => _adjust(page.items[i]) : null,
                        ),
                      ),
                    ),
            ),
          ),
        ],
      )),
    );
  }

  Future<void> _adjust(StockLevel level) async {
    final changed = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => _AdjustSheet(level: level),
    );

    if (changed == true) {
      ref.invalidate(stockProvider(true));
      ref.invalidate(stockProvider(false));
    }
  }
}

class _StockTile extends StatelessWidget {
  const _StockTile({required this.level, required this.onTap});

  final StockLevel level;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final bangla = context.isBangla;
    final l10n = context.l10n;
    final name = context.pick(level.itemName, level.itemNameBn);
    final variant = level.variantName == null ? null : context.pick(level.variantName!, level.variantNameBn);
    final unit = level.unitShortName == null ? '' : ' ${context.pick(level.unitShortName!, level.unitShortNameBn)}';
    final color = level.isOut ? const Color(0xFFB42318) : (level.isLow ? const Color(0xFFB45309) : AppColors.forest);

    return Card(
      child: ListTile(
        onTap: onTap,
        title: Text(variant ?? name, maxLines: 1, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Text('${context.pick(level.warehouseName, level.warehouseNameBn)} · ${l10n.reorderAt(localizeDigits(_qty(level.reorderLevel), bangla))}'),
        trailing: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          crossAxisAlignment: CrossAxisAlignment.end,
          children: [
            Text(localizeDigits('${_qty(level.available)}$unit', bangla), style: TextStyle(color: color, fontWeight: FontWeight.w700, fontSize: 18)),
            if (level.isOut) Text(l10n.outOfStock, style: TextStyle(color: color, fontSize: 11, fontWeight: FontWeight.w600)),
          ],
        ),
      ),
    );
  }

  static String _qty(double q) => q == q.roundToDouble() ? q.toStringAsFixed(0) : q.toStringAsFixed(2);
}

class _AdjustSheet extends ConsumerStatefulWidget {
  const _AdjustSheet({required this.level});

  final StockLevel level;

  @override
  ConsumerState<_AdjustSheet> createState() => _AdjustSheetState();
}

class _AdjustSheetState extends ConsumerState<_AdjustSheet> {
  bool _increase = true;
  final _quantity = TextEditingController();
  final _reason = TextEditingController();
  bool _busy = false;

  String _suggested = '';

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (_suggested.isEmpty) _suggest();
  }

  void _suggest() {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final now = DateTime.now();
    final next = _increase
        ? l10n.reasonNewPurchase(localizeDigits('${formatWhen(now, bangla: bangla, withTime: false)} ${now.year}', bangla))
        : l10n.reasonShopSold;
    if (_reason.text.trim().isEmpty || _reason.text == _suggested) _reason.text = next;
    _suggested = next;
  }

  @override
  void dispose() {
    _quantity.dispose();
    _reason.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    final quantity = double.tryParse(_quantity.text.trim());
    if (quantity == null || quantity <= 0 || _reason.text.trim().isEmpty) return;

    setState(() => _busy = true);
    try {
      await ref.read(shopServiceProvider).adjust(
            warehouseId: widget.level.warehouseId,
            itemId: widget.level.itemId,
            variantId: widget.level.variantId,
            quantity: quantity,
            increase: _increase,
            reason: _reason.text.trim(),
          );
      if (mounted) {
        showToast(title: context.l10n.stockUpdated, icon: Icons.inventory_2_outlined);
        Navigator.of(context).pop(true);
      }
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final name = context.pick(widget.level.itemName, widget.level.itemNameBn);

    return Padding(
      padding: EdgeInsets.fromLTRB(20, 0, 20, MediaQuery.of(context).viewInsets.bottom + 20),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(
            children: [
              Expanded(child: Text(l10n.adjustStock, style: Theme.of(context).textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w700))),
              const SheetClose(),
            ],
          ),
          Text(name, style: const TextStyle(color: AppColors.muted)),
          const SizedBox(height: 16),
          Row(
            children: [
              for (final (inc, label, icon) in [(true, l10n.addStock, Icons.add), (false, l10n.removeStock, Icons.remove)])
                Padding(
                  padding: const EdgeInsets.only(right: 8),
                  child: ChoiceChip(
                    avatar: Icon(icon, size: 16, color: _increase == inc ? Colors.white : AppColors.ink),
                    label: Text(label),
                    selected: _increase == inc,
                    showCheckmark: false,
                    selectedColor: AppColors.forest,
                    labelStyle: TextStyle(color: _increase == inc ? Colors.white : AppColors.ink),
                    onSelected: (_) => setState(() {
                      _increase = inc;
                      _suggest();
                    }),
                  ),
                ),
            ],
          ),
          const SizedBox(height: 12),
          TextField(controller: _quantity, keyboardType: const TextInputType.numberWithOptions(decimal: true), decoration: InputDecoration(label: requiredLabel(l10n.quantity)), autofocus: true),
          const SizedBox(height: 12),
          TextField(controller: _reason, decoration: InputDecoration(label: requiredLabel(l10n.reason), hintText: l10n.reasonHint), onSubmitted: (_) => _save()),
          const SizedBox(height: 20),
          BuyButton(label: l10n.adjustStock, busy: _busy, onPressed: _save),
        ],
      ),
    );
  }
}
