import 'dart:async';

import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';

import '../../core/api_exception.dart';
import '../../core/l10n.dart';
import '../../core/layout.dart';
import '../../core/toast.dart';
import '../../core/language_toggle.dart';
import '../../core/theme.dart';
import '../../models/admin.dart';
import '../../models/item_check.dart';
import '../../models/item_scan.dart';
import '../../state/providers.dart';
import '../shop_widgets.dart';
import 'search_pick_field.dart';
import 'bilingual_name.dart';
import 'item_check_card.dart';
import 'scan_screen.dart';

class ItemEditorScreen extends ConsumerStatefulWidget {
  const ItemEditorScreen({super.key, this.itemId, this.barcode, this.draft});

  final int? itemId;

  /// Put on the item when it has none yet (a scan that matched one of ours).
  final String? barcode;

  /// A new item filled in from the reference list by a scan; staff check it before saving.
  final ItemDraft? draft;

  @override
  ConsumerState<ItemEditorScreen> createState() => _ItemEditorScreenState();
}

class _ItemEditorScreenState extends ConsumerState<ItemEditorScreen> {
  final _formKey = GlobalKey<FormState>();
  final _name = TextEditingController();
  final _nameBn = TextEditingController();
  late final _barcode = TextEditingController(text: widget.barcode ?? '');
  final _purchase = TextEditingController();
  final _selling = TextEditingController();
  final _mrp = TextEditingController();
  final _tax = TextEditingController(text: '0');
  final _reorder = TextEditingController(text: '0');
  final _image = TextEditingController();
  final _opening = TextEditingController();

  final _nameFocus = FocusNode();
  final _nameBnFocus = FocusNode();
  final _sellingFocus = FocusNode();
  final _categoryKey = GlobalKey();
  final _unitKey = GlobalKey();

  int _categoryId = 0;
  int _brandId = 0;
  int _unitId = 0;
  bool _sellable = true;
  bool _active = true;
  bool _loaded = false;
  bool _busy = false;
  bool _uploading = false;
  bool _activeBusy = false;
  String? _error;

  String? _code;

  // Every source's word on the item: runs whenever it has a barcode, and again after a fix.
  ItemCheck? _check;
  bool _checking = false;
  bool _pictureBusy = false;
  Timer? _checkTimer;
  int _checkRun = 0;
  String _checkedBarcode = '';
  String _checkedName = '';

  /// The draft's picture while it is still the database's address - copied into our store on save.
  String? _sourcePicture;

  bool get _isNew => widget.itemId == null;

  void _barcodeChanged() {
    if (_barcode.text.trim() == _checkedBarcode) return;
    _checkTimer?.cancel();
    _checkTimer = Timer(const Duration(milliseconds: 800), _runCheck);
  }

  // A name typed by hand makes the name findings stale: look again once typing stops.
  void _nameChanged() {
    if (_checkedBarcode.isEmpty || _name.text.trim() == _checkedName) return;
    _checkTimer?.cancel();
    _checkTimer = Timer(const Duration(milliseconds: 1200), _runCheck);
  }

  Future<void> _runCheck() async {
    _checkTimer?.cancel();
    final barcode = _barcode.text.trim();
    _checkedBarcode = barcode;
    _checkedName = _name.text.trim();
    final run = ++_checkRun;

    // Nothing yet, or a number still being typed (no barcode is shorter than 8 digits): nothing to say.
    if (barcode.isEmpty || (barcode.length < 8 && RegExp(r'^\d+$').hasMatch(barcode))) {
      setState(() {
        _check = null;
        _checking = false;
      });
      return;
    }

    setState(() => _checking = true);
    try {
      final check = await ref.read(adminServiceProvider).checkItem(
            itemId: widget.itemId,
            barcode: barcode,
            name: _checkedName,
            brandId: _brandId == 0 ? null : _brandId,
            imageUrl: _image.text.trim().isEmpty ? null : _image.text.trim(),
          );
      if (!mounted || run != _checkRun) return;
      setState(() {
        _check = check;
        _checking = false;
      });
    } on ApiException {
      if (mounted && run == _checkRun) setState(() => _checking = false);
    }
  }

  /// The sources' name for the pack; the Bangla one follows it, since it named the old one.
  Future<void> _useName(String name) async {
    setState(() => _name.text = name);
    _runCheck();
    try {
      final bangla = await ref.read(adminServiceProvider).suggestName(name, to: 'bn');
      if (bangla != null && mounted) setState(() => _nameBn.text = bangla);
    } on ApiException {
      // Staff type it; the field is required, so it cannot be missed.
    }
  }

  void _useBrand(int brandId) {
    setState(() => _brandId = brandId);
    _runCheck();
  }

  Future<void> _usePicture(String url) async {
    setState(() => _pictureBusy = true);
    try {
      final stored = await ref.read(adminServiceProvider).useSourcePicture(url, name: _code);
      if (!mounted) return;
      setState(() => _image.text = stored);
      showToast(title: context.l10n.pictureStored, icon: Icons.photo_outlined);
      _runCheck();
    } on ApiException catch (error) {
      // The reason ("picture upload is not set up", "the picture could not be fetched"), not just "failed".
      if (mounted) showToast(title: error.fieldErrors.values.firstOrNull ?? error.localized(context), icon: Icons.error_outline);
    } finally {
      if (mounted) setState(() => _pictureBusy = false);
    }
  }

  /// The phone shrinks the photo first (a 4 MB camera shot becomes ~200 KB), the API stores it and hands back the address.
  Future<void> _pickPicture(ImageSource source) async {
    final picked = await ImagePicker().pickImage(source: source, maxWidth: 1600, maxHeight: 1600, imageQuality: 85);
    if (picked == null || !mounted) return;
    setState(() => _uploading = true);
    try {
      final bytes = await picked.readAsBytes();
      final url = await ref.read(adminServiceProvider).uploadImage(bytes, picked.name, name: _code);
      if (!mounted) return;
      setState(() => _image.text = url);
      showToast(title: context.l10n.pictureStored, icon: Icons.photo_outlined);
    } on ApiException catch (error) {
      if (mounted) showToast(title: error.localized(context), icon: Icons.error_outline);
    } finally {
      if (mounted) setState(() => _uploading = false);
    }
  }

  @override
  void initState() {
    super.initState();
    _barcode.addListener(_barcodeChanged);
    _name.addListener(_nameChanged);
    // A scanned barcode is there from the start: check it straight away.
    if (_isNew && _barcode.text.trim().isNotEmpty) _barcodeChanged();
    final draft = widget.draft;
    if (draft == null) return;
    _name.text = draft.name;
    _nameBn.text = draft.nameBn ?? '';
    // The code as printed on the pack when the shop just scanned it; the server's standard form otherwise.
    _barcode.text = widget.barcode ?? draft.barcode;
    if (draft.sellingPrice > 0) _selling.text = _n(draft.sellingPrice);
    if (draft.mrp > 0) _mrp.text = _n(draft.mrp);
    _categoryId = draft.categoryId ?? 0;
    _brandId = draft.brandId ?? 0;
    _unitId = draft.unitId ?? 0;
    // A product database's picture, shown now and copied into the shop's own store on save.
    if (draft.imageUrl != null) {
      _image.text = draft.imageUrl!;
      _sourcePicture = draft.imageUrl;
    }
  }

  @override
  void dispose() {
    for (final c in [_name, _nameBn, _barcode, _purchase, _selling, _mrp, _tax, _reorder, _image, _opening]) {
      c.dispose();
    }
    _nameFocus.dispose();
    _nameBnFocus.dispose();
    _sellingFocus.dispose();
    _checkTimer?.cancel();
    super.dispose();
  }

  void _fill(AdminItem item) {
    if (_loaded) return;
    _loaded = true;
    _name.text = item.name;
    _nameBn.text = item.nameBn ?? '';
    _code = item.code;
    // Opened from a scan ("is it one of these?"): the pack's barcode goes on the item, replacing a missing
    // or broken one. Opened any other way: the item's own barcode.
    _barcode.text = widget.barcode ?? item.barcode ?? '';
    _purchase.text = _n(item.purchasePrice);
    _selling.text = _n(item.sellingPrice);
    _mrp.text = _n(item.mrp);
    _tax.text = _n(item.taxPercentage);
    _reorder.text = _n(item.reorderLevel);
    _image.text = item.imageUrl ?? '';
    _categoryId = item.categoryId;
    _brandId = item.brandId;
    _unitId = item.unitId;
    _sellable = item.isSellableOnline;
    _active = item.isActive;
  }

  /// On/off takes effect at once - no need to find Save for it, and it lands on the shelf straight away.
  Future<void> _switchActive(bool on) async {
    setState(() {
      _active = on;
      _activeBusy = true;
    });
    try {
      await ref.read(adminServiceProvider).setItemActive(widget.itemId!, on);
      if (!mounted) return;
      itemsChanged(ref);
      showToast(title: on ? context.l10n.itemActive : context.l10n.itemInactive, icon: on ? Icons.check_circle_outline : Icons.pause_circle_outline);
    } on ApiException catch (error) {
      if (!mounted) return;
      setState(() => _active = !on);
      showToast(title: error.localized(context), icon: Icons.block);
    } finally {
      if (mounted) setState(() => _activeBusy = false);
    }
  }

  static String _n(double v) => v == v.roundToDouble() ? v.toStringAsFixed(0) : v.toStringAsFixed(2);

  static double _d(String text) => double.tryParse(text.trim().replaceAll(',', '')) ?? 0;

  Future<void> _scan() async {
    final code = await ScanScreen.scan(context);
    if (code != null) setState(() => _barcode.text = code);
  }

  /// Jumps to (and, for a text field, drops the cursor into) the first required field
  /// that's still missing, in the order it appears on screen - so staff never have to
  /// hunt for what the save rejected.
  void _focusFirstInvalid() {
    if (_name.text.trim().isEmpty) {
      FocusScope.of(context).requestFocus(_nameFocus);
    } else if (_nameBn.text.trim().isEmpty) {
      FocusScope.of(context).requestFocus(_nameBnFocus);
    } else if (_categoryId == 0) {
      FocusScope.of(context).unfocus();
      final target = _categoryKey.currentContext;
      if (target != null) Scrollable.ensureVisible(target, duration: const Duration(milliseconds: 300), curve: Curves.easeOut, alignment: 0.3);
    } else if (_unitId == 0) {
      FocusScope.of(context).unfocus();
      final target = _unitKey.currentContext;
      if (target != null) Scrollable.ensureVisible(target, duration: const Duration(milliseconds: 300), curve: Curves.easeOut, alignment: 0.3);
    } else if (_d(_selling.text) <= 0) {
      FocusScope.of(context).requestFocus(_sellingFocus);
    }
  }

  Future<void> _save() async {
    final formValid = _formKey.currentState!.validate();
    if (!formValid || _categoryId == 0 || _unitId == 0) {
      _focusFirstInvalid();
      if (!formValid) return;
      setState(() => _error = context.l10n.requiredField);
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });

    // The draft's picture still lives on the database's server: copy it into ours first. If that fails the
    // item is saved without it - a picture can be added later, the item should not wait.
    if (_sourcePicture != null && _image.text.trim() == _sourcePicture) {
      try {
        _image.text = await ref.read(adminServiceProvider).useSourcePicture(_sourcePicture!, name: _code);
        _sourcePicture = null;
      } on ApiException catch (error) {
        _image.clear();
        if (mounted) showToast(title: error.fieldErrors.values.firstOrNull ?? error.localized(context), icon: Icons.photo_outlined);
      }
      if (!mounted) return;
    }

    final selling = _d(_selling.text);
    final body = {
      'name': _name.text.trim(),
      'nameBn': _nameBn.text.trim().isEmpty ? null : _nameBn.text.trim(),
      'barcode': _barcode.text.trim().isEmpty ? null : _barcode.text.trim(),
      'categoryId': _categoryId,
      'brandId': _brandId,
      'unitId': _unitId,
      'purchasePrice': _d(_purchase.text),
      'sellingPrice': selling,
      'mrp': _mrp.text.trim().isEmpty ? selling : _d(_mrp.text),
      'taxPercentage': _d(_tax.text),
      'isSellableOnline': _sellable,
      'reorderLevel': _d(_reorder.text),
      'primaryImageUrl': _image.text.trim().isEmpty ? null : _image.text.trim(),
      'isActive': _active,
    };

    try {
      final admin = ref.read(adminServiceProvider);
      final saved = _isNew ? await admin.createItem(body) : await admin.updateItem(widget.itemId!, body);

      final opening = _d(_opening.text);
      if (_isNew && opening > 0) {
        final warehouses = await ref.read(warehouseServiceProvider).list();
        final warehouse = warehouses.items.where((w) => w.isDefault).firstOrNull ?? warehouses.items.firstOrNull;
        if (warehouse != null) {
          await admin.openingStock(warehouseId: warehouse.warehouseId, lines: [
            {'itemId': saved.itemId, 'variantId': 0, 'quantity': opening, 'rate': _d(_purchase.text)},
          ]);
        }
      }

      if (!mounted) return;
      itemsChanged(ref);
      ref.invalidate(setupCountsProvider);
      ref.invalidate(priceHistoryProvider(saved.itemId));
      showToast(title: context.l10n.itemSaved);
      Navigator.of(context).pop(saved);
    } on ApiException catch (error) {
      setState(() {
        _busy = false;
        _error = error.fieldErrors.entries.map((e) => '${e.key}: ${e.value}').firstOrNull ?? error.localized(context);
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final categories = ref.watch(adminCategoriesProvider).value ?? const [];
    final brands = ref.watch(brandsProvider).value ?? const [];
    final units = ref.watch(unitsProvider).value ?? const [];
    final existing = _isNew ? null : ref.watch(adminItemProvider(widget.itemId!));
    existing?.whenData(_fill);

    return Scaffold(
      appBar: AppBar(
        title: Text(_isNew ? l10n.newItem : l10n.editItem),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: existing != null && !_loaded
          ? existing.when(
              loading: () => const ListSkeleton(),
              error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
              data: (_) => const SizedBox.shrink(),
            )
          : Form(
              key: _formKey,
              child: ListView(
                padding: const EdgeInsets.fromLTRB(16, 8, 16, 120),
                children: [
                  if (widget.draft?.source != null) _DraftNote(source: widget.draft!.source!, sourceKey: widget.draft!.sourceKey),
                  _PictureCard(
                    url: _image.text,
                    uploading: _uploading,
                    onTake: kIsWeb ? null : () => _pickPicture(ImageSource.camera),
                    onChoose: () => _pickPicture(ImageSource.gallery),
                    onRemove: _image.text.isEmpty ? null : () => setState(() => _image.clear()),
                  ),
                  if (!_isNew) ...[
                    const SizedBox(height: 12),
                    _ActiveSwitch(value: _active, busy: _activeBusy, onChanged: _switchActive),
                  ],
                  const SizedBox(height: 20),
                  _Section(l10n.about),
                  BilingualNameFields(
                    english: _name,
                    bangla: _nameBn,
                    suggestNow: widget.draft != null,
                    englishFocusNode: _nameFocus,
                    banglaFocusNode: _nameBnFocus,
                  ),
                  const SizedBox(height: 12),
                  if (_code != null) ...[
                    TextFormField(
                      initialValue: _code,
                      readOnly: true,
                      decoration: InputDecoration(labelText: l10n.itemCodeLabel, helperText: l10n.itemCodeHint),
                    ),
                    const SizedBox(height: 12),
                  ],
                  TextFormField(
                    controller: _barcode,
                    keyboardType: TextInputType.number,
                    decoration: InputDecoration(
                      labelText: l10n.barcode,
                      suffixIcon: IconButton(icon: const Icon(Icons.qr_code_scanner, color: AppColors.forest), onPressed: _scan, tooltip: l10n.scanBarcode),
                    ),
                  ),
                  ItemCheckCard(
                    check: _check,
                    checking: _checking,
                    pictureBusy: _pictureBusy,
                    onUseName: _useName,
                    onUseBrand: _useBrand,
                    onUsePicture: _usePicture,
                    onRecheck: _runCheck,
                  ),
                  const SizedBox(height: 12),
                  // Long lists: each opens a sheet you can type into (English or Bengali) instead of scrolling.
                  SearchPickField<int>(
                    key: _categoryKey,
                    label: requiredLabel(l10n.category),
                    title: l10n.category,
                    value: _categoryId == 0 ? null : _categoryId,
                    options: [for (final c in categories) PickOption(value: c.categoryId, english: c.name, bangla: c.nameBn)],
                    onChanged: (v) => setState(() => _categoryId = v),
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(
                        child: SearchPickField<int>(
                          key: _unitKey,
                          label: requiredLabel(l10n.unit),
                          title: l10n.unit,
                          value: _unitId == 0 ? null : _unitId,
                          options: [
                            for (final u in units)
                              PickOption(value: u.unitId, english: u.shortName, bangla: u.shortNameBn, extra: '${u.name} ${u.nameBn ?? ''}'),
                          ],
                          onChanged: (v) => setState(() => _unitId = v),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: SearchPickField<int>(
                          label: Text(l10n.brand),
                          title: l10n.brand,
                          value: _brandId,
                          none: PickOption(value: 0, english: l10n.noBrand),
                          options: [for (final b in brands) PickOption(value: b.brandId, english: b.name, bangla: b.nameBn)],
                          onChanged: (v) => setState(() => _brandId = v),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 20),
                  _Section(l10n.priceLabel),
                  Row(
                    children: [
                      Expanded(child: _MoneyField(controller: _selling, focusNode: _sellingFocus, label: requiredLabel(l10n.sellingPrice), validator: (v) => _d(v ?? '') <= 0 ? l10n.requiredField : null)),
                      const SizedBox(width: 12),
                      Expanded(child: _MoneyField(controller: _mrp, label: Text(l10n.mrpLabel))),
                    ],
                  ),
                  const SizedBox(height: 12),
                  Row(
                    children: [
                      Expanded(child: _MoneyField(controller: _purchase, label: Text(l10n.purchasePrice))),
                      const SizedBox(width: 12),
                      Expanded(child: _MoneyField(controller: _tax, label: Text(l10n.taxPercent))),
                    ],
                  ),
                  const SizedBox(height: 20),
                  _Section(l10n.stock),
                  if (_isNew)
                    _MoneyField(controller: _opening, label: Text(l10n.openingQuantity), helper: l10n.openingQuantityHint),
                  if (_isNew) const SizedBox(height: 12),
                  _MoneyField(controller: _reorder, label: Text(l10n.reorderLevel)),
                  const SizedBox(height: 12),
                  _Choice(
                    title: l10n.sellableOnline,
                    value: _sellable,
                    onLabel: l10n.shownInApp,
                    onHint: l10n.shownInAppHint,
                    onIcon: Icons.storefront_outlined,
                    offLabel: l10n.hiddenFromApp,
                    offHint: l10n.hiddenFromAppHint,
                    offIcon: Icons.visibility_off_outlined,
                    onChanged: (v) => setState(() => _sellable = v),
                  ),
                  if (_error != null) ...[const SizedBox(height: 12), Text(_error!, style: TextStyle(color: Theme.of(context).colorScheme.error))],
                  if (!_isNew) ...[
                    const SizedBox(height: 24),
                    _Section(l10n.priceHistory),
                    ref.watch(priceHistoryProvider(widget.itemId!)).maybeWhen(
                          data: (history) => history.isEmpty
                              ? Text(l10n.noPriceChanges, style: const TextStyle(color: AppColors.muted))
                              : Card(
                                  child: Column(
                                    children: [
                                      for (final h in history.take(30))
                                        ListTile(
                                          dense: true,
                                          leading: Icon(h.newPrice >= (h.oldPrice ?? h.newPrice) ? Icons.north_east : Icons.south_east, size: 18, color: h.newPrice >= (h.oldPrice ?? h.newPrice) ? const Color(0xFFB42318) : AppColors.forest),
                                          title: Text(
                                            [
                                              if (h.priceMoved || !h.costMoved) '${h.oldPrice == null ? '' : '${formatMoney(h.oldPrice!, bangla: bangla)} → '}${formatMoney(h.newPrice, bangla: bangla)}',
                                              if (h.mrpMoved) 'MRP ${h.oldMrp == null ? '' : '${formatMoney(h.oldMrp!, bangla: bangla)} → '}${formatMoney(h.newMrp!, bangla: bangla)}',
                                              if (h.costMoved) '${l10n.purchasePrice} ${h.oldCost == null ? '' : '${formatMoney(h.oldCost!, bangla: bangla)} → '}${formatMoney(h.newCost!, bangla: bangla)}',
                                            ].join(' · '),
                                            style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 13),
                                          ),
                                          subtitle: Text('${formatWhen(h.at, bangla: bangla)} · ${h.source == 'import' ? l10n.fromSheet : l10n.byHand}'),
                                        ),
                                    ],
                                  ),
                                ),
                          orElse: () => const SizedBox.shrink(),
                        ),
                  ],
                ],
              ),
            )),
      bottomNavigationBar: Container(
        color: Colors.white,
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 0),
        child: ReadingColumn(child: SafeArea(
          top: false,
          minimum: const EdgeInsets.only(bottom: 12),
          child: BuyButton(label: l10n.save, icon: Icons.check, busy: _busy, onPressed: _save),
        )),
      ),
    );
  }
}

/// Pinch-to-zoom, full screen - so staff can check a photo before saving it.
void _showImageZoom(BuildContext context, String url) {
  Navigator.of(context).push(PageRouteBuilder<void>(
    opaque: false,
    barrierColor: Colors.black,
    pageBuilder: (context, _, _) => _ImageZoomView(url: url),
  ));
}

class _ImageZoomView extends StatelessWidget {
  const _ImageZoomView({required this.url});

  final String url;

  @override
  Widget build(BuildContext context) => Scaffold(
        backgroundColor: Colors.black,
        // Without expand the stack takes the size of the close button and the picture shrinks into that corner.
        body: Stack(
          fit: StackFit.expand,
          children: [
            Positioned.fill(
              child: InteractiveViewer(
                minScale: 1,
                maxScale: 5,
                child: SizedBox.expand(child: ProductImage(url: url, fit: BoxFit.contain)),
              ),
            ),
            Align(
              alignment: AlignmentDirectional.topStart,
              child: SafeArea(
                child: Padding(
                  padding: const EdgeInsets.all(4),
                  child: IconButton(
                    icon: const Icon(Icons.close, color: Colors.white, size: 28),
                    onPressed: () => Navigator.of(context).pop(),
                  ),
                ),
              ),
            ),
          ],
        ),
      );
}

/// The item's picture, large and centred the way the shopper sees it; a tap opens it full screen to
/// pinch and zoom. The ways to change it sit under it.
class _PictureCard extends StatelessWidget {
  const _PictureCard({required this.url, required this.uploading, required this.onTake, required this.onChoose, required this.onRemove});

  final String url;
  final bool uploading;
  final VoidCallback? onTake;
  final VoidCallback onChoose;
  final VoidCallback? onRemove;

  // The theme's filled buttons are full width; these two sit side by side under the picture.
  static final _compact = FilledButton.styleFrom(minimumSize: const Size(0, 44), padding: const EdgeInsets.symmetric(horizontal: 16), textStyle: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600));

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        GestureDetector(
          onTap: uploading ? null : (url.isEmpty ? onChoose : () => _showImageZoom(context, url)),
          child: ClipRRect(
            borderRadius: BorderRadius.circular(20),
            child: AspectRatio(
              aspectRatio: 1.25,
              child: Stack(
                fit: StackFit.expand,
                children: [
                  ColoredBox(
                    color: Colors.white,
                    child: url.isEmpty
                        ? Column(
                            mainAxisAlignment: MainAxisAlignment.center,
                            children: [
                              const Icon(Icons.add_photo_alternate_outlined, size: 44, color: AppColors.muted),
                              const SizedBox(height: 8),
                              Text(l10n.itemPicture, style: const TextStyle(color: AppColors.muted, fontWeight: FontWeight.w600)),
                            ],
                          )
                        : Padding(padding: const EdgeInsets.all(12), child: ProductImage(url: url, fit: BoxFit.contain)),
                  ),
                  IgnorePointer(
                    child: DecoratedBox(decoration: BoxDecoration(borderRadius: BorderRadius.circular(20), border: Border.all(color: AppColors.line))),
                  ),
                  if (url.isNotEmpty && !uploading)
                    const Positioned(
                      right: 10,
                      bottom: 10,
                      child: CircleAvatar(radius: 18, backgroundColor: Colors.black45, child: Icon(Icons.zoom_in, color: Colors.white, size: 20)),
                    ),
                  if (uploading)
                    const ColoredBox(
                      color: Colors.black38,
                      child: Center(child: SizedBox(width: 28, height: 28, child: CircularProgressIndicator(strokeWidth: 2.5, color: Colors.white))),
                    ),
                ],
              ),
            ),
          ),
        ),
        const SizedBox(height: 10),
        Wrap(
          alignment: WrapAlignment.center,
          spacing: 8,
          runSpacing: 4,
          children: [
            if (onTake != null)
              FilledButton.tonalIcon(style: _compact, onPressed: uploading ? null : onTake, icon: const Icon(Icons.photo_camera_outlined, size: 18), label: Text(l10n.takePhoto)),
            FilledButton.tonalIcon(style: _compact, onPressed: uploading ? null : onChoose, icon: const Icon(Icons.photo_library_outlined, size: 18), label: Text(l10n.choosePicture)),
            if (onRemove != null)
              TextButton(onPressed: uploading ? null : onRemove, style: TextButton.styleFrom(foregroundColor: AppColors.muted), child: Text(l10n.removePicture)),
          ],
        ),
      ],
    );
  }
}

/// On the shelf or off it, at the top of the item - one switch, saved the moment it moves.
class _ActiveSwitch extends StatelessWidget {
  const _ActiveSwitch({required this.value, required this.busy, required this.onChanged});

  final bool value;
  final bool busy;
  final ValueChanged<bool> onChanged;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;

    return AnimatedContainer(
      duration: const Duration(milliseconds: 200),
      padding: const EdgeInsets.fromLTRB(14, 8, 8, 8),
      decoration: BoxDecoration(color: value ? AppColors.limeSoft : AppColors.ground, borderRadius: BorderRadius.circular(14)),
      child: Row(
        children: [
          Icon(value ? Icons.check_circle : Icons.pause_circle_outline, color: value ? AppColors.forest : AppColors.muted),
          const SizedBox(width: 10),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(value ? l10n.itemActive : l10n.itemInactive, style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 15, color: AppColors.ink)),
                Text(value ? l10n.itemActiveHint : l10n.itemInactiveHint, style: const TextStyle(fontSize: 12, color: AppColors.muted)),
              ],
            ),
          ),
          Switch(value: value, onChanged: busy ? null : onChanged),
        ],
      ),
    );
  }
}

/// "Filled in from the reference list" (or the product database that knew the pack) - so staff know the
/// details are a suggestion to check.
class _DraftNote extends StatelessWidget {
  const _DraftNote({required this.source, this.sourceKey});

  final String source;
  final String? sourceKey;

  @override
  Widget build(BuildContext context) => Container(
        margin: const EdgeInsets.only(bottom: 16),
        padding: const EdgeInsets.all(12),
        decoration: BoxDecoration(color: AppColors.limeSoft, borderRadius: BorderRadius.circular(12)),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Icon(Icons.auto_awesome_outlined, color: AppColors.forest, size: 20),
            const SizedBox(width: 10),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    sourceKey == null || sourceKey == 'reference' ? context.l10n.draftFromReference : context.l10n.draftFromSource(sourceLabel(context, sourceKey!)),
                    style: const TextStyle(fontWeight: FontWeight.w700, color: AppColors.ink),
                  ),
                  const SizedBox(height: 2),
                  Text(source, style: const TextStyle(fontSize: 12, color: AppColors.muted)),
                ],
              ),
            ),
          ],
        ),
      );
}

class _Section extends StatelessWidget {
  const _Section(this.text);

  final String text;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.fromLTRB(2, 0, 2, 10),
        child: Text(text, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w700, color: AppColors.ink)),
      );
}

class _MoneyField extends StatelessWidget {
  const _MoneyField({required this.controller, required this.label, this.helper, this.validator, this.focusNode});

  final TextEditingController controller;
  final Widget label;
  final String? helper;
  final String? Function(String?)? validator;
  final FocusNode? focusNode;

  @override
  Widget build(BuildContext context) => TextFormField(
        controller: controller,
        focusNode: focusNode,
        keyboardType: const TextInputType.numberWithOptions(decimal: true),
        decoration: InputDecoration(label: label, helperText: helper, helperMaxLines: 2),
        validator: validator,
      );
}

class _Choice extends StatelessWidget {
  const _Choice({
    required this.title,
    required this.value,
    required this.onLabel,
    required this.onHint,
    required this.onIcon,
    required this.offLabel,
    required this.offHint,
    required this.offIcon,
    required this.onChanged,
  });

  final String title;
  final bool value;
  final String onLabel;
  final String onHint;
  final IconData onIcon;
  final String offLabel;
  final String offHint;
  final IconData offIcon;
  final ValueChanged<bool> onChanged;

  @override
  Widget build(BuildContext context) => Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(title, style: const TextStyle(fontWeight: FontWeight.w600)),
          const SizedBox(height: 8),
          Row(
            children: [
              Expanded(child: _Option(label: onLabel, icon: onIcon, selected: value, onTap: () => onChanged(true))),
              const SizedBox(width: 10),
              Expanded(child: _Option(label: offLabel, icon: offIcon, selected: !value, muted: true, onTap: () => onChanged(false))),
            ],
          ),
          const SizedBox(height: 6),
          AnimatedSwitcher(
            duration: const Duration(milliseconds: 200),
            child: Text(value ? onHint : offHint, key: ValueKey(value), style: TextStyle(fontSize: 12, color: value ? AppColors.forest : AppColors.muted)),
          ),
        ],
      );
}

class _Option extends StatelessWidget {
  const _Option({required this.label, required this.icon, required this.selected, required this.onTap, this.muted = false});

  final String label;
  final IconData icon;
  final bool selected;
  final bool muted;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final fill = selected ? (muted ? AppColors.muted : AppColors.forest) : Colors.white;
    final ink = selected ? Colors.white : AppColors.muted;

    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(12),
      child: AnimatedContainer(
        duration: const Duration(milliseconds: 200),
        curve: Curves.easeOutCubic,
        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 12),
        decoration: BoxDecoration(
          color: fill,
          borderRadius: BorderRadius.circular(12),
          border: Border.all(color: selected ? fill : AppColors.line, width: 1.5),
        ),
        child: Row(
          children: [
            Icon(selected ? Icons.check_circle : icon, size: 18, color: ink),
            const SizedBox(width: 8),
            Expanded(child: Text(label, maxLines: 1, overflow: TextOverflow.ellipsis, style: TextStyle(color: ink, fontWeight: FontWeight.w700, fontSize: 13))),
          ],
        ),
      ),
    );
  }
}
