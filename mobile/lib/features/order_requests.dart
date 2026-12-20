import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/l10n.dart';
import '../core/theme.dart';
import '../models/catalog.dart';
import '../models/commerce.dart';
import 'adjust_order_screen.dart';
import 'shop_widgets.dart';

/// The shopper's asks, shared by the bag and checkout so nothing typed in one is lost in the other.
final askTheShopProvider = Provider<AskTheShopController>((ref) {
  final controller = AskTheShopController();
  ref.onDispose(controller.dispose);
  return controller;
});

/// What the customer is asking for, row by row, until the order is sent.
class AskTheShopController extends ChangeNotifier {
  final List<AskRow> rows = [];

  bool get isEmpty => requests.isEmpty;

  /// The rows that say something, ready for the server.
  List<Map<String, dynamic>> get requests => [
        for (final r in rows)
          if (r.name.text.trim().isNotEmpty) {'name': r.name.text.trim(), 'quantity': r.quantity},
      ];

  void add() {
    rows.add(AskRow()..name.addListener(notifyListeners));
    notifyListeners();
  }

  void remove(AskRow row) {
    rows.remove(row);
    notifyListeners();
    // Its field is still on screen until the next frame; let it let go first.
    WidgetsBinding.instance.addPostFrameCallback((_) => row.name.dispose());
  }

  /// The order went: start the next one with an empty list.
  void clear() {
    final gone = List.of(rows);
    rows.clear();
    notifyListeners();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      for (final row in gone) {
        row.name.dispose();
      }
    });
  }

  void setQuantity(AskRow row, int quantity) {
    row.quantity = quantity.clamp(1, 999);
    notifyListeners();
  }

  @override
  void dispose() {
    for (final r in rows) {
      r.name.dispose();
    }
    super.dispose();
  }
}

class AskRow {
  final name = TextEditingController();
  int quantity = 1;
}

/// "Can't find something? Ask the shop" - one line until it is used, then a row per thing asked for.
class AskTheShop extends StatelessWidget {
  const AskTheShop({super.key, required this.controller});

  final AskTheShopController controller;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;

    return ListenableBuilder(
      listenable: controller,
      builder: (context, _) => Card(
        child: AnimatedSize(
          duration: const Duration(milliseconds: 220),
          curve: Curves.easeOutCubic,
          alignment: Alignment.topCenter,
          child: controller.rows.isEmpty
              ? ListTile(
                  leading: const CircleAvatar(radius: 18, backgroundColor: AppColors.limeSoft, child: Icon(Icons.add_comment_outlined, color: AppColors.forest, size: 20)),
                  title: Text(l10n.askTheShop, style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700, fontSize: 15)),
                  subtitle: Text(l10n.askTheShopHint, style: const TextStyle(color: AppColors.muted, fontSize: 13)),
                  trailing: const Icon(Icons.add, color: AppColors.forest),
                  onTap: controller.add,
                )
              : Padding(
                  padding: const EdgeInsets.fromLTRB(16, 12, 8, 4),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(l10n.askTheShop, style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 15)),
                      Padding(
                        padding: const EdgeInsets.only(right: 8, top: 2, bottom: 6),
                        child: Text(l10n.askTheShopHint, style: const TextStyle(color: AppColors.muted, fontSize: 13)),
                      ),
                      for (final row in controller.rows)
                        Padding(
                          key: ObjectKey(row),
                          padding: const EdgeInsets.symmetric(vertical: 4),
                          child: Row(
                            children: [
                              Expanded(
                                child: TextField(
                                  controller: row.name,
                                  autofocus: row == controller.rows.last && row.name.text.isEmpty,
                                  maxLength: 200,
                                  textCapitalization: TextCapitalization.sentences,
                                  decoration: InputDecoration(hintText: l10n.askItemName, isDense: true, counterText: ''),
                                ),
                              ),
                              const SizedBox(width: 6),
                              QuantityStepper(
                                value: row.quantity.toDouble(),
                                bangla: bangla,
                                onChanged: (q) => controller.setQuantity(row, q.round()),
                              ),
                              IconButton(
                                tooltip: l10n.remove,
                                icon: const Icon(Icons.close, size: 20, color: AppColors.muted),
                                onPressed: () => controller.remove(row),
                              ),
                            ],
                          ),
                        ),
                      if (controller.rows.length < 20)
                        TextButton.icon(
                          onPressed: controller.add,
                          icon: const Icon(Icons.add, size: 18),
                          label: Text(l10n.askAnother),
                          style: TextButton.styleFrom(foregroundColor: AppColors.forest),
                        ),
                    ],
                  ),
                ),
        ),
      ),
    );
  }
}

/// A small − n + control, the same shape everywhere quantities are set.
class QuantityStepper extends StatelessWidget {
  const QuantityStepper({super.key, required this.value, required this.bangla, required this.onChanged, this.min = 1});

  final double value;
  final bool bangla;
  final ValueChanged<double> onChanged;
  final double min;

  @override
  Widget build(BuildContext context) => Container(
        height: 36,
        decoration: BoxDecoration(color: AppColors.forest, borderRadius: BorderRadius.circular(18)),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            IconButton(
              padding: EdgeInsets.zero,
              constraints: const BoxConstraints(minWidth: 34, minHeight: 36),
              // With min 0 the last step takes the line off, so it says so.
              icon: Icon(min == 0 && value <= 1 ? Icons.delete_outline : Icons.remove, color: Colors.white, size: 18),
              onPressed: value > min ? () => onChanged(value - 1 < min ? min : value - 1) : null,
            ),
            ConstrainedBox(
              constraints: const BoxConstraints(minWidth: 22),
              child: Text(localizeDigits(qtyText(value), bangla), textAlign: TextAlign.center, style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w700)),
            ),
            IconButton(
              padding: EdgeInsets.zero,
              constraints: const BoxConstraints(minWidth: 34, minHeight: 36),
              icon: const Icon(Icons.add, color: AppColors.lime, size: 20),
              onPressed: () => onChanged(value + 1),
            ),
          ],
        ),
      );
}

String qtyText(double q) => q == q.roundToDouble() ? q.toStringAsFixed(0) : q.toStringAsFixed(2);

/// The customer's requests on an order: the customer sees the shop's answer, staff answer them -
/// "Add to order" picks the item and its price, "Not available" is one tap.
class OrderRequestsCard extends StatelessWidget {
  const OrderRequestsCard({super.key, required this.order, required this.isStaff, required this.busy, required this.onAnswer, this.onNotAvailable});

  final Order order;
  final bool isStaff;
  final bool busy;
  final void Function(OrderRequest request) onAnswer;
  final void Function(OrderRequest request)? onNotAvailable;

  static const _amber = Color(0xFFB45309);

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final canAnswer = isStaff && order.canAdjust;
    final waiting = order.requests.where((r) => r.isAsked).length;

    return Card(
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(18),
        side: isStaff && waiting > 0 ? const BorderSide(color: _amber, width: 1.2) : BorderSide.none,
      ),
      child: Padding(
        padding: const EdgeInsets.fromLTRB(16, 14, 16, 10),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                const Icon(Icons.add_comment_outlined, size: 20, color: AppColors.forest),
                const SizedBox(width: 8),
                Expanded(child: Text(isStaff ? l10n.customerAskedFor : l10n.youAskedFor, style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 15, color: AppColors.forest))),
                if (waiting > 0)
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                    decoration: BoxDecoration(color: const Color(0xFFFEF3C7), borderRadius: BorderRadius.circular(10)),
                    child: Text(localizeDigits(l10n.requestsWaiting(waiting), bangla), style: const TextStyle(color: _amber, fontSize: 12, fontWeight: FontWeight.w700)),
                  ),
              ],
            ),
            if (isStaff && waiting > 0 && !order.canAdjust)
              Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Text(l10n.requestsClosed, style: const TextStyle(color: AppColors.muted, fontSize: 12)),
              ),
            const SizedBox(height: 4),
            for (final (i, r) in order.requests.indexed) ...[
              if (i > 0) const Divider(height: 1),
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 10),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Padding(
                          padding: const EdgeInsets.only(top: 1),
                          child: Icon(
                            r.isAdded ? Icons.check_circle : r.isAsked ? Icons.schedule : Icons.remove_circle_outline,
                            size: 20,
                            color: r.isAdded ? AppColors.forest : r.isAsked ? _amber : AppColors.muted,
                          ),
                        ),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              // The whole name - it is the customer's own words, so none of it is cut.
                              Text(r.name, style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 15, height: 1.3)),
                              const SizedBox(height: 2),
                              Text(
                                r.isAdded
                                    ? '${l10n.requestAdded} · ${l10n.quantityTimesPrice(localizeDigits(qtyText(r.addedQuantity ?? r.quantity), bangla), formatMoney(r.rate ?? 0, bangla: bangla))}'
                                    : r.isAsked
                                        ? (isStaff ? l10n.requestNeedsAnswer : l10n.requestWaiting)
                                        : l10n.notAvailable,
                                style: TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: r.isAdded ? AppColors.forest : r.isAsked ? _amber : AppColors.muted),
                              ),
                            ],
                          ),
                        ),
                        const SizedBox(width: 8),
                        Container(
                          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                          decoration: BoxDecoration(color: AppColors.ground, borderRadius: BorderRadius.circular(10)),
                          child: Text('× ${localizeDigits(qtyText(r.quantity), bangla)}', style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 13)),
                        ),
                      ],
                    ),
                    if (canAnswer && r.isAsked) ...[
                      const SizedBox(height: 10),
                      Row(
                        children: [
                          Expanded(
                            child: OutlinedButton(
                              onPressed: busy || onNotAvailable == null ? null : () => onNotAvailable!(r),
                              style: OutlinedButton.styleFrom(
                                minimumSize: const Size(0, 42),
                                foregroundColor: const Color(0xFFB42318),
                                side: const BorderSide(color: Color(0xFFF1C4BF)),
                                shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                              ),
                              child: Text(l10n.notAvailable, maxLines: 1, overflow: TextOverflow.ellipsis),
                            ),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: FilledButton.icon(
                              onPressed: busy ? null : () => onAnswer(r),
                              icon: const Icon(Icons.add, size: 18),
                              label: Text(l10n.addToOrder, maxLines: 1, overflow: TextOverflow.ellipsis),
                              style: FilledButton.styleFrom(
                                minimumSize: const Size(0, 42),
                                textStyle: const TextStyle(fontSize: 14, fontWeight: FontWeight.w700),
                                shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                              ),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ],
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

/// Staff's answer to one request.
class RequestAnswer {
  const RequestAnswer.notAvailable()
      : available = false,
        itemId = null,
        quantity = null,
        rate = null;

  const RequestAnswer.add({required int this.itemId, required double this.quantity, required double this.rate}) : available = true;

  final bool available;
  final int? itemId;
  final double? quantity;
  final double? rate;
}

/// Staff pick the item they found, confirm the quantity and type their price (the shop's price is filled in).
class ResolveRequestSheet extends StatefulWidget {
  const ResolveRequestSheet({super.key, required this.request});

  final OrderRequest request;

  @override
  State<ResolveRequestSheet> createState() => _ResolveRequestSheetState();
}

class _ResolveRequestSheetState extends State<ResolveRequestSheet> {
  Product? _item;
  late double _quantity = widget.request.quantity;
  final _price = TextEditingController();

  @override
  void dispose() {
    _price.dispose();
    super.dispose();
  }

  Future<void> _pick() async {
    final picked = await showModalBottomSheet<Product>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => const ItemPickerSheet(staff: true),
    );
    if (picked == null) return;
    setState(() {
      _item = picked;
      _price.text = qtyText(picked.price);
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final price = double.tryParse(_price.text.trim());
    final ready = _item != null && price != null && price >= 0 && _quantity > 0;

    return Padding(
      padding: EdgeInsets.fromLTRB(20, 0, 20, 20 + MediaQuery.viewInsetsOf(context).bottom),
      child: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text('${widget.request.name} × ${localizeDigits(qtyText(widget.request.quantity), bangla)}', style: Theme.of(context).textTheme.titleLarge),
            const SizedBox(height: 14),
            Card(
              margin: EdgeInsets.zero,
              child: ListTile(
                leading: _item == null
                    ? const Icon(Icons.search, color: AppColors.forest)
                    : ClipRRect(borderRadius: BorderRadius.circular(8), child: SizedBox(width: 40, height: 40, child: ProductImage(url: _item!.imageUrl))),
                title: Text(_item == null ? l10n.pickTheItem : context.pick(_item!.name, _item!.nameBn), maxLines: 1, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w600)),
                trailing: const Icon(Icons.chevron_right),
                onTap: _pick,
              ),
            ),
            const SizedBox(height: 14),
            Row(
              children: [
                Text(l10n.quantity, style: const TextStyle(fontWeight: FontWeight.w600)),
                const Spacer(),
                QuantityStepper(value: _quantity, bangla: bangla, onChanged: (q) => setState(() => _quantity = q)),
              ],
            ),
            const SizedBox(height: 14),
            TextField(
              controller: _price,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              onChanged: (_) => setState(() {}),
              decoration: InputDecoration(labelText: l10n.priceEach, prefixText: '৳ ', isDense: true),
            ),
            if (ready) ...[
              const SizedBox(height: 8),
              Text('${l10n.total}: ${formatMoney(price * _quantity, bangla: bangla)}', style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700)),
            ],
            const SizedBox(height: 18),
            BuyButton(
              label: l10n.addToOrder,
              icon: Icons.check,
              onPressed: ready ? () => Navigator.of(context).pop(RequestAnswer.add(itemId: _item!.itemId, quantity: _quantity, rate: price)) : null,
            ),
            const SizedBox(height: 6),
            TextButton(
              onPressed: () => Navigator.of(context).pop(const RequestAnswer.notAvailable()),
              style: TextButton.styleFrom(foregroundColor: const Color(0xFFB42318)),
              child: Text(l10n.notAvailable),
            ),
          ],
        ),
      ),
    );
  }
}
