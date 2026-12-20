import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/toast.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../models/branch.dart';
import '../models/catalog.dart';
import '../models/commerce.dart';
import '../state/providers.dart';
import 'order_requests.dart';
import 'shop_widgets.dart';

/// Staff set what will really be delivered; with [asCustomer], the customer changes their own order
/// before the shop accepts it (and can ask for things the shop does not list).
class AdjustOrderScreen extends ConsumerStatefulWidget {
  const AdjustOrderScreen({super.key, required this.order, this.asCustomer = false});

  final Order order;
  final bool asCustomer;

  @override
  ConsumerState<AdjustOrderScreen> createState() => _AdjustOrderScreenState();
}

class _Line {
  _Line({required this.itemId, required this.variantId, required this.name, required this.nameBn, required this.imageUrl, required this.rate, required this.quantity, required this.original, this.isNew = false});

  final int itemId;
  final int variantId;
  final String name;
  final String? nameBn;
  final String? imageUrl;
  final double rate;
  double quantity;
  final double original;
  final bool isNew;
}

class _AdjustOrderScreenState extends ConsumerState<AdjustOrderScreen> {
  late final List<_Line> _lines = [
    for (final r in widget.order.rows)
      _Line(itemId: r.itemId, variantId: r.variantId, name: r.itemName, nameBn: r.itemNameBn, imageUrl: r.imageUrl, rate: r.rate, quantity: r.quantity, original: r.quantity),
  ];
  final _reason = TextEditingController();
  final _asks = AskTheShopController();
  bool _busy = false;

  @override
  void initState() {
    super.initState();
    _asks.addListener(_refresh);
  }

  void _refresh() => setState(() {});

  @override
  void dispose() {
    _reason.dispose();
    _asks.dispose();
    super.dispose();
  }

  bool get _changed => _lines.any((l) => l.isNew || l.quantity != l.original) || !_asks.isEmpty;

  Future<void> _save() async {
    setState(() => _busy = true);
    try {
      final lines = [for (final l in _lines) {'itemId': l.itemId, 'variantId': l.variantId, 'quantity': l.quantity}];
      final service = ref.read(orderServiceProvider);
      final updated = widget.asCustomer
          ? await service.editMine(widget.order.headerId, lines, requests: _asks.requests)
          : await service.adjust(widget.order.headerId, lines, reason: _reason.text.trim().isEmpty ? null : _reason.text.trim());
      await ref.ordersChanged(updated: updated);
      ref.invalidate(orderProvider(widget.order.headerId));
      if (mounted) {
        showToast(title: widget.asCustomer ? context.l10n.orderUpdated : context.l10n.deliveryAdjusted);
        Navigator.of(context).pop(true);
      }
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _addItem() async {
    final picked = await showModalBottomSheet<Product>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => ItemPickerSheet(staff: !widget.asCustomer),
    );

    if (picked == null) return;

    setState(() {
      final existing = _lines.where((l) => l.itemId == picked.itemId && l.variantId == 0).firstOrNull;
      if (existing != null) {
        existing.quantity += 1;
      } else {
        _lines.add(_Line(itemId: picked.itemId, variantId: 0, name: picked.name, nameBn: picked.nameBn, imageUrl: picked.imageUrl, rate: picked.price, quantity: 1, original: 0, isNew: true));
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final order = widget.order;

    return Scaffold(
      appBar: AppBar(
        title: Text(widget.asCustomer ? l10n.changeItems : l10n.adjustItems),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: ListView(
        padding: const EdgeInsets.fromLTRB(16, 4, 16, 24),
        children: [
          Text(widget.asCustomer ? l10n.changeItemsHint : l10n.adjustItemsHint, style: const TextStyle(color: AppColors.muted)),
          const SizedBox(height: 12),
          if (order.notes != null && !widget.asCustomer) ...[
            _NoteCard(note: order.notes!, phone: order.shippingPhone),
            const SizedBox(height: 12),
          ],
          Card(
            child: Column(
              children: [
                for (var i = 0; i < _lines.length; i++) ...[
                  if (i > 0) const Divider(height: 1, indent: 76),
                  _LineTile(
                    line: _lines[i],
                    onChanged: (q) => setState(() => _lines[i].quantity = q),
                    onRemoveNew: _lines[i].isNew ? () => setState(() => _lines.removeAt(i)) : null,
                  ),
                ],
                const Divider(height: 1),
                ListTile(
                  leading: const Icon(Icons.add, color: AppColors.forest),
                  title: Text(l10n.addItem, style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w600)),
                  onTap: _addItem,
                ),
              ],
            ),
          ),
          const SizedBox(height: 16),
          if (widget.asCustomer)
            AskTheShop(controller: _asks)
          else
            TextField(
              controller: _reason,
              maxLines: 2,
              decoration: InputDecoration(labelText: l10n.whatWasAgreed, hintText: l10n.whatWasAgreedHint),
            ),
          const SizedBox(height: 8),
          Text(
            '${l10n.total}: ${formatMoney(_lines.fold(0.0, (s, l) => s + l.quantity * l.rate), bangla: bangla)} + ${l10n.deliveryFee.toLowerCase()}',
            style: const TextStyle(color: AppColors.muted, fontSize: 12),
          ),
        ],
      )),
      bottomNavigationBar: Container(
        color: Colors.white,
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 0),
        child: ReadingColumn(child: SafeArea(
          top: false,
          minimum: const EdgeInsets.only(bottom: 12),
          child: BuyButton(label: widget.asCustomer ? l10n.saveChanges : l10n.saveDelivery, icon: Icons.check, busy: _busy, onPressed: _changed && _lines.any((l) => l.quantity > 0) ? _save : null),
        )),
      ),
    );
  }
}

class _NoteCard extends StatelessWidget {
  const _NoteCard({required this.note, required this.phone});

  final String note;
  final String phone;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;

    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(color: AppColors.limeSoft, borderRadius: BorderRadius.circular(16)),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Icon(Icons.sticky_note_2_outlined, color: AppColors.forest),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(l10n.customerNote, style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700, fontSize: 12)),
                const SizedBox(height: 2),
                Text(note, style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w600)),
                const SizedBox(height: 4),
                Text('${l10n.phone}: ${localizeDigits(phone, context.isBangla)}', style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w600)),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _LineTile extends StatelessWidget {
  const _LineTile({required this.line, required this.onChanged, required this.onRemoveNew});

  final _Line line;
  final ValueChanged<double> onChanged;
  final VoidCallback? onRemoveNew;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final removed = line.quantity <= 0;
    final short = !removed && !line.isNew && line.quantity < line.original;

    return ListTile(
      leading: Opacity(
        opacity: removed ? 0.4 : 1,
        child: ClipRRect(borderRadius: BorderRadius.circular(10), child: SizedBox(width: 48, height: 48, child: ProductImage(url: line.imageUrl))),
      ),
      title: Text(
        context.pick(line.name, line.nameBn),
        maxLines: 1,
        overflow: TextOverflow.ellipsis,
        style: TextStyle(fontWeight: FontWeight.w600, decoration: removed ? TextDecoration.lineThrough : null, color: removed ? AppColors.muted : AppColors.ink),
      ),
      subtitle: Text(
        removed
            ? l10n.willBeRemoved
            : line.isNew
                ? '${l10n.addedAtTodaysPrice} · ${formatMoney(line.rate, bangla: bangla)}'
                : short
                    ? '${localizeDigits(_q(line.original), bangla)} → ${localizeDigits(_q(line.quantity), bangla)}'
                    : formatMoney(line.rate, bangla: bangla),
        style: TextStyle(color: removed || short ? const Color(0xFFB45309) : AppColors.muted, fontWeight: removed || short ? FontWeight.w600 : FontWeight.w400),
      ),
      trailing: Container(
        height: 36,
        decoration: BoxDecoration(color: AppColors.forest, borderRadius: BorderRadius.circular(18)),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            IconButton(
              padding: EdgeInsets.zero,
              constraints: const BoxConstraints(minWidth: 36, minHeight: 36),
              icon: Icon(line.quantity <= 1 ? Icons.delete_outline : Icons.remove, color: Colors.white, size: 18),
              onPressed: removed ? null : () => (line.isNew && line.quantity <= 1 ? onRemoveNew : () => onChanged(line.quantity - 1))?.call(),
            ),
            ConstrainedBox(
              constraints: const BoxConstraints(minWidth: 24),
              child: Text(localizeDigits(_q(line.quantity), bangla), textAlign: TextAlign.center, style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w700)),
            ),
            IconButton(
              padding: EdgeInsets.zero,
              constraints: const BoxConstraints(minWidth: 36, minHeight: 36),
              icon: const Icon(Icons.add, color: AppColors.lime, size: 20),
              onPressed: () => onChanged(line.quantity + 1),
            ),
          ],
        ),
      ),
    );
  }

  static String _q(double q) => q == q.roundToDouble() ? q.toStringAsFixed(0) : q.toStringAsFixed(2);
}

/// Search the shop and pick one item. Staff see every active item (in-store only too), customers what is sold online.
class ItemPickerSheet extends ConsumerStatefulWidget {
  const ItemPickerSheet({super.key, this.staff = false});

  final bool staff;

  @override
  ConsumerState<ItemPickerSheet> createState() => _ItemPickerState();
}

class _ItemPickerState extends ConsumerState<ItemPickerSheet> {
  final _search = TextEditingController();
  Timer? _debounce;
  String _term = '';

  @override
  void dispose() {
    _debounce?.cancel();
    _search.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;

    return Padding(
      padding: EdgeInsets.fromLTRB(16, 0, 16, MediaQuery.of(context).viewInsets.bottom),
      child: SizedBox(
        height: MediaQuery.of(context).size.height * 0.7,
        child: Column(
          children: [
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _search,
                    autofocus: true,
                    decoration: InputDecoration(hintText: l10n.searchToAdd, prefixIcon: const Icon(Icons.search)),
                    onChanged: (v) {
                      _debounce?.cancel();
                      _debounce = Timer(const Duration(milliseconds: 300), () => setState(() => _term = v.trim()));
                    },
                  ),
                ),
                const SheetClose(),
              ],
            ),
            const SizedBox(height: 8),
            Expanded(
              child: FutureBuilder<Paged<Product>>(
                future: widget.staff ? ref.read(adminServiceProvider).items(search: _term, isActive: true, pageSize: 30) : ref.read(catalogServiceProvider).items(search: _term),
                builder: (context, snapshot) {
                  final items = snapshot.data?.items.where((p) => !p.hasVariant && p.isActive).toList() ?? const <Product>[];
                  if (snapshot.connectionState != ConnectionState.done) return const Center(child: CircularProgressIndicator());
                  return ListView.builder(
                    itemCount: items.length,
                    itemBuilder: (context, i) => ListTile(
                      leading: ClipRRect(borderRadius: BorderRadius.circular(10), child: SizedBox(width: 44, height: 44, child: ProductImage(url: items[i].imageUrl))),
                      title: Text(context.pick(items[i].name, items[i].nameBn), maxLines: 1, overflow: TextOverflow.ellipsis),
                      trailing: Text(formatMoney(items[i].price, bangla: bangla), style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700)),
                      onTap: () => Navigator.of(context).pop(items[i]),
                    ),
                  );
                },
              ),
            ),
          ],
        ),
      ),
    );
  }
}
