import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api_exception.dart';
import '../../core/l10n.dart';
import '../../core/layout.dart';
import '../../core/language_toggle.dart';
import '../../core/theme.dart';
import '../../core/toast.dart';
import '../../models/catalog.dart';
import '../../models/item_scan.dart';
import '../../state/providers.dart';
import '../shop_widgets.dart';
import 'item_editor_screen.dart';
import 'scan_screen.dart';

class ItemsAdminScreen extends ConsumerStatefulWidget {
  const ItemsAdminScreen({super.key});

  @override
  ConsumerState<ItemsAdminScreen> createState() => _ItemsAdminScreenState();
}

class _ItemsAdminScreenState extends ConsumerState<ItemsAdminScreen> {
  final _search = TextEditingController();
  Timer? _debounce;
  String _term = '';

  /// The tiles and chips above the list are its filters: on or off the shelf, with or without a barcode.
  bool? _active;
  bool? _hasBarcode;

  AdminItemQuery get _query => (search: _term, isActive: _active, hasBarcode: _hasBarcode);

  @override
  void dispose() {
    _debounce?.cancel();
    _search.dispose();
    super.dispose();
  }

  void _onSearch(String value) {
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 350), () => setState(() => _term = value.trim()));
  }

  /// "Checking with every source…" while a pack scanned for the first time is looked up everywhere (a few
  /// seconds at most). A quick answer - the pack is ours, or was looked up before - never shows it.
  VoidCallback _showChecking() {
    var open = false;
    var done = false;
    Timer(const Duration(milliseconds: 400), () {
      if (done || !mounted) return;
      open = true;
      showDialog<void>(
        context: context,
        barrierDismissible: false,
        builder: (context) => PopScope(
          canPop: false,
          child: Dialog(
            child: Padding(
              padding: const EdgeInsets.all(20),
              child: Row(
                children: [
                  const SizedBox(width: 22, height: 22, child: CircularProgressIndicator(strokeWidth: 2.5, color: AppColors.forest)),
                  const SizedBox(width: 16),
                  Expanded(child: Text(context.l10n.checkingSources, style: const TextStyle(fontWeight: FontWeight.w600))),
                ],
              ),
            ),
          ),
        ),
      );
    });

    return () {
      done = true;
      if (open && mounted) Navigator.of(context, rootNavigator: true).pop();
    };
  }

  Future<void> _scan() async {
    final code = await ScanScreen.scan(context);
    if (code == null || !mounted) return;

    try {
      // The scan engine first; a server without it (404) or a failing one leaves the plain lookup below.
      ItemScan? scan;
      final closeChecking = _showChecking();
      try {
        scan = await ref.read(adminServiceProvider).scanItem(code);
      } on ApiException {
        scan = null;
      } finally {
        closeChecking();
      }
      if (!mounted) return;
      if (scan != null && scan.status != 'unknown') {
        await _openScan(scan, code);
        if (mounted) itemsChanged(ref);
        return;
      }

      final found = scan == null ? await ref.read(adminServiceProvider).byBarcode(code) : null;
      if (!mounted) return;

      if (found != null) {
        await Navigator.of(context).push(MaterialPageRoute(builder: (_) => ItemEditorScreen(itemId: found.itemId)));
      } else {
        final add = await showDialog<bool>(
          context: context,
          builder: (context) => AlertDialog(
            title: Text(context.l10n.notFoundAddIt),
            content: Text(code, style: const TextStyle(fontWeight: FontWeight.w700, letterSpacing: 1)),
            actions: [
              TextButton(onPressed: () => Navigator.of(context).pop(false), child: Text(context.l10n.cancel)),
              FilledButton(onPressed: () => Navigator.of(context).pop(true), child: Text(context.l10n.newItem)),
            ],
          ),
        );
        if (add == true && mounted) {
          await Navigator.of(context).push(MaterialPageRoute(builder: (_) => ItemEditorScreen(barcode: code)));
        }
      }
      if (mounted) itemsChanged(ref);
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(error.localized(context))));
    }
  }

  /// Ours already: open it. Like one of ours: pick it (the barcode goes on it when saved) or start a new one.
  /// Known to the reference list only: a new item filled in from it.
  /// [code] is the barcode as printed on the pack - what goes on the item, and what the shop sees.
  Future<void> _openScan(ItemScan scan, String code) async {
    final navigator = Navigator.of(context);

    if (scan.status == 'exists' && scan.item != null) {
      await navigator.push(MaterialPageRoute(builder: (_) => ItemEditorScreen(itemId: scan.item!.itemId)));
      return;
    }

    final draft = scan.draft?.from(scan.reference?.name ?? scan.draft!.name, sourceKey: scan.reference?.source);

    if (scan.status == 'match' && scan.candidates.isNotEmpty) {
      final picked = await showModalBottomSheet<ScanItem?>(
        context: context,
        isScrollControlled: true,
        showDragHandle: true,
        builder: (_) => _MatchSheet(scan: scan, code: code),
      );
      if (!mounted) return;
      if (picked != null && picked.itemId > 0) {
        await navigator.push(MaterialPageRoute(builder: (_) => ItemEditorScreen(itemId: picked.itemId, barcode: code)));
        return;
      }
      if (picked == null) return;
    }

    await navigator.push(MaterialPageRoute(builder: (_) => ItemEditorScreen(draft: draft, barcode: code)));
  }

  /// Flips the item on the row at once; the server follows, and a failure flips it back.
  Future<void> _switch(Product item, bool on) async {
    final list = ref.read(adminItemsProvider(_query).notifier);
    list.patch(item.itemId, (p) => p.withActive(on));
    try {
      await ref.read(adminServiceProvider).setItemActive(item.itemId, on);
      shelfChanged(ref);
      // The tiles count it on its new side; under an on/off filter the row leaves the list.
      ref.invalidate(itemCountsProvider);
      if (_active != null) ref.invalidate(adminItemsProvider(_query));
      if (mounted) showToast(title: on ? context.l10n.itemActive : context.l10n.itemInactive, icon: on ? Icons.check_circle_outline : Icons.pause_circle_outline);
    } on ApiException catch (error) {
      list.patch(item.itemId, (p) => p.withActive(!on));
      if (mounted) showToast(title: error.localized(context), icon: Icons.block);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final items = ref.watch(adminItemsProvider(_query));
    final canCreate = ref.watch(authControllerProvider).session?.can('item.create') ?? false;
    final canUpdate = ref.watch(authControllerProvider).session?.can('item.update') ?? false;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.items),
        actions: [
          IconButton(onPressed: _scan, icon: const Icon(Icons.qr_code_scanner), tooltip: l10n.scanBarcode),
          const Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle()),
        ],
      ),
      floatingActionButton: canCreate
          ? FloatingActionButton.extended(
              onPressed: () async {
                await Navigator.of(context).push(MaterialPageRoute(builder: (_) => const ItemEditorScreen()));
                itemsChanged(ref);
              },
              icon: const Icon(Icons.add),
              label: Text(l10n.newItem),
            )
          : null,
      body: ReadingColumn(child: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 4, 16, 8),
            child: TextField(
              controller: _search,
              onChanged: _onSearch,
              decoration: InputDecoration(
                hintText: l10n.searchItems,
                prefixIcon: const Icon(Icons.search),
                suffixIcon: _search.text.isEmpty ? null : IconButton(icon: const Icon(Icons.close), onPressed: () { _search.clear(); _onSearch(''); }),
                isDense: true,
              ),
            ),
          ),
          _CountsStrip(
            counts: ref.watch(itemCountsProvider),
            active: _active,
            hasBarcode: _hasBarcode,
            onActive: (value) => setState(() => _active = value),
            onBarcode: (value) => setState(() => _hasBarcode = value),
          ),
          Expanded(
            child: items.when(
              loading: () => const ListSkeleton(),
              error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
              data: (page) => page.items.isEmpty
                  ? EmptyState(icon: Icons.inventory_2_outlined, title: l10n.nothingHereYet)
                  : RefreshIndicator(
                      onRefresh: () => ref.read(adminItemsProvider(_query).notifier).refresh(),
                      child: ScrollingListView<Product>(
                        items: page.items,
                        hasMore: page.hasMore,
                        moreFailed: page.moreFailed,
                        onLoadMore: () => ref.read(adminItemsProvider(_query).notifier).loadMore(),
                        itemBuilder: (context, p) {
                          return Card(
                            child: ListTile(
                              leading: ClipRRect(borderRadius: BorderRadius.circular(10), child: SizedBox(width: 48, height: 48, child: ProductImage(url: p.imageUrl))),
                              title: Row(
                                children: [
                                  Flexible(
                                    child: Text(context.pick(p.name, p.nameBn), maxLines: 1, overflow: TextOverflow.ellipsis, style: TextStyle(fontWeight: FontWeight.w600, color: p.isActive ? AppColors.ink : AppColors.muted)),
                                  ),
                                  // Barcoded: scans at the counter and in the setup scanner.
                                  if (p.hasBarcode)
                                    Padding(
                                      padding: const EdgeInsets.only(left: 6),
                                      child: Tooltip(
                                        message: l10n.withBarcode,
                                        child: Icon(Icons.qr_code_2_rounded, size: 16, color: AppColors.forest, semanticLabel: l10n.withBarcode),
                                      ),
                                    ),
                                ],
                              ),
                              subtitle: Text('${p.code}${p.unitShortName == null ? '' : ' · ${context.pick(p.unitShortName!, p.unitShortNameBn)}'}${p.isSellableOnline ? '' : ' · ${l10n.inStoreOnly}'}', maxLines: 1, overflow: TextOverflow.ellipsis),
                              trailing: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  Text(formatMoney(p.price, bangla: bangla), style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700)),
                                  if (canUpdate) ...[
                                    const SizedBox(width: 4),
                                    Switch(value: p.isActive, onChanged: (on) => _switch(p, on)),
                                  ],
                                ],
                              ),
                              onTap: () async {
                                await Navigator.of(context).push(MaterialPageRoute(builder: (_) => ItemEditorScreen(itemId: p.itemId)));
                                itemsChanged(ref);
                              },
                            ),
                          );
                        },
                      ),
                    ),
            ),
          ),
        ],
      )),
    );
  }
}

/// The counts above the list, and the filters: tap Active or Inactive to see only those (tap again, or
/// Items, for all); the chips below narrow to items with or without a barcode. The two combine.
class _CountsStrip extends StatelessWidget {
  const _CountsStrip({required this.counts, required this.active, required this.hasBarcode, required this.onActive, required this.onBarcode});

  final AsyncValue<({int total, int active, int withBarcode})> counts;
  final bool? active;
  final bool? hasBarcode;
  final ValueChanged<bool?> onActive;
  final ValueChanged<bool?> onBarcode;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final value = counts.value;

    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 0, 16, 10),
      child: Column(
        children: [
          Row(
            children: [
              _Count(label: l10n.items, value: value?.total, bangla: bangla, selected: active == null, onTap: () => onActive(null)),
              const SizedBox(width: 8),
              _Count(
                label: l10n.itemActive,
                value: value?.active,
                bangla: bangla,
                tint: AppColors.limeSoft,
                selected: active == true,
                onTap: () => onActive(active == true ? null : true),
              ),
              const SizedBox(width: 8),
              _Count(
                label: l10n.itemInactive,
                value: value == null ? null : value.total - value.active,
                bangla: bangla,
                selected: active == false,
                onTap: () => onActive(active == false ? null : false),
              ),
            ],
          ),
          const SizedBox(height: 10),
          // The barcode filter, as the Orders screen filters: one row of chips, one tap.
          SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            child: Row(
              children: [
                for (final (filter, icon, label, count) in <(bool?, IconData?, String, int?)>[
                  (null, null, l10n.all, null),
                  (true, Icons.qr_code_2_rounded, l10n.withBarcode, value?.withBarcode),
                  (false, Icons.qr_code_scanner_rounded, l10n.noBarcodeYet, value == null ? null : value.total - value.withBarcode),
                ]) ...[
                  _BarcodeChip(
                    icon: icon,
                    label: count == null ? label : '$label · ${localizeDigits('$count', bangla)}',
                    selected: hasBarcode == filter,
                    onTap: () => onBarcode(filter),
                  ),
                  const SizedBox(width: 8),
                ],
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _BarcodeChip extends StatelessWidget {
  const _BarcodeChip({required this.label, required this.selected, required this.onTap, this.icon});

  final String label;
  final bool selected;
  final VoidCallback onTap;
  final IconData? icon;

  @override
  Widget build(BuildContext context) => ChoiceChip(
        avatar: icon == null ? null : Icon(icon, size: 18, color: selected ? Colors.white : AppColors.forest),
        label: Text(label),
        selected: selected,
        showCheckmark: false,
        selectedColor: AppColors.forest,
        backgroundColor: Colors.white,
        side: BorderSide(color: selected ? AppColors.forest : AppColors.line),
        labelStyle: TextStyle(color: selected ? Colors.white : AppColors.ink, fontWeight: FontWeight.w500),
        onSelected: (_) => onTap(),
      );
}

class _Count extends StatelessWidget {
  const _Count({required this.label, required this.value, required this.bangla, required this.selected, required this.onTap, this.tint});

  final String label;
  final int? value;
  final bool bangla;
  final bool selected;
  final VoidCallback onTap;
  final Color? tint;

  @override
  Widget build(BuildContext context) => Expanded(
        child: Semantics(
          button: true,
          selected: selected,
          child: Material(
            color: Colors.transparent,
            child: InkWell(
              onTap: onTap,
              borderRadius: BorderRadius.circular(12),
              child: AnimatedContainer(
                duration: const Duration(milliseconds: 180),
                curve: Curves.easeOut,
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                decoration: BoxDecoration(
                  color: tint ?? Colors.white,
                  borderRadius: BorderRadius.circular(12),
                  border: Border.all(color: selected ? AppColors.forest : AppColors.line, width: selected ? 1.6 : 1),
                ),
                child: Row(
                  children: [
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          AnimatedSwitcher(
                            duration: const Duration(milliseconds: 220),
                            child: Text(
                              value == null ? '—' : localizeDigits('$value', bangla),
                              key: ValueKey(value),
                              style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w800, color: AppColors.forest, height: 1.1),
                            ),
                          ),
                          const SizedBox(height: 2),
                          Text(
                            label,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: TextStyle(fontSize: 11, color: selected ? AppColors.forest : AppColors.muted, fontWeight: selected ? FontWeight.w800 : FontWeight.w600),
                          ),
                        ],
                      ),
                    ),
                    if (selected) const Icon(Icons.check_circle_rounded, size: 18, color: AppColors.forest),
                  ],
                ),
              ),
            ),
          ),
        ),
      );
}

/// "Is it one of these?" - our barcode-less items that look like the scanned pack. A pick opens that item with
/// the barcode filled in (saved with the item); "None of these" starts a new item from the reference list.
class _MatchSheet extends StatelessWidget {
  const _MatchSheet({required this.scan, required this.code});

  final ItemScan scan;

  /// The barcode as printed on the pack.
  final String code;

  static final _none = ScanItem(itemId: 0, name: '', code: '', isActive: true);

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;

    return SafeArea(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          SheetHeader(title: l10n.isItOneOfThese, subtitle: l10n.scannedPackIs(scan.reference?.name ?? code)),
          for (final item in scan.candidates)
            ListTile(
              leading: ClipRRect(
                borderRadius: BorderRadius.circular(10),
                child: SizedBox(width: 48, height: 48, child: ProductImage(url: item.imageUrl)),
              ),
              title: Text(bangla && (item.nameBn ?? '').isNotEmpty ? item.nameBn! : item.name, style: const TextStyle(fontWeight: FontWeight.w600)),
              subtitle: Text([item.code, if (item.brandName != null) item.brandName!].join(' · ')),
              trailing: const Icon(Icons.chevron_right_rounded),
              onTap: () => Navigator.of(context).pop(item),
            ),
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 8, 16, 16),
            child: OutlinedButton.icon(
              onPressed: () => Navigator.of(context).pop(_none),
              icon: const Icon(Icons.add),
              label: Text(l10n.noneOfTheseNewItem),
            ),
          ),
        ],
      ),
    );
  }
}
