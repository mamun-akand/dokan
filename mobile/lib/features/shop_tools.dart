import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/theme.dart';
import '../core/toast.dart';
import '../models/catalog.dart';
import '../state/providers.dart';
import 'setup/item_editor_screen.dart';
import 'setup/scan_screen.dart';

/// What a shop hand needs while standing in the aisle with the shop's own app open: take an item
/// off the shelf or put it back, give it the barcode on the packet, or open it in full (MRP, price...).
/// Nobody else sees this row.
class ShopTools extends ConsumerStatefulWidget {
  const ShopTools({super.key, required this.product});

  final Product product;

  @override
  ConsumerState<ShopTools> createState() => _ShopToolsState();
}

class _ShopToolsState extends ConsumerState<ShopTools> {
  bool _busy = false;

  /// Set once this screen changes it, so the row shows the new state without waiting for a refetch.
  bool? _active;

  Future<void> _run(Future<void> Function() work) async {
    if (_busy) return;
    setState(() => _busy = true);
    try {
      await work();
      shelfChanged(ref);
    } on ApiException catch (error) {
      if (mounted) showToast(title: error.localized(context), icon: Icons.block);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _setActive(bool on) => _run(() async {
        await ref.read(adminServiceProvider).setItemActive(widget.product.itemId, on);
        if (!mounted) return;
        setState(() => _active = on);
        showToast(title: on ? context.l10n.itemActive : context.l10n.itemInactive, icon: on ? Icons.check_circle_outline : Icons.pause_circle_outline);
      });

  Future<void> _scanBarcode() async {
    final code = await ScanScreen.scan(context);
    if (code == null) return;

    await _run(() async {
      await ref.read(adminServiceProvider).setItemBarcode(widget.product.itemId, code);
      if (!mounted) return;
      ref.invalidate(productDetailProvider(widget.product.itemId));
      showToast(title: code, icon: Icons.qr_code_2);
    });
  }

  /// The whole item: barcode, MRP, prices, picture. The shelf and this page pick up what was saved.
  Future<void> _edit() async {
    await Navigator.of(context).push(MaterialPageRoute(builder: (_) => ItemEditorScreen(itemId: widget.product.itemId)));
    if (!mounted) return;
    itemsChanged(ref);
    ref.invalidate(productDetailProvider(widget.product.itemId));
  }

  @override
  Widget build(BuildContext context) {
    final session = ref.watch(authControllerProvider).session;
    if (!(session?.can('item.update') ?? false)) return const SizedBox.shrink();

    final l10n = context.l10n;
    final detail = ref.watch(productDetailProvider(widget.product.itemId)).value;
    final barcode = detail?.barcode;
    final active = _active ?? widget.product.isActive;

    return Container(
      margin: const EdgeInsets.only(top: 14),
      padding: const EdgeInsets.fromLTRB(12, 4, 6, 4),
      decoration: BoxDecoration(
        color: AppColors.ground,
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: AppColors.line),
      ),
      child: Row(
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(active ? l10n.itemActive : l10n.itemInactive, style: const TextStyle(fontWeight: FontWeight.w700, color: AppColors.forest)),
                Text(
                  barcode == null || barcode.isEmpty ? l10n.scanBarcode : '${l10n.barcode}: $barcode',
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(fontSize: 12, color: AppColors.muted, fontWeight: FontWeight.w600),
                ),
              ],
            ),
          ),
          IconButton(
            onPressed: _busy ? null : _scanBarcode,
            icon: const Icon(Icons.qr_code_scanner),
            tooltip: l10n.scanBarcode,
            color: AppColors.forest,
          ),
          IconButton(
            onPressed: _busy ? null : _edit,
            icon: const Icon(Icons.edit_outlined),
            tooltip: l10n.editItem,
            color: AppColors.forest,
          ),
          Switch(value: active, onChanged: _busy ? null : _setActive),
        ],
      ),
    );
  }
}
