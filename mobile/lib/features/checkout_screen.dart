import 'dart:math';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../core/toast.dart';
import '../models/commerce.dart';
import '../state/cache_first.dart';
import '../state/providers.dart';
import 'order_requests.dart';
import 'order_screen.dart';
import 'shop_widgets.dart';

class CheckoutScreen extends ConsumerStatefulWidget {
  const CheckoutScreen({super.key});

  @override
  ConsumerState<CheckoutScreen> createState() => _CheckoutScreenState();
}

class _CheckoutScreenState extends ConsumerState<CheckoutScreen> {
  int? _addressId;
  bool _addressChosen = false;
  String _paymentMethod = 'CashOnDelivery';
  final _notes = TextEditingController();
  final _phone = TextEditingController();
  late final _asks = ref.read(askTheShopProvider);
  bool _busy = false;
  String? _clientOrderId;

  @override
  void initState() {
    super.initState();
    // Someone on this screen is about to order: give the database its minute to wake up now.
    ref.read(apiClientProvider).wake();
  }

  @override
  void dispose() {
    _notes.dispose();
    _phone.dispose();
    super.dispose();
  }

  bool get _needsPhone => (ref.read(authControllerProvider).session?.user.phone ?? '').isEmpty;

  Future<void> _placeOrder() async {
    final cart = ref.read(cartProvider).value;
    if (cart == null || cart.isEmpty) return;

    // An account without a phone borrows the chosen address's number - no retyping.
    if (_needsPhone && _phone.text.trim().length < 8) {
      final chosen = ref.read(addressesProvider).value?.where((a) => a.addressId == _addressId).firstOrNull;
      if (chosen != null && chosen.phone.trim().length >= 8) {
        _phone.text = chosen.phone.trim();
      } else {
        showToast(title: context.l10n.needPhoneFirst, icon: Icons.phone_outlined);
        return;
      }
    }
    if (_addressId == null) {
      showToast(title: context.l10n.needAddressFirst, icon: Icons.add_location_alt_outlined);
      await _addAddress();
      return;
    }

    setState(() => _busy = true);

    try {
      if (_needsPhone) {
        await ref.read(authControllerProvider.notifier).setPhone(_phone.text);
      }

      // Same id on every retry, so a reply lost on the way back can never mean two orders.
      // (Two 30-bit draws: on the web, ints are JavaScript numbers and 1 << 32 is not 2^32.)
      final random = Random.secure();
      _clientOrderId ??= '${DateTime.now().millisecondsSinceEpoch}-${random.nextInt(1 << 30)}${random.nextInt(1 << 30)}';
      final order = await liveWithWake(
        ref.read(serverStateProvider.notifier),
        () => ref.read(orderServiceProvider).checkout(
              addressId: _addressId,
              paymentMethod: _paymentMethod,
              notes: _notes.text.trim().isEmpty ? null : _notes.text.trim(),
              requests: _asks.requests,
              acknowledgePriceChanges: true,
              clientOrderId: _clientOrderId,
            ),
      );
      _clientOrderId = null;

      _asks.clear();
      ref.read(cartProvider.notifier).emptied();
      ref.ordersChanged();

      if (!mounted) return;

      Navigator.of(context).pushAndRemoveUntil(
        MaterialPageRoute(builder: (_) => OrderScreen(headerId: order.headerId, placedJustNow: true)),
        (route) => route.isFirst,
      );
    } on ApiException catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
      await ref.read(cartProvider.notifier).refresh();
    } catch (error) {
      // Anything unexpected is said out loud - a tap that silently does nothing is the worst outcome.
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('${context.l10n.errorGeneric}: $error')));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _addAddress({Address? existing}) async {
    final saved = await showModalBottomSheet<Address>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => AddressSheet(existing: existing),
    );

    if (saved != null) {
      ref.invalidate(addressesProvider);
      setState(() {
        _addressId = saved.addressId;
        _addressChosen = true;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final theme = Theme.of(context);
    final cart = ref.watch(cartProvider).value ?? const Cart.empty();
    final addresses = ref.watch(addressesProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.checkout),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: addresses.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
        data: (list) {
          if (!_addressChosen && list.isNotEmpty) {
            _addressId = (list.where((a) => a.isDefaultShipping).firstOrNull ?? list.first).addressId;
          }

          final needsPhone = _needsPhone;

          return ListView(
            padding: const EdgeInsets.fromLTRB(16, 4, 16, 24),
            children: [
              if (needsPhone) ...[
                _SectionTitle(l10n.yourMobileNumber),
                Card(
                  child: Padding(
                    padding: const EdgeInsets.fromLTRB(16, 12, 16, 14),
                    child: TextField(
                      controller: _phone,
                      keyboardType: TextInputType.phone,
                      autofillHints: const [AutofillHints.telephoneNumber],
                      onChanged: (_) => setState(() {}),
                      decoration: InputDecoration(
                        label: requiredLabel(l10n.yourMobileNumber),
                        hintText: '017XXXXXXXX',
                        helperText: l10n.mobileNumberHint,
                        helperMaxLines: 2,
                        prefixIcon: const Icon(Icons.phone_outlined),
                      ),
                    ),
                  ),
                ),
                const SizedBox(height: 16),
              ],
              _SectionTitle(l10n.deliverTo),
              if (list.isEmpty)
                Card(
                  child: ListTile(
                    leading: const Icon(Icons.add_location_alt_outlined, color: AppColors.forest),
                    title: Text(l10n.addAddress, style: const TextStyle(fontWeight: FontWeight.w600)),
                    trailing: const Icon(Icons.chevron_right),
                    onTap: () => _addAddress(),
                  ),
                )
              else
                Card(
                  child: Column(
                    children: [
                      for (final a in list) ...[
                        RadioListTile<int>(
                          value: a.addressId,
                          groupValue: _addressId,
                          activeColor: AppColors.forest,
                          onChanged: (v) => setState(() {
                            _addressId = v;
                            _addressChosen = true;
                          }),
                          title: Text('${a.label} · ${a.recipientName}', style: const TextStyle(fontWeight: FontWeight.w600)),
                          subtitle: Text('${a.oneLine}\n${localizeDigits(a.phone, bangla)}'),
                          isThreeLine: true,
                          secondary: IconButton(icon: const Icon(Icons.edit_outlined, size: 20), onPressed: () => _addAddress(existing: a)),
                        ),
                        const Divider(height: 1),
                      ],
                      ListTile(
                        leading: const Icon(Icons.add, color: AppColors.forest),
                        title: Text(l10n.newAddress, style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w600)),
                        onTap: () => _addAddress(),
                      ),
                    ],
                  ),
                ),
              const SizedBox(height: 18),
              _SectionTitle(l10n.payment),
              Card(
                child: Column(
                  children: [
                    RadioListTile<String>(
                      value: 'CashOnDelivery',
                      groupValue: _paymentMethod,
                      activeColor: AppColors.forest,
                      onChanged: (v) => setState(() => _paymentMethod = v!),
                      title: Text(l10n.cashOnDelivery, style: const TextStyle(fontWeight: FontWeight.w600)),
                      subtitle: Text(l10n.cashOnDeliveryHint),
                      secondary: const Icon(Icons.payments_outlined),
                    ),
                    const Divider(height: 1),
                    RadioListTile<String>(
                      value: 'Online',
                      groupValue: _paymentMethod,
                      activeColor: AppColors.forest,
                      onChanged: null,
                      title: Row(
                        children: [
                          Text(l10n.payOnline, style: const TextStyle(fontWeight: FontWeight.w600, color: AppColors.muted)),
                          const SizedBox(width: 8),
                          Container(
                            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                            decoration: BoxDecoration(color: const Color(0xFFECEEEA), borderRadius: BorderRadius.circular(8)),
                            child: Text(l10n.payOnlineSoon, style: const TextStyle(color: AppColors.muted, fontSize: 11, fontWeight: FontWeight.w600)),
                          ),
                        ],
                      ),
                      subtitle: Text(l10n.payOnlineHint, style: const TextStyle(color: AppColors.muted)),
                      secondary: const Icon(Icons.phone_android_outlined, color: AppColors.muted),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 18),
              TextField(
                controller: _notes,
                maxLines: 2,
                decoration: InputDecoration(labelText: l10n.orderNotes, hintText: l10n.orderNotesHint),
              ),
              const SizedBox(height: 12),
              AskTheShop(controller: _asks),
              const SizedBox(height: 18),
              Card(
                child: Padding(
                  padding: const EdgeInsets.fromLTRB(18, 14, 18, 14),
                  child: Column(
                    children: [
                      for (final line in cart.items)
                        Padding(
                          padding: const EdgeInsets.symmetric(vertical: 4),
                          child: Row(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Expanded(
                                child: Text(
                                  '${localizeDigits(_qty(line.quantity), bangla)} × ${context.pick(line.name, line.nameBn)}',
                                  maxLines: 2,
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(color: AppColors.ink, fontSize: 14, height: 1.3),
                                ),
                              ),
                              const SizedBox(width: 12),
                              Text(formatMoney(line.lineTotal, bangla: bangla), style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w600)),
                            ],
                          ),
                        ),
                      const Divider(height: 18),
                      Row(
                        children: [
                          Expanded(child: Text(l10n.deliveryFee, style: theme.textTheme.bodyMedium?.copyWith(color: AppColors.muted))),
                          Text(cart.summary.deliveryCharge == 0 ? l10n.freeDelivery : formatMoney(cart.summary.deliveryCharge, bangla: bangla),
                              style: theme.textTheme.bodyMedium?.copyWith(color: cart.summary.deliveryCharge == 0 ? AppColors.forest : AppColors.ink)),
                        ],
                      ),
                      if (cart.summary.couponDiscount > 0)
                        Row(
                          children: [
                            Expanded(child: Text('${l10n.coupon} · ${cart.summary.couponCode}', style: theme.textTheme.bodyMedium?.copyWith(color: AppColors.muted))),
                            Text('- ${formatMoney(cart.summary.couponDiscount, bangla: bangla)}', style: theme.textTheme.bodyMedium?.copyWith(color: AppColors.forest)),
                          ],
                        ),
                      const SizedBox(height: 6),
                      Row(
                        children: [
                          Expanded(child: Text(l10n.total, style: theme.textTheme.titleMedium?.copyWith(fontWeight: FontWeight.w700))),
                          Text(formatMoney(cart.summary.total, bangla: bangla), style: theme.textTheme.titleLarge?.copyWith(color: AppColors.forest, fontWeight: FontWeight.w700)),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
            ],
          );
        },
      )),
      bottomNavigationBar: Container(
        color: Colors.white,
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 0),
        child: ReadingColumn(child: SafeArea(
          top: false,
          minimum: const EdgeInsets.only(bottom: 12),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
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
                      ],
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    flex: 3,
                    child: BuyButton(label: l10n.placeOrder, icon: Icons.check_circle_outline, busy: _busy, onPressed: cart.isEmpty ? null : _placeOrder),
                  ),
                ],
              ),
              // Say what is still missing instead of a silent grey button.
              if (!_busy && _addressId == null)
                Padding(
                  padding: const EdgeInsets.only(top: 8),
                  child: Text(
                    l10n.needAddressFirst,
                    textAlign: TextAlign.center,
                    style: const TextStyle(color: Color(0xFFB42318), fontSize: 13, fontWeight: FontWeight.w600),
                  ),
                ),
              // Honest progress: the order is only "placed" when the server says so, and a waking
              // server is named as such instead of looking stuck.
              AnimatedSize(
                duration: const Duration(milliseconds: 250),
                child: _busy
                    ? Padding(
                        padding: const EdgeInsets.only(top: 8),
                        child: Text(
                          ref.watch(serverStateProvider) == ServerState.waking ? l10n.serverWakingHint : l10n.placingOrder,
                          textAlign: TextAlign.center,
                          style: const TextStyle(color: AppColors.muted, fontSize: 13),
                        ),
                      )
                    : const SizedBox.shrink(),
              ),
            ],
          ),
        )),
      ),
    );
  }

  static String _qty(double q) => q == q.roundToDouble() ? q.toStringAsFixed(0) : q.toStringAsFixed(2);
}

class _SectionTitle extends StatelessWidget {
  const _SectionTitle(this.text);

  final String text;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.fromLTRB(4, 8, 4, 8),
        child: Text(text, style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.w700)),
      );
}

class AddressSheet extends ConsumerStatefulWidget {
  const AddressSheet({super.key, this.existing});

  final Address? existing;

  @override
  ConsumerState<AddressSheet> createState() => _AddressSheetState();
}

class _AddressSheetState extends ConsumerState<AddressSheet> {
  final _form = GlobalKey<FormState>();
  late final _label = TextEditingController(text: widget.existing?.label ?? '');
  late final _name = TextEditingController(text: widget.existing?.recipientName ?? ref.read(authControllerProvider).session?.user.fullName ?? '');
  late final _phone = TextEditingController(text: widget.existing?.phone ?? '');
  late final _line1 = TextEditingController(text: widget.existing?.addressLine1 ?? '');
  late final _area = TextEditingController(text: widget.existing?.area ?? '');
  late final _city = TextEditingController(text: widget.existing?.city ?? 'Dhaka');
  bool _busy = false;

  @override
  void initState() {
    super.initState();
    if (_label.text.isEmpty) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) setState(() => _label.text = context.l10n.addressLabelHome);
      });
    }
  }

  @override
  void dispose() {
    for (final c in [_label, _name, _phone, _line1, _area, _city]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    setState(() => _busy = true);

    try {
      final l10n = context.l10n;
      final saved = await ref.read(customerServiceProvider).saveAddress({
        'label': _label.text.trim().isEmpty ? l10n.addressLabelHome : _label.text.trim(),
        'recipientName': _name.text.trim(),
        'phone': _phone.text.trim(),
        'addressLine1': _line1.text.trim(),
        'area': _area.text.trim(),
        'city': _city.text.trim(),
        'isDefaultShipping': true,
      }, addressId: widget.existing?.addressId);

      if (mounted) Navigator.of(context).pop(saved);
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    String? required(String? v) => v == null || v.trim().isEmpty ? l10n.requiredField : null;

    return Padding(
      padding: EdgeInsets.fromLTRB(20, 0, 20, MediaQuery.of(context).viewInsets.bottom + 20),
      child: Form(
        key: _form,
        child: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  Expanded(
                    child: Text(widget.existing == null ? l10n.newAddress : l10n.editAddress,
                        style: Theme.of(context).textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w700)),
                  ),
                  const SheetClose(),
                ],
              ),
              const SizedBox(height: 16),
              Row(
                children: [
                  for (final label in [l10n.addressLabelHome, l10n.addressLabelOffice])
                    Padding(
                      padding: const EdgeInsets.only(right: 8),
                      child: ChoiceChip(
                        label: Text(label),
                        selected: _label.text == label,
                        showCheckmark: false,
                        selectedColor: AppColors.forest,
                        labelStyle: TextStyle(color: _label.text == label ? Colors.white : AppColors.ink),
                        onSelected: (_) => setState(() => _label.text = label),
                      ),
                    ),
                ],
              ),
              const SizedBox(height: 12),
              TextFormField(controller: _name, decoration: InputDecoration(label: requiredLabel(l10n.recipientName)), validator: required, textInputAction: TextInputAction.next),
              const SizedBox(height: 12),
              TextFormField(controller: _phone, decoration: InputDecoration(label: requiredLabel(l10n.phone)), keyboardType: TextInputType.phone, validator: required, textInputAction: TextInputAction.next),
              const SizedBox(height: 12),
              TextFormField(controller: _line1, decoration: InputDecoration(label: requiredLabel(l10n.addressLine)), validator: required, textInputAction: TextInputAction.next),
              const SizedBox(height: 12),
              Row(
                children: [
                  Expanded(child: TextFormField(controller: _area, decoration: InputDecoration(labelText: l10n.area), textInputAction: TextInputAction.next)),
                  const SizedBox(width: 12),
                  Expanded(child: TextFormField(controller: _city, decoration: InputDecoration(label: requiredLabel(l10n.city)), validator: required, onFieldSubmitted: (_) => _save())),
                ],
              ),
              const SizedBox(height: 20),
              BuyButton(label: l10n.saveAddress, busy: _busy, onPressed: _save),
            ],
          ),
        ),
      ),
    );
  }
}
