import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api_exception.dart';
import '../../core/l10n.dart';
import '../../core/layout.dart';
import '../../core/toast.dart';
import '../../core/language_toggle.dart';
import '../../core/theme.dart';
import '../../models/catalog.dart';
import '../../state/providers.dart';
import '../shop_widgets.dart';

class OpeningStockScreen extends ConsumerStatefulWidget {
  const OpeningStockScreen({super.key});

  @override
  ConsumerState<OpeningStockScreen> createState() => _OpeningStockScreenState();
}

class _Line {
  _Line(this.product) : quantity = TextEditingController(), rate = TextEditingController(text: product.price.toStringAsFixed(0));

  final Product product;
  final TextEditingController quantity;
  final TextEditingController rate;
}

class _OpeningStockScreenState extends ConsumerState<OpeningStockScreen> {
  int? _warehouseId;
  final _lines = <_Line>[];
  bool _busy = false;

  @override
  void dispose() {
    for (final l in _lines) {
      l.quantity.dispose();
      l.rate.dispose();
    }
    super.dispose();
  }

  Future<void> _addLine() async {
    final product = await showModalBottomSheet<Product>(context: context, isScrollControlled: true, showDragHandle: true, builder: (_) => const _PickItemSheet());
    if (product == null || _lines.any((l) => l.product.itemId == product.itemId)) return;
    setState(() => _lines.add(_Line(product)));
  }

  Future<void> _post() async {
    final l10n = context.l10n;
    final lines = [
      for (final l in _lines)
        if ((double.tryParse(l.quantity.text.trim()) ?? 0) > 0)
          {'itemId': l.product.itemId, 'variantId': 0, 'quantity': double.parse(l.quantity.text.trim()), 'rate': double.tryParse(l.rate.text.trim()) ?? 0},
    ];
    if (_warehouseId == null || lines.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(l10n.nothingToPost)));
      return;
    }
    setState(() => _busy = true);
    try {
      await ref.read(adminServiceProvider).openingStock(warehouseId: _warehouseId!, lines: lines);
      if (!mounted) return;
      ref.invalidate(stockProvider);
      ref.invalidate(setupCountsProvider);
      showToast(title: l10n.openingStockPosted, icon: Icons.inventory_2_outlined);
      Navigator.of(context).pop();
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error.localized(context))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final warehouses = ref.watch(warehousesProvider(null));
    final list = warehouses.value?.items ?? const [];
    if (_warehouseId == null && list.isNotEmpty) {
      _warehouseId = (list.where((w) => w.isDefault).firstOrNull ?? list.first).warehouseId;
    }

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.openingStock),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: ListView(
        padding: const EdgeInsets.fromLTRB(16, 8, 16, 120),
        children: [
          Text(l10n.openingStockHint, style: const TextStyle(color: AppColors.muted)),
          const SizedBox(height: 12),
          DropdownButtonFormField<int>(
            initialValue: _warehouseId,
            decoration: InputDecoration(label: requiredLabel(l10n.warehouse)),
            items: [for (final w in list) DropdownMenuItem(value: w.warehouseId, child: Text('${context.pick(w.name, w.nameBn)} · ${context.pick(w.branchName, w.branchNameBn)}'))],
            onChanged: (v) => setState(() => _warehouseId = v),
          ),
          const SizedBox(height: 16),
          for (final line in _lines)
            Card(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(12, 10, 4, 10),
                child: Row(
                  children: [
                    Expanded(child: Text(context.pick(line.product.name, line.product.nameBn), maxLines: 2, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w600))),
                    const SizedBox(width: 8),
                    SizedBox(width: 72, child: TextField(controller: line.quantity, keyboardType: const TextInputType.numberWithOptions(decimal: true), decoration: InputDecoration(labelText: l10n.quantity, isDense: true))),
                    const SizedBox(width: 8),
                    SizedBox(width: 72, child: TextField(controller: line.rate, keyboardType: const TextInputType.numberWithOptions(decimal: true), decoration: InputDecoration(labelText: l10n.rate, isDense: true))),
                    IconButton(icon: const Icon(Icons.close, size: 18, color: AppColors.muted), onPressed: () => setState(() => _lines.remove(line))),
                  ],
                ),
              ),
            ),
          OutlinedButton.icon(
            onPressed: _addLine,
            icon: const Icon(Icons.add),
            label: Text(l10n.addLine),
            style: OutlinedButton.styleFrom(minimumSize: const Size.fromHeight(48), foregroundColor: AppColors.forest, side: const BorderSide(color: AppColors.forest), shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14))),
          ),
        ],
      )),
      bottomNavigationBar: Container(
        color: Colors.white,
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 0),
        child: ReadingColumn(child: SafeArea(
          top: false,
          minimum: const EdgeInsets.only(bottom: 12),
          child: BuyButton(label: l10n.postOpeningStock, icon: Icons.check, busy: _busy, onPressed: _lines.isEmpty ? null : _post),
        )),
      ),
    );
  }
}

class _PickItemSheet extends ConsumerStatefulWidget {
  const _PickItemSheet();

  @override
  ConsumerState<_PickItemSheet> createState() => _PickItemSheetState();
}

class _PickItemSheetState extends ConsumerState<_PickItemSheet> {
  String _term = '';

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final items = ref.watch(adminItemsProvider((search: _term, isActive: null, hasBarcode: null)));

    return Padding(
      padding: EdgeInsets.only(bottom: MediaQuery.viewInsetsOf(context).bottom),
      child: SizedBox(
        height: MediaQuery.sizeOf(context).height * 0.7,
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 0, 8, 8),
              child: Row(
                children: [
                  Expanded(
                    child: TextField(
                      autofocus: true,
                      onChanged: (v) => setState(() => _term = v.trim()),
                      decoration: InputDecoration(hintText: l10n.searchItems, prefixIcon: const Icon(Icons.search), isDense: true),
                    ),
                  ),
                  const SheetClose(),
                ],
              ),
            ),
            Expanded(
              child: items.when(
                loading: () => const ListSkeleton(),
                error: (e, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, e)),
                data: (page) => ScrollingListView<Product>(
                  items: page.items,
                  hasMore: page.hasMore,
                  moreFailed: page.moreFailed,
                  onLoadMore: () => ref.read(adminItemsProvider((search: _term, isActive: null, hasBarcode: null)).notifier).loadMore(),
                  padding: const EdgeInsets.only(bottom: 16),
                  spacing: 0,
                  itemBuilder: (context, p) => ListTile(
                    leading: ClipRRect(borderRadius: BorderRadius.circular(8), child: SizedBox(width: 40, height: 40, child: ProductImage(url: p.imageUrl))),
                    title: Text(context.pick(p.name, p.nameBn)),
                    subtitle: Text(p.code),
                    onTap: () => Navigator.of(context).pop(p),
                  ),
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
