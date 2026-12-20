import 'dart:async';
import 'dart:math';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:printing/printing.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../core/toast.dart';
import '../models/catalog.dart';
import '../models/commerce.dart';
import '../state/providers.dart';
import 'order_requests.dart';
import 'setup/scan_screen.dart';
import 'shop_widgets.dart';

class _SaleLine {
  _SaleLine({required this.itemId, required this.name, required this.nameBn, required this.imageUrl, required this.rate});

  final int itemId;
  final String name;
  final String? nameBn;
  final String? imageUrl;
  double rate;
  double quantity = 1;

  double get total => rate * quantity;
}

/// Ring up a sale for a customer at the shop, or one that came by phone or social media: scan or
/// search each item, pick or type the customer, complete, then print or share the invoice. Built
/// for speed - the fewest taps between "next customer" and a paid, printed invoice.
class CounterSaleScreen extends ConsumerStatefulWidget {
  const CounterSaleScreen({super.key});

  @override
  ConsumerState<CounterSaleScreen> createState() => _CounterSaleScreenState();
}

class _CounterSaleScreenState extends ConsumerState<CounterSaleScreen> {
  final List<_SaleLine> _lines = [];
  final _search = TextEditingController();
  final _searchFocus = FocusNode();
  final _cartScroll = ScrollController();
  Timer? _debounce;
  String _term = '';
  List<Product> _results = const [];
  bool _searching = false;

  Customer? _customer;
  String? _typedName;
  String? _typedPhone;

  final _discount = TextEditingController(text: '0');
  final _received = TextEditingController();
  final _note = TextEditingController();
  bool _busy = false;

  /// What shows under the search box before anything is typed: the shop's items, to tap.
  List<Product> _browse = const [];
  bool _browseLoading = true;
  String _saleId = _newId();

  static String _newId() {
    final r = Random.secure();
    return '${DateTime.now().millisecondsSinceEpoch}-${r.nextInt(1 << 30)}${r.nextInt(1 << 30)}';
  }

  @override
  void initState() {
    super.initState();
    // The totals panel steps aside while the search box has the keyboard.
    _searchFocus.addListener(() => setState(() {}));
    _loadBrowse();
  }

  Future<void> _loadBrowse() async {
    try {
      final page = await ref.read(adminServiceProvider).items(isActive: true, pageSize: 40);
      if (mounted) setState(() { _browse = page.items; _browseLoading = false; });
    } on ApiException {
      if (mounted) setState(() => _browseLoading = false);
    }
  }

  @override
  void dispose() {
    _debounce?.cancel();
    _search.dispose();
    _searchFocus.dispose();
    _cartScroll.dispose();
    _discount.dispose();
    _received.dispose();
    _note.dispose();
    super.dispose();
  }

  void _showError(Object error) {
    if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
  }

  double get _subtotal => _lines.fold(0, (s, l) => s + l.total);

  double get _discountValue => (double.tryParse(_discount.text.trim()) ?? 0).clamp(0, _subtotal);

  double get _total => _subtotal - _discountValue;

  double? get _receivedValue => double.tryParse(_received.text.trim().replaceAll(',', ''));

  /// A price for this sale only (a regular's rate, a bargain) - the shelf price stays as it is.
  Future<void> _editRate(_SaleLine line) async {
    final l10n = context.l10n;
    final controller = TextEditingController(text: qtyText(line.rate));
    final rate = await showDialog<double>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l10n.priceForThisSale),
        content: TextField(
          controller: controller,
          autofocus: true,
          keyboardType: const TextInputType.numberWithOptions(decimal: true),
          decoration: const InputDecoration(prefixText: '৳ '),
          onSubmitted: (v) => Navigator.of(context).pop(double.tryParse(v.trim())),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.of(context).pop(), child: Text(l10n.cancel)),
          FilledButton(
            style: FilledButton.styleFrom(minimumSize: const Size(88, 44)),
            onPressed: () => Navigator.of(context).pop(double.tryParse(controller.text.trim())),
            child: Text(l10n.save),
          ),
        ],
      ),
    );
    controller.dispose();
    if (rate == null || rate < 0 || !mounted) return;
    setState(() => line.rate = rate);
  }

  void _addProduct(Product product) {
    setState(() {
      final existing = _lines.where((l) => l.itemId == product.itemId).firstOrNull;
      if (existing != null) {
        existing.quantity += 1;
      } else {
        _lines.add(_SaleLine(itemId: product.itemId, name: product.name, nameBn: product.nameBn, imageUrl: product.imageUrl, rate: product.price));
      }
      _search.clear();
      _term = '';
      _results = const [];
      _searching = false;
    });
    _debounce?.cancel();
    // Ready for the next item straight away - scanner or keyboard.
    _searchFocus.requestFocus();
    // The item just added is at the bottom of the list: bring it into view.
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (_cartScroll.hasClients) _cartScroll.animateTo(_cartScroll.position.maxScrollExtent, duration: const Duration(milliseconds: 250), curve: Curves.easeOut);
    });
  }

  Future<void> _scan() async {
    final code = await ScanScreen.scan(context);
    if (code == null || !mounted) return;
    await _addByBarcode(code);
  }

  Future<void> _addByBarcode(String code) async {
    try {
      final product = await ref.read(adminServiceProvider).byBarcode(code);
      if (!mounted) return;
      if (product == null) {
        showToast(title: context.l10n.noItemWithBarcode, icon: Icons.error_outline);
        _search.selection = TextSelection(baseOffset: 0, extentOffset: _search.text.length);
        _searchFocus.requestFocus();
        return;
      }
      _addProduct(product);
    } on ApiException catch (error) {
      _showError(error);
    }
  }

  /// Enter in the search box: a USB barcode scanner types the digits and presses Enter, so a
  /// barcode-shaped entry is looked up directly; otherwise a single match is taken.
  Future<void> _onSubmitted(String value) async {
    final term = value.trim();
    if (term.isEmpty) return;
    _debounce?.cancel();
    if (RegExp(r'^\d{6,14}$').hasMatch(term)) {
      await _addByBarcode(term);
      return;
    }
    if (_term == term && _results.length == 1) _addProduct(_results.single);
  }

  void _onSearchChanged(String value) {
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 300), () async {
      final term = value.trim();
      setState(() {
        _term = term;
        _searching = term.isNotEmpty;
      });
      if (term.isEmpty) return;
      try {
        final page = await ref.read(adminServiceProvider).items(search: term, isActive: true, pageSize: 20);
        if (mounted && _term == term) setState(() { _results = page.items; _searching = false; });
      } on ApiException catch (error) {
        if (mounted) setState(() { _results = const []; _searching = false; });
        _showError(error);
      }
    });
  }

  Future<void> _pickCustomer() async {
    final picked = await showModalBottomSheet<_CustomerChoice>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => const _CustomerSheet(),
    );
    if (picked == null) return;
    setState(() {
      _customer = picked.customer;
      _typedName = picked.name;
      _typedPhone = picked.phone;
    });
  }

  Future<void> _complete() async {
    if (_lines.isEmpty) return;
    setState(() => _busy = true);
    try {
      final order = await ref.read(orderServiceProvider).counterSale(
            customerId: _customer?.customerId,
            name: _typedName,
            phone: _typedPhone,
            lines: [for (final l in _lines) {'itemId': l.itemId, 'variantId': 0, 'quantity': l.quantity, 'rate': l.rate}],
            discount: _discountValue,
            notes: _note.text.trim().isEmpty ? null : _note.text.trim(),
            clientSaleId: _saleId,
          );
      ref.ordersChanged();
      if (!mounted) return;

      final again = await showDialog<bool>(
        context: context,
        barrierDismissible: false,
        builder: (_) => _SaleDoneDialog(order: order, ref: ref, change: _receivedValue == null ? null : _receivedValue! - _total),
      );
      if (!mounted) return;
      if (again == true) {
        setState(() {
          _lines.clear();
          _customer = null;
          _typedName = null;
          _typedPhone = null;
          _discount.text = '0';
          _received.clear();
          _note.clear();
          _saleId = _newId();
        });
        _searchFocus.requestFocus();
      } else {
        Navigator.of(context).pop();
      }
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _confirmClear() async {
    if (_lines.isEmpty) {
      Navigator.of(context).pop();
      return;
    }
    final l10n = context.l10n;
    final sure = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l10n.clearSaleQuestion),
        actions: [
          TextButton(onPressed: () => Navigator.of(context).pop(false), child: Text(l10n.cancel)),
          FilledButton(onPressed: () => Navigator.of(context).pop(true), child: Text(l10n.clearSale)),
        ],
      ),
    );
    if (sure == true && mounted) Navigator.of(context).pop();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final customerName = _customer?.name ?? _typedName;
    final customerPhone = _customer?.phone ?? _typedPhone;
    final received = _receivedValue;
    final change = received == null ? null : received - _total;
    // Typing in the search box on a phone: the keyboard already takes half the screen, so the
    // totals panel waits below and the sale's items stay in view. It comes back with the keyboard gone.
    final searchTyping = _searchFocus.hasFocus && MediaQuery.viewInsetsOf(context).bottom > 0;

    return PopScope(
      canPop: _lines.isEmpty,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) _confirmClear();
      },
      child: Scaffold(
        appBar: AppBar(
          title: Text(l10n.newSale),
          actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
        ),
        body: ReadingColumn(
          child: Column(
            children: [
              // Who the sale is for: walk-in until someone is picked or typed.
              Padding(
                padding: const EdgeInsets.fromLTRB(16, 4, 16, 8),
                child: Material(
                  color: Colors.white,
                  borderRadius: BorderRadius.circular(14),
                  child: InkWell(
                    borderRadius: BorderRadius.circular(14),
                    onTap: _pickCustomer,
                    child: Padding(
                      padding: const EdgeInsets.fromLTRB(12, 10, 8, 10),
                      child: Row(
                        children: [
                          CircleAvatar(
                            radius: 18,
                            backgroundColor: AppColors.limeSoft,
                            child: Icon(customerName == null && customerPhone == null ? Icons.directions_walk : Icons.person, color: AppColors.forest, size: 20),
                          ),
                          const SizedBox(width: 10),
                          Expanded(
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text(customerName ?? (customerPhone == null ? l10n.walkInCustomer : l10n.customer), maxLines: 1, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 15)),
                                if (customerPhone != null) Text(localizeDigits(customerPhone, bangla), style: const TextStyle(color: AppColors.muted, fontSize: 13)),
                              ],
                            ),
                          ),
                          Text(l10n.changeCustomer, style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700)),
                          const Icon(Icons.chevron_right, color: AppColors.forest),
                        ],
                      ),
                    ),
                  ),
                ),
              ),
              // One box for everything: a USB scanner types into it, a name finds items, the camera scans.
              Padding(
                padding: const EdgeInsets.symmetric(horizontal: 16),
                child: TextField(
                  controller: _search,
                  focusNode: _searchFocus,
                  autofocus: true,
                  textInputAction: TextInputAction.search,
                  decoration: InputDecoration(
                    hintText: l10n.scanOrSearch,
                    prefixIcon: const Icon(Icons.search),
                    isDense: true,
                    suffixIcon: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        if (_term.isNotEmpty || _search.text.isNotEmpty)
                          IconButton(
                            icon: const Icon(Icons.close, color: AppColors.muted),
                            onPressed: () {
                              _debounce?.cancel();
                              setState(() {
                                _search.clear();
                                _term = '';
                                _results = const [];
                                _searching = false;
                              });
                            },
                          ),
                        IconButton(icon: const Icon(Icons.qr_code_scanner, color: AppColors.forest), tooltip: l10n.scanBarcode, onPressed: _scan),
                      ],
                    ),
                  ),
                  onChanged: (v) {
                    setState(() {});
                    _onSearchChanged(v);
                  },
                  onSubmitted: _onSubmitted,
                ),
              ),
              const SizedBox(height: 8),
              Expanded(
                child: _term.isNotEmpty
                    ? _pickList(_searching ? null : _results, bangla, empty: l10n.nothingMatches)
                    : _lines.isEmpty
                        ? _pickList(_browseLoading ? null : _browse, bangla, empty: l10n.saleEmpty, header: l10n.saleEmpty)
                        : _cartList(bangla),
              ),
              if (_lines.isNotEmpty && _term.isEmpty && !searchTyping) _totals(l10n, bangla, change),
            ],
          ),
        ),
        bottomNavigationBar: _lines.isEmpty
            ? null
            : Container(
                color: Colors.white,
                padding: const EdgeInsets.fromLTRB(16, 8, 16, 0),
                child: ReadingColumn(
                  child: SafeArea(
                    top: false,
                    minimum: const EdgeInsets.only(bottom: 12),
                    child: BuyButton(label: l10n.completeSale(formatMoney(_total, bangla: bangla)), icon: Icons.check, busy: _busy, onPressed: _complete),
                  ),
                ),
              ),
      ),
    );
  }

  /// Items to tap into the sale: search results, or the shop's items before anything is typed.
  Widget _pickList(List<Product>? items, bool bangla, {required String empty, String? header}) {
    if (items == null) return const ListSkeleton();
    if (items.isEmpty) return EmptyState(icon: Icons.point_of_sale_outlined, title: empty);
    final inSale = {for (final l in _lines) l.itemId: l.quantity};

    return ListView.separated(
      padding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
      keyboardDismissBehavior: ScrollViewKeyboardDismissBehavior.onDrag,
      itemCount: items.length + (header == null ? 0 : 1),
      separatorBuilder: (_, _) => const SizedBox(height: 6),
      itemBuilder: (context, index) {
        if (header != null && index == 0) {
          return Padding(padding: const EdgeInsets.fromLTRB(4, 4, 4, 4), child: Text(header, style: const TextStyle(color: AppColors.muted, fontSize: 13)));
        }
        final p = items[index - (header == null ? 0 : 1)];
        final count = inSale[p.itemId];
        return Material(
          color: Colors.white,
          borderRadius: BorderRadius.circular(14),
          child: InkWell(
            borderRadius: BorderRadius.circular(14),
            onTap: () => _addProduct(p),
            child: Padding(
              padding: const EdgeInsets.all(8),
              child: Row(
                children: [
                  ClipRRect(borderRadius: BorderRadius.circular(10), child: SizedBox(width: 48, height: 48, child: ProductImage(url: p.imageUrl))),
                  const SizedBox(width: 10),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(context.pick(p.name, p.nameBn), maxLines: 2, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 14, height: 1.25)),
                        const SizedBox(height: 2),
                        Text(formatMoney(p.price, bangla: bangla), style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700, fontSize: 14)),
                      ],
                    ),
                  ),
                  const SizedBox(width: 8),
                  count == null
                      ? const CircleAvatar(radius: 18, backgroundColor: AppColors.lime, child: Icon(Icons.add, color: AppColors.forest, size: 22))
                      : CircleAvatar(
                          radius: 18,
                          backgroundColor: AppColors.forest,
                          child: Text(localizeDigits(qtyText(count), bangla), style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w800, fontSize: 13)),
                        ),
                ],
              ),
            ),
          ),
        );
      },
    );
  }

  Widget _cartList(bool bangla) => ListView.separated(
        controller: _cartScroll,
        padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
        keyboardDismissBehavior: ScrollViewKeyboardDismissBehavior.onDrag,
        itemCount: _lines.length,
        separatorBuilder: (_, _) => const SizedBox(height: 6),
        itemBuilder: (context, i) {
          final line = _lines[i];
          return Dismissible(
            key: ObjectKey(line),
            direction: DismissDirection.endToStart,
            background: Container(
              alignment: Alignment.centerRight,
              padding: const EdgeInsets.only(right: 20),
              decoration: BoxDecoration(color: const Color(0xFFFDECEA), borderRadius: BorderRadius.circular(14)),
              child: const Icon(Icons.delete_outline, color: Color(0xFFB42318)),
            ),
            onDismissed: (_) => setState(() => _lines.remove(line)),
            child: Container(
              padding: const EdgeInsets.all(8),
              decoration: BoxDecoration(color: Colors.white, borderRadius: BorderRadius.circular(14)),
              child: Row(
                children: [
                  ClipRRect(borderRadius: BorderRadius.circular(10), child: SizedBox(width: 48, height: 48, child: ProductImage(url: line.imageUrl))),
                  const SizedBox(width: 10),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(context.pick(line.name, line.nameBn), maxLines: 2, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 14, height: 1.25)),
                        const SizedBox(height: 4),
                        Row(
                          children: [
                            // The price is a tap away from changing, for this sale only.
                            InkWell(
                              borderRadius: BorderRadius.circular(8),
                              onTap: () => _editRate(line),
                              child: Padding(
                                padding: const EdgeInsets.symmetric(vertical: 2),
                                child: Row(
                                  mainAxisSize: MainAxisSize.min,
                                  children: [
                                    Text(formatMoney(line.rate, bangla: bangla), style: const TextStyle(color: AppColors.muted, fontSize: 13)),
                                    const SizedBox(width: 3),
                                    const Icon(Icons.edit_outlined, size: 14, color: AppColors.muted),
                                  ],
                                ),
                              ),
                            ),
                            const Spacer(),
                            Text(formatMoney(line.total, bangla: bangla), style: const TextStyle(fontWeight: FontWeight.w700, color: AppColors.forest, fontSize: 14)),
                          ],
                        ),
                      ],
                    ),
                  ),
                  const SizedBox(width: 8),
                  QuantityStepper(
                    value: line.quantity,
                    bangla: bangla,
                    min: 0,
                    onChanged: (q) => setState(() {
                      if (q <= 0) {
                        _lines.remove(line);
                      } else {
                        line.quantity = q;
                      }
                    }),
                  ),
                ],
              ),
            ),
          );
        },
      );

  Widget _totals(AppLocalizations l10n, bool bangla, double? change) {
    const muted = TextStyle(color: AppColors.muted, fontSize: 14);
    return Container(
      padding: const EdgeInsets.fromLTRB(16, 10, 16, 4),
      decoration: const BoxDecoration(color: Colors.white, border: Border(top: BorderSide(color: AppColors.line))),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Row(children: [Expanded(child: Text(l10n.subtotal, style: muted)), Text(formatMoney(_subtotal, bangla: bangla), style: const TextStyle(fontSize: 14))]),
          const SizedBox(height: 6),
          Row(
            children: [
              Expanded(child: Text(l10n.discount, style: muted)),
              SizedBox(width: 110, child: _AmountField(controller: _discount, onChanged: () => setState(() {}))),
            ],
          ),
          const SizedBox(height: 6),
          Row(
            children: [
              Expanded(child: Text(l10n.cashReceived, style: muted)),
              SizedBox(width: 110, child: _AmountField(controller: _received, hint: qtyText(_total), onChanged: () => setState(() {}))),
            ],
          ),
          if (change != null) ...[
            const SizedBox(height: 6),
            Row(
              children: [
                Expanded(
                  child: Text(
                    change >= 0 ? l10n.changeToReturn : l10n.shortBy,
                    style: TextStyle(fontWeight: FontWeight.w700, fontSize: 15, color: change >= 0 ? AppColors.forest : const Color(0xFFB42318)),
                  ),
                ),
                Text(formatMoney(change.abs(), bangla: bangla), style: TextStyle(fontWeight: FontWeight.w800, fontSize: 16, color: change >= 0 ? AppColors.forest : const Color(0xFFB42318))),
              ],
            ),
          ],
          const SizedBox(height: 6),
          TextField(
            controller: _note,
            textCapitalization: TextCapitalization.sentences,
            style: const TextStyle(fontSize: 14),
            decoration: InputDecoration(hintText: l10n.saleNote, isDense: true, prefixIcon: const Icon(Icons.edit_note, size: 20), contentPadding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10)),
          ),
        ],
      ),
    );
  }
}

/// A small taka box for the totals panel.
class _AmountField extends StatelessWidget {
  const _AmountField({required this.controller, required this.onChanged, this.hint});

  final TextEditingController controller;
  final VoidCallback onChanged;
  final String? hint;

  @override
  Widget build(BuildContext context) => TextField(
        controller: controller,
        textAlign: TextAlign.right,
        keyboardType: const TextInputType.numberWithOptions(decimal: true),
        style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600),
        onChanged: (_) => onChanged(),
        onTap: () => controller.selection = TextSelection(baseOffset: 0, extentOffset: controller.text.length),
        decoration: InputDecoration(prefixText: '৳ ', hintText: hint, isDense: true, contentPadding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8)),
      );
}

class _CustomerChoice {
  const _CustomerChoice({this.customer, this.name, this.phone});

  final Customer? customer;
  final String? name;
  final String? phone;
}

class _CustomerSheet extends ConsumerStatefulWidget {
  const _CustomerSheet();

  @override
  ConsumerState<_CustomerSheet> createState() => _CustomerSheetState();
}

class _CustomerSheetState extends ConsumerState<_CustomerSheet> {
  final _search = TextEditingController();
  final _name = TextEditingController();
  final _phone = TextEditingController();
  Timer? _debounce;
  List<Customer> _results = const [];
  bool _searching = false;

  @override
  void dispose() {
    _debounce?.cancel();
    _search.dispose();
    _name.dispose();
    _phone.dispose();
    super.dispose();
  }

  void _onChanged(String value) {
    _debounce?.cancel();
    final term = value.trim();
    if (term.length < 2) {
      setState(() => _results = const []);
      return;
    }
    _debounce = Timer(const Duration(milliseconds: 300), () async {
      setState(() => _searching = true);
      try {
        final found = await ref.read(orderServiceProvider).findCustomers(term);
        if (mounted && _search.text.trim() == term) setState(() { _results = found; _searching = false; });
      } on ApiException catch (error) {
        if (!mounted) return;
        setState(() { _results = const []; _searching = false; });
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final typed = _name.text.trim().isNotEmpty || _phone.text.trim().isNotEmpty;

    return Padding(
      padding: EdgeInsets.fromLTRB(20, 0, 20, 20 + MediaQuery.viewInsetsOf(context).bottom),
      child: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(l10n.customer, style: Theme.of(context).textTheme.titleLarge),
            const SizedBox(height: 12),
            TextField(
              controller: _search,
              autofocus: true,
              decoration: InputDecoration(hintText: l10n.findCustomer, prefixIcon: const Icon(Icons.search), isDense: true),
              onChanged: _onChanged,
            ),
            if (_searching) const Padding(padding: EdgeInsets.symmetric(vertical: 12), child: Center(child: CircularProgressIndicator())),
            for (final c in _results)
              ListTile(
                leading: const CircleAvatar(backgroundColor: AppColors.limeSoft, child: Icon(Icons.person, color: AppColors.forest)),
                title: Text(c.name, style: const TextStyle(fontWeight: FontWeight.w600)),
                subtitle: c.phone == null ? null : Text(c.phone!),
                onTap: () => Navigator.of(context).pop(_CustomerChoice(customer: c)),
              ),
            const SizedBox(height: 10),
            Text(l10n.orTypeNameAndMobile, style: const TextStyle(color: AppColors.muted, fontSize: 12)),
            const SizedBox(height: 8),
            TextField(controller: _name, onChanged: (_) => setState(() {}), decoration: InputDecoration(labelText: l10n.customerNameLabel, isDense: true)),
            const SizedBox(height: 8),
            TextField(controller: _phone, keyboardType: TextInputType.phone, onChanged: (_) => setState(() {}), decoration: InputDecoration(labelText: l10n.mobileNumber, isDense: true)),
            const SizedBox(height: 16),
            BuyButton(
              label: typed ? l10n.useTheseDetails : l10n.noNameNeeded,
              icon: Icons.check,
              onPressed: () => Navigator.of(context).pop(
                typed ? _CustomerChoice(name: _name.text.trim().isEmpty ? null : _name.text.trim(), phone: _phone.text.trim().isEmpty ? null : _phone.text.trim()) : const _CustomerChoice(),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _SaleDoneDialog extends StatelessWidget {
  const _SaleDoneDialog({required this.order, required this.ref, this.change});

  final Order order;
  final WidgetRef ref;

  /// Cash to hand back, when the cash received was typed.
  final double? change;

  /// The invoice PDF, printed or shared; a failure is said, not swallowed.
  Future<void> _invoice(BuildContext context, {required bool print}) async {
    try {
      final bytes = await ref.read(orderServiceProvider).invoice(order.headerId);
      final name = '${order.orderNo}.pdf';
      if (print) {
        await Printing.layoutPdf(onLayout: (_) async => bytes, name: name);
      } else {
        await Printing.sharePdf(bytes: bytes, filename: name);
      }
    } on ApiException catch (error) {
      if (context.mounted) showToast(title: describeError(context, error), icon: Icons.error_outline);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;

    return AlertDialog(
      icon: const Icon(Icons.check_circle, color: AppColors.forest, size: 40),
      title: Text(l10n.saleDone(order.orderNo)),
      content: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (change != null && change! > 0) ...[
            Text(l10n.changeToReturn, style: const TextStyle(color: AppColors.muted)),
            Text(formatMoney(change!, bangla: context.isBangla), style: const TextStyle(fontSize: 28, fontWeight: FontWeight.w800, color: AppColors.forest)),
            const SizedBox(height: 10),
          ],
          Text(l10n.saleDoneHint, textAlign: TextAlign.center),
        ],
      ),
      actionsAlignment: MainAxisAlignment.center,
      actions: [
        OutlinedButton.icon(
          onPressed: () => _invoice(context, print: true),
          icon: const Icon(Icons.print_outlined),
          label: Text(l10n.printInvoice),
        ),
        OutlinedButton.icon(
          onPressed: () => _invoice(context, print: false),
          icon: const Icon(Icons.ios_share_outlined),
          label: Text(l10n.shareInvoice),
        ),
        const SizedBox(height: 4),
        Row(
          children: [
            Expanded(child: TextButton(onPressed: () => Navigator.of(context).pop(false), child: Text(l10n.close))),
            Expanded(
              child: FilledButton(
                onPressed: () => Navigator.of(context).pop(true),
                style: FilledButton.styleFrom(backgroundColor: AppColors.lime, foregroundColor: AppColors.forest),
                child: Text(l10n.nextSale),
              ),
            ),
          ],
        ),
      ],
    );
  }
}
