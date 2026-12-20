import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:printing/printing.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/toast.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../models/commerce.dart';
import '../state/providers.dart';
import 'adjust_order_screen.dart';
import 'order_requests.dart';
import 'shop_widgets.dart';

class OrderScreen extends ConsumerStatefulWidget {
  const OrderScreen({super.key, required this.headerId, this.placedJustNow = false});

  final int headerId;
  final bool placedJustNow;

  @override
  ConsumerState<OrderScreen> createState() => _OrderScreenState();
}

class _OrderScreenState extends ConsumerState<OrderScreen> {
  bool _busy = false;

  Future<void> _run(Future<Order> Function() action, String done) async {
    setState(() => _busy = true);
    try {
      final updated = await action();
      await ref.ordersChanged(updated: updated);
      ref.invalidate(orderProvider(widget.headerId));
      if (mounted) showToast(title: done);
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _invoice(Order order, {required bool print}) async {
    setState(() => _busy = true);
    try {
      final bytes = await ref.read(orderServiceProvider).invoice(order.headerId);
      final name = '${order.orderNo}.pdf';
      if (print) {
        await Printing.layoutPdf(onLayout: (_) async => bytes, name: name);
      } else {
        await Printing.sharePdf(bytes: bytes, filename: name);
      }
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _advance(Order order, String status) async {
    final l10n = context.l10n;

    if (status != 'Delivered') {
      await _run(() => ref.read(orderServiceProvider).updateStatus(order.headerId, status), l10n.orderUpdated);
      if (status == 'OutForDelivery' && mounted) await _invoice(order, print: true);
      return;
    }

    final result = await showModalBottomSheet<_Handover>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => _HandoverSheet(order: order, askCash: order.isCashOnDelivery && !order.isPaid),
    );
    if (result == null) return;

    await _run(() async {
      final service = ref.read(orderServiceProvider);
      var current = order;
      if (result.returns.isNotEmpty) {
        current = await service.returnItems(order.headerId, result.returns, reason: result.reason);
      }
      if (current.isReturned) return current;
      return service.updateStatus(order.headerId, status, amountPaid: result.amountPaid);
    }, l10n.orderUpdated);
  }

  Future<void> _recordPayment(Order order) async {
    final amount = await showModalBottomSheet<double>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => _CashSheet(due: order.dueAmount),
    );
    if (amount == null || amount <= 0) return;

    await _run(() async {
      await ref.read(orderServiceProvider).recordCash(order.headerId, amount: amount);
      return order;
    }, context.l10n.paymentRecorded);
  }

  Future<void> _returnItems(Order order) async {
    final result = await showModalBottomSheet<_Handover>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => _HandoverSheet(order: order, askCash: false),
    );
    if (result == null || result.returns.isEmpty) return;

    await _run(() => ref.read(orderServiceProvider).returnItems(order.headerId, result.returns, reason: result.reason), context.l10n.returnRecorded);
  }

  Future<void> _cancel(Order order, {required bool asStaff}) async {
    final l10n = context.l10n;
    final sure = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l10n.cancelOrderQuestion),
        content: Text(l10n.cancelOrderWarning),
        actions: [
          TextButton(onPressed: () => Navigator.of(context).pop(false), child: Text(l10n.keepOrder)),
          FilledButton(
            style: FilledButton.styleFrom(backgroundColor: const Color(0xFFB42318)),
            onPressed: () => Navigator.of(context).pop(true),
            child: Text(l10n.yesCancel),
          ),
        ],
      ),
    );

    if (sure != true) return;

    final service = ref.read(orderServiceProvider);
    await _run(() => asStaff ? service.cancel(order.headerId) : service.cancelMine(order.headerId), l10n.orderCancelled);
  }

  Future<void> _answer(Order order, OrderRequest request) async {
    final answer = await showModalBottomSheet<RequestAnswer>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => ResolveRequestSheet(request: request),
    );
    if (answer == null || !mounted) return;

    await _run(
      () => ref.read(orderServiceProvider).resolveRequest(order.headerId, request.requestId, available: answer.available, itemId: answer.itemId, quantity: answer.quantity, rate: answer.rate),
      context.l10n.orderUpdated,
    );
  }

  Future<void> _notAvailable(Order order, OrderRequest request) => _run(
        () => ref.read(orderServiceProvider).resolveRequest(order.headerId, request.requestId, available: false),
        context.l10n.orderUpdated,
      );

  /// The same items into the cart, then the cart - anything no longer sold is left out and said so.
  Future<void> _orderAgain(Order order) async {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    setState(() => _busy = true);
    try {
      await ref.read(cartProvider.notifier).addLines([
        for (final r in order.rows) {'itemId': r.itemId, 'variantId': r.variantId, 'quantity': r.quantity},
      ]);
      final cart = ref.read(cartProvider).value ?? const Cart.empty();
      final missing = order.rows.where((r) => cart.lineFor(r.itemId, r.variantId) == null).length;
      showToast(title: missing == 0 ? l10n.orderAgainAdded : l10n.orderAgainSkipped(localizeDigits('$missing', bangla)), icon: Icons.shopping_cart_outlined);
      ref.read(homeTabProvider.notifier).go(HomeTab.cart);
      if (mounted) Navigator.of(context).popUntil((r) => r.isFirst);
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  static ButtonStyle _outline(Color color, Color border) => OutlinedButton.styleFrom(
        minimumSize: const Size.fromHeight(50),
        foregroundColor: color,
        side: BorderSide(color: border),
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
      );

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final orderAsync = ref.watch(orderProvider(widget.headerId));
    final session = ref.watch(authControllerProvider).session;
    final isStaff = session?.permissions.contains('order.update') ?? false;
    final canConfirmCash = session?.permissions.contains('payment.confirm') ?? false;

    return Scaffold(
      appBar: AppBar(
        title: orderAsync.value == null ? null : Text(l10n.orderNumber(orderAsync.value!.orderNo)),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: orderAsync.when(
        loading: () => const ListSkeleton(),
        error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
        data: (order) => RefreshIndicator(
          onRefresh: () async => ref.invalidate(orderProvider(widget.headerId)),
          child: ListView(
            padding: const EdgeInsets.fromLTRB(16, 4, 16, 32),
            children: [
              if (widget.placedJustNow) _PlacedBanner(order: order),
              if (isStaff && order.notes != null && order.canAdjust) _NoteCard(order: order),
              if (!isStaff && order.history.any((h) => h.remarks?.startsWith('Adjusted:') ?? false)) _AdjustedNotice(text: l10n.adjustedNotice),
              if (isStaff && order.history.any((h) => h.remarks?.startsWith('Changed by customer:') ?? false)) _AdjustedNotice(text: l10n.orderChangedByCustomer),
              if (order.isCounterSale)
                Card(
                  child: ListTile(
                    leading: const Icon(Icons.point_of_sale_outlined, color: AppColors.forest),
                    title: Text(l10n.counterSale, style: const TextStyle(fontWeight: FontWeight.w600)),
                    subtitle: Text(formatWhen(order.orderDate, bangla: context.isBangla)),
                  ),
                )
              else
                _Timeline(order: order),
              const SizedBox(height: 12),
              if (order.delivery case final d? when d.riderName != null)
                Card(
                  child: ListTile(
                    leading: const Icon(Icons.two_wheeler_outlined, color: AppColors.forest),
                    title: Text(d.riderName!, style: const TextStyle(fontWeight: FontWeight.w600)),
                    subtitle: Text([l10n.rider, if (d.riderPhone != null) localizeDigits(d.riderPhone!, context.isBangla)].join(' · ')),
                  ),
                ),
              if (order.delivery?.riderName != null) const SizedBox(height: 12),
              if (order.requests.isNotEmpty && isStaff && order.requests.any((r) => r.isAsked)) ...[
                OrderRequestsCard(order: order, isStaff: true, busy: _busy, onAnswer: (r) => _answer(order, r), onNotAvailable: (r) => _notAvailable(order, r)),
                const SizedBox(height: 12),
              ],
              _Items(order: order),
              const SizedBox(height: 12),
              if (order.requests.isNotEmpty && !(isStaff && order.requests.any((r) => r.isAsked))) ...[
                OrderRequestsCard(order: order, isStaff: isStaff, busy: _busy, onAnswer: (r) => _answer(order, r), onNotAvailable: (r) => _notAvailable(order, r)),
                const SizedBox(height: 12),
              ],
              _Totals(order: order),
              const SizedBox(height: 12),
              if (!order.isCancelled && order.rows.isNotEmpty && (isStaff ? order.status >= OrderStatuses.confirmed : order.status >= OrderStatuses.outForDelivery && order.status != OrderStatuses.returned)) ...[
                _InvoiceCard(order: order, busy: _busy, onPrint: () => _invoice(order, print: true), onShare: () => _invoice(order, print: false)),
                const SizedBox(height: 12),
              ],
              Card(
                child: Column(
                  children: [
                    if (order.isCounterSale)
                      ListTile(
                        leading: const Icon(Icons.person_outline),
                        title: Text(order.shippingName.isEmpty ? l10n.walkInCustomer : order.shippingName),
                        subtitle: order.shippingPhone.isEmpty ? null : Text(localizeDigits(order.shippingPhone, context.isBangla)),
                      )
                    else
                      ListTile(
                        leading: const Icon(Icons.location_on_outlined),
                        title: Text(l10n.deliveryAddress),
                        subtitle: Text('${order.shippingName} · ${localizeDigits(order.shippingPhone, context.isBangla)}\n${order.shippingAddress}'),
                        isThreeLine: true,
                      ),
                    const Divider(height: 1),
                    ListTile(
                      leading: Icon(order.isCashOnDelivery ? Icons.payments_outlined : Icons.phone_android_outlined),
                      title: Text(order.isCounterSale ? l10n.paidInCash : order.isCashOnDelivery ? l10n.cashOnDelivery : l10n.payOnline),
                      subtitle: Text(
                        order.isPaid
                            ? (order.paidAmount > order.totalAmount ? l10n.refundNote : l10n.paid)
                            : order.paidAmount > 0
                                ? l10n.paidOf(formatMoney(order.paidAmount, bangla: context.isBangla), formatMoney(order.totalAmount, bangla: context.isBangla))
                                : order.isDue
                                    ? l10n.paymentDue
                                    : l10n.paymentPending,
                      ),
                      trailing: order.isPaid
                          ? const Icon(Icons.check_circle, color: AppColors.forest)
                          : order.isDue
                              ? DueTag(amount: order.dueAmount)
                              : null,
                    ),
                    if (order.isDue && canConfirmCash)
                      Padding(
                        padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
                        child: FilledButton.tonalIcon(
                          onPressed: _busy ? null : () => _recordPayment(order),
                          icon: const Icon(Icons.payments_outlined),
                          label: Text(l10n.recordPayment),
                        ),
                      ),
                    if (order.notes != null) ...[
                      const Divider(height: 1),
                      ListTile(leading: const Icon(Icons.sticky_note_2_outlined), title: Text(l10n.orderNotes), subtitle: Text(order.notes!)),
                    ],
                    if (order.cancelReason != null) ...[
                      const Divider(height: 1),
                      ListTile(leading: const Icon(Icons.cancel_outlined, color: Color(0xFFB42318)), title: Text(l10n.cancelledReason(order.cancelReason!))),
                    ],
                  ],
                ),
              ),
              const SizedBox(height: 20),
              if (isStaff) ...[
                if (order.canAdjust)
                  OutlinedButton.icon(
                    onPressed: _busy ? null : () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => AdjustOrderScreen(order: order))),
                    icon: const Icon(Icons.edit_outlined),
                    label: Text(l10n.adjustItems),
                    style: OutlinedButton.styleFrom(
                      minimumSize: const Size.fromHeight(50),
                      foregroundColor: AppColors.forest,
                      side: const BorderSide(color: AppColors.forest),
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
                    ),
                  ),
                if (order.canAdjust) const SizedBox(height: 10),
                if (order.isDelivered && !order.isReturned && order.rows.isNotEmpty)
                  OutlinedButton.icon(
                    onPressed: _busy ? null : () => _returnItems(order),
                    icon: const Icon(Icons.assignment_return_outlined),
                    label: Text(l10n.itemsCameBack),
                    style: OutlinedButton.styleFrom(
                      minimumSize: const Size.fromHeight(50),
                      foregroundColor: AppColors.forest,
                      side: const BorderSide(color: AppColors.forest),
                      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
                    ),
                  ),
                if (order.isDelivered && !order.isReturned && order.rows.isNotEmpty) const SizedBox(height: 10),
                _StaffActions(order: order, busy: _busy, onAdvance: (status, label) => _advance(order, status), onCancel: () => _cancel(order, asStaff: true)),
              ]
              else ...[
                if (order.canReopen) ...[
                  BuyButton(
                    label: l10n.reopenOrder,
                    icon: Icons.replay,
                    busy: _busy,
                    onPressed: () => _run(() => ref.read(orderServiceProvider).reopen(order.headerId), l10n.orderReopened),
                  ),
                  const SizedBox(height: 10),
                ],
                if (order.canEdit) ...[
                  OutlinedButton.icon(
                    onPressed: _busy ? null : () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => AdjustOrderScreen(order: order, asCustomer: true))),
                    icon: const Icon(Icons.edit_outlined),
                    label: Text(l10n.changeItems),
                    style: _outline(AppColors.forest, AppColors.forest),
                  ),
                  const SizedBox(height: 10),
                ],
                if (!order.canEdit && !widget.placedJustNow && order.rows.isNotEmpty) ...[
                  OutlinedButton.icon(
                    onPressed: _busy ? null : () => _orderAgain(order),
                    icon: const Icon(Icons.shopping_cart_outlined),
                    label: Text(l10n.orderAgain),
                    style: _outline(AppColors.forest, AppColors.forest),
                  ),
                  const SizedBox(height: 10),
                ],
                if (order.canCancel)
                  OutlinedButton(
                    onPressed: _busy ? null : () => _cancel(order, asStaff: false),
                    style: _outline(const Color(0xFFB42318), const Color(0xFFF3B8B3)),
                    child: Text(l10n.cancelOrder),
                  ),
              ],
              if (widget.placedJustNow) ...[
                const SizedBox(height: 10),
                TextButton(
                  onPressed: () {
                    ref.read(homeTabProvider.notifier).go(HomeTab.shop);
                    Navigator.of(context).popUntil((r) => r.isFirst);
                  },
                  child: Text(l10n.continueShopping),
                ),
              ],
            ],
          ),
        ),
      )),
    );
  }
}

class _PlacedBanner extends ConsumerStatefulWidget {
  const _PlacedBanner({required this.order});

  final Order order;

  @override
  ConsumerState<_PlacedBanner> createState() => _PlacedBannerState();
}

class _PlacedBannerState extends ConsumerState<_PlacedBanner> with SingleTickerProviderStateMixin {
  late final AnimationController _controller = AnimationController(vsync: this, duration: const Duration(milliseconds: 1500));

  late final Animation<double> _disc = CurvedAnimation(parent: _controller, curve: const Interval(0, 0.35, curve: Curves.easeOutBack));
  late final Animation<double> _tick = CurvedAnimation(parent: _controller, curve: const Interval(0.3, 0.6, curve: Curves.easeOutCubic));
  late final Animation<double> _ripple = CurvedAnimation(parent: _controller, curve: const Interval(0.3, 1, curve: Curves.easeOut));
  late final Animation<double> _words = CurvedAnimation(parent: _controller, curve: const Interval(0.45, 0.8, curve: Curves.easeOutCubic));

  @override
  void initState() {
    super.initState();
    _controller.forward();
    Future.delayed(const Duration(milliseconds: 650), () {
      if (mounted) celebrate();
    });
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final name = ref.watch(authControllerProvider).session?.user.fullName.split(' ').first ?? '';

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      padding: const EdgeInsets.all(20),
      decoration: BoxDecoration(color: AppColors.forest, borderRadius: BorderRadius.circular(20)),
      child: Row(
        children: [
          SizedBox(
            width: 52,
            height: 52,
            child: AnimatedBuilder(
              animation: _controller,
              builder: (_, _) => CustomPaint(painter: _TickPainter(disc: _disc.value, tick: _tick.value, ripple: _ripple.value)),
            ),
          ),
          const SizedBox(width: 16),
          Expanded(
            child: AnimatedBuilder(
              animation: _words,
              builder: (_, child) => Opacity(
                opacity: _words.value,
                child: Transform.translate(offset: Offset(16 * (1 - _words.value), 0), child: child),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(l10n.orderPlaced, style: const TextStyle(color: Colors.white, fontSize: 20, fontWeight: FontWeight.w700)),
                  const SizedBox(height: 2),
                  Text(l10n.orderPlacedThanks(name), style: const TextStyle(color: Colors.white70)),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _TickPainter extends CustomPainter {
  _TickPainter({required this.disc, required this.tick, required this.ripple});

  final double disc;
  final double tick;
  final double ripple;

  @override
  void paint(Canvas canvas, Size size) {
    final centre = size.center(Offset.zero);
    final radius = size.width / 2;

    if (ripple > 0 && ripple < 1) {
      canvas.drawCircle(
        centre,
        radius * (1 + ripple * 0.9),
        Paint()
          ..style = PaintingStyle.stroke
          ..strokeWidth = 3 * (1 - ripple)
          ..color = AppColors.lime.withValues(alpha: 0.6 * (1 - ripple)),
      );
    }

    canvas.drawCircle(centre, radius * disc.clamp(0, 1.15), Paint()..color = AppColors.lime);

    if (tick > 0) {
      final path = Path()
        ..moveTo(size.width * 0.28, size.height * 0.52)
        ..lineTo(size.width * 0.44, size.height * 0.67)
        ..lineTo(size.width * 0.73, size.height * 0.36);
      for (final metric in path.computeMetrics()) {
        canvas.drawPath(
          metric.extractPath(0, metric.length * tick),
          Paint()
            ..style = PaintingStyle.stroke
            ..strokeWidth = 4
            ..strokeCap = StrokeCap.round
            ..strokeJoin = StrokeJoin.round
            ..color = AppColors.forest,
        );
      }
    }
  }

  @override
  bool shouldRepaint(_TickPainter old) => old.disc != disc || old.tick != tick || old.ripple != ripple;
}

class _Timeline extends StatefulWidget {
  const _Timeline({required this.order});

  final Order order;

  @override
  State<_Timeline> createState() => _TimelineState();
}

class _TimelineState extends State<_Timeline> with TickerProviderStateMixin {
  late final AnimationController _live = AnimationController(vsync: this, duration: const Duration(milliseconds: 1600))..repeat();
  late final AnimationController _draw = AnimationController(vsync: this, duration: const Duration(milliseconds: 900))..forward();

  @override
  void didUpdateWidget(covariant _Timeline oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.order.status != widget.order.status) _draw.forward(from: 0);
  }

  @override
  void dispose() {
    _live.dispose();
    _draw.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final order = widget.order;
    final bangla = context.isBangla;
    final reached = {for (final h in order.history) (h.toStatus == OrderStatuses.shipped ? OrderStatuses.outForDelivery : h.toStatus): h.at};
    final steps = order.isCancelled
        ? [OrderStatuses.pending, OrderStatuses.cancelled]
        : order.isReturned
            ? [...OrderStatuses.path.where(reached.containsKey), OrderStatuses.returned]
            : OrderStatuses.path;
    final finished = order.status == OrderStatuses.completed || order.isCancelled || order.isReturned || order.status == OrderStatuses.delivered;

    var lastReached = -1;
    for (var i = 0; i < steps.length; i++) {
      if (reached.containsKey(steps[i]) || (order.status == OrderStatuses.completed && steps[i] == OrderStatuses.delivered) || (order.isReturned && steps[i] == OrderStatuses.returned)) lastReached = i;
    }
    final active = finished ? -1 : math.max(lastReached, 0);

    return Card(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(18, 16, 18, 8),
        child: Column(
          children: [
            for (final h in order.history.where((h) => _noteIcon(h.remarks) != null))
              Padding(
                padding: const EdgeInsets.only(bottom: 10),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Icon(_noteIcon(h.remarks), size: 16, color: _noteColor(h.remarks)),
                    const SizedBox(width: 8),
                    Expanded(child: Text(h.remarks!, style: TextStyle(color: _noteColor(h.remarks), fontSize: 12, fontWeight: FontWeight.w600))),
                  ],
                ),
              ),
            for (var i = 0; i < steps.length; i++)
              _Step(
                status: steps[i],
                label: orderStatusLabel(context, steps[i]),
                at: reached[steps[i]],
                state: i == active
                    ? _StepState.active
                    : i <= lastReached
                        ? _StepState.done
                        : _StepState.future,
                line: i == steps.length - 1
                    ? _LineState.none
                    : i < lastReached
                        ? _LineState.done
                        : i == active
                            ? _LineState.flowing
                            : _LineState.future,
                draw: CurvedAnimation(parent: _draw, curve: Interval((i / steps.length).clamp(0, 1), ((i + 1) / steps.length).clamp(0, 1), curve: Curves.easeOut)),
                live: _live,
                moving: steps[i] == OrderStatuses.outForDelivery && (order.status == OrderStatuses.outForDelivery || order.status == OrderStatuses.shipped),
                cancelled: steps[i] == OrderStatuses.cancelled || steps[i] == OrderStatuses.returned,
                bangla: bangla,
              ),
          ],
        ),
      ),
    );
  }

  static IconData? _noteIcon(String? remarks) => switch (remarks) {
        null => null,
        final r when r.startsWith('Adjusted:') || r.startsWith('Changed by customer:') => Icons.edit_outlined,
        final r when r.startsWith('Added on request:') => Icons.add_comment_outlined,
        final r when r.startsWith('Not available:') => Icons.remove_circle_outline,
        final r when r.startsWith('Re-opened') => Icons.replay,
        final r when r.startsWith('Returned:') => Icons.assignment_return_outlined,
        final r when r.startsWith('Paid:') => Icons.payments_outlined,
        _ => null,
      };

  static Color _noteColor(String? remarks) => remarks != null && remarks.startsWith('Returned:') ? const Color(0xFFB42318) : const Color(0xFF1D6FB8);
}

enum _StepState { done, active, future }

enum _LineState { done, flowing, future, none }

class _Step extends StatelessWidget {
  const _Step({
    required this.status,
    required this.label,
    required this.at,
    required this.state,
    required this.line,
    required this.draw,
    required this.live,
    required this.moving,
    required this.cancelled,
    required this.bangla,
  });

  final int status;
  final String label;
  final DateTime? at;
  final _StepState state;
  final _LineState line;
  final Animation<double> draw;
  final Animation<double> live;
  final bool moving;
  final bool cancelled;
  final bool bangla;

  static IconData _iconFor(int status) => switch (status) {
        OrderStatuses.pending => Icons.receipt_long_outlined,
        OrderStatuses.confirmed => Icons.thumb_up_alt_outlined,
        OrderStatuses.processing => Icons.shopping_basket_outlined,
        OrderStatuses.outForDelivery => Icons.two_wheeler,
        OrderStatuses.delivered => Icons.home_outlined,
        OrderStatuses.cancelled => Icons.close,
        OrderStatuses.returned => Icons.assignment_return_outlined,
        _ => Icons.check,
      };

  @override
  Widget build(BuildContext context) {
    final color = cancelled ? const Color(0xFFB42318) : AppColors.forest;
    final done = state == _StepState.done;
    final active = state == _StepState.active;

    Widget icon = Icon(_iconFor(status), size: active ? 17 : 15, color: done || active ? Colors.white : AppColors.muted);
    if (moving) {
      icon = AnimatedBuilder(
        animation: live,
        builder: (_, child) => Transform.translate(offset: Offset(2 * math.sin(live.value * 2 * math.pi), 0), child: child),
        child: icon,
      );
    }

    return IntrinsicHeight(
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          SizedBox(
            width: 40,
            child: Column(
              children: [
                SizedBox(
                  width: 40,
                  height: 40,
                  child: Stack(
                    alignment: Alignment.center,
                    children: [
                      if (active) ...[
                        AnimatedBuilder(
                          animation: live,
                          builder: (_, _) {
                            final t = Curves.easeOut.transform(live.value);
                            return Container(
                              width: 26 + 16 * t,
                              height: 26 + 16 * t,
                              decoration: BoxDecoration(shape: BoxShape.circle, color: color.withValues(alpha: 0.35 * (1 - t))),
                            );
                          },
                        ),
                        AnimatedBuilder(
                          animation: live,
                          builder: (_, _) => Transform.rotate(
                            angle: live.value * 2 * math.pi,
                            child: CustomPaint(size: const Size(34, 34), painter: _ArcPainter(color)),
                          ),
                        ),
                      ],
                      AnimatedContainer(
                        duration: const Duration(milliseconds: 400),
                        curve: Curves.easeOutCubic,
                        width: active ? 28 : 26,
                        height: active ? 28 : 26,
                        decoration: BoxDecoration(
                          color: done || active ? color : Colors.white,
                          shape: BoxShape.circle,
                          border: Border.all(color: done || active ? color : AppColors.line, width: 2),
                        ),
                        child: Center(child: icon),
                      ),
                    ],
                  ),
                ),
                if (line != _LineState.none)
                  Expanded(
                    child: switch (line) {
                      _LineState.future || _LineState.none => Container(width: 2, color: AppColors.line),
                      _LineState.done => AnimatedBuilder(
                          animation: draw,
                          builder: (_, _) => CustomPaint(size: const Size(2, 0), painter: _FillPainter(color, draw.value)),
                        ),
                      _LineState.flowing => AnimatedBuilder(
                          animation: live,
                          builder: (_, _) => CustomPaint(size: const Size(2, 0), painter: _FlowPainter(color, live.value)),
                        ),
                    },
                  ),
              ],
            ),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Padding(
              padding: const EdgeInsets.only(top: 8, bottom: 18),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  AnimatedDefaultTextStyle(
                    duration: const Duration(milliseconds: 300),
                    style: TextStyle(
                      fontFamily: DefaultTextStyle.of(context).style.fontFamily,
                      fontWeight: done || active ? FontWeight.w700 : FontWeight.w500,
                      color: done ? AppColors.ink : active ? color : AppColors.muted,
                      fontSize: active ? 16 : 15,
                    ),
                    child: Text(label),
                  ),
                  if (at != null) Text(formatWhen(at!, bangla: bangla), style: const TextStyle(color: AppColors.muted, fontSize: 12)),
                  if (active) _Working(live: live, color: color),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _Working extends StatelessWidget {
  const _Working({required this.live, required this.color});

  final Animation<double> live;
  final Color color;

  @override
  Widget build(BuildContext context) => AnimatedBuilder(
        animation: live,
        builder: (_, _) => Padding(
          padding: const EdgeInsets.only(top: 4),
          child: Row(
            children: [
              for (var i = 0; i < 3; i++) ...[
                Container(
                  width: 6,
                  height: 6,
                  decoration: BoxDecoration(
                    shape: BoxShape.circle,
                    color: color.withValues(alpha: 0.25 + 0.75 * math.max(0, math.sin((live.value - i * 0.15) * 2 * math.pi))),
                  ),
                ),
                if (i < 2) const SizedBox(width: 4),
              ],
            ],
          ),
        ),
      );
}

class _ArcPainter extends CustomPainter {
  const _ArcPainter(this.color);

  final Color color;

  @override
  void paint(Canvas canvas, Size size) {
    final paint = Paint()
      ..color = color.withValues(alpha: 0.6)
      ..style = PaintingStyle.stroke
      ..strokeWidth = 2
      ..strokeCap = StrokeCap.round;
    canvas.drawArc(Offset.zero & size, 0, math.pi * 1.4, false, paint);
  }

  @override
  bool shouldRepaint(covariant _ArcPainter oldDelegate) => oldDelegate.color != color;
}

class _FillPainter extends CustomPainter {
  const _FillPainter(this.color, this.progress);

  final Color color;
  final double progress;

  @override
  void paint(Canvas canvas, Size size) {
    canvas.drawRect(Offset.zero & size, Paint()..color = AppColors.line);
    canvas.drawRect(Rect.fromLTWH(0, 0, size.width, size.height * progress), Paint()..color = color);
  }

  @override
  bool shouldRepaint(covariant _FillPainter oldDelegate) => oldDelegate.progress != progress || oldDelegate.color != color;
}

class _FlowPainter extends CustomPainter {
  const _FlowPainter(this.color, this.t);

  final Color color;
  final double t;

  @override
  void paint(Canvas canvas, Size size) {
    const dash = 6.0, gap = 6.0;
    canvas.drawRect(Offset.zero & size, Paint()..color = AppColors.line);
    final paint = Paint()..color = color.withValues(alpha: 0.7);
    var y = -(dash + gap) + t * (dash + gap);
    while (y < size.height) {
      final top = math.max(0.0, y);
      final bottom = math.min(size.height, y + dash);
      if (bottom > top) canvas.drawRect(Rect.fromLTRB(0, top, size.width, bottom), paint);
      y += dash + gap;
    }
  }

  @override
  bool shouldRepaint(covariant _FlowPainter oldDelegate) => oldDelegate.t != t || oldDelegate.color != color;
}

class _Items extends StatelessWidget {
  const _Items({required this.order});

  final Order order;

  @override
  Widget build(BuildContext context) {
    final bangla = context.isBangla;
    final l10n = context.l10n;

    return Card(
      child: Column(
        children: [
          for (var i = 0; i < order.rows.length; i++) ...[
            if (i > 0) const Divider(indent: 76, height: 1),
            ListTile(
              leading: ClipRRect(borderRadius: BorderRadius.circular(10), child: SizedBox(width: 48, height: 48, child: ProductImage(url: order.rows[i].imageUrl))),
              title: Text(context.pick(order.rows[i].itemName, order.rows[i].itemNameBn), maxLines: 1, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w600)),
              subtitle: Text(l10n.quantityTimesPrice(localizeDigits(_qty(order.rows[i].quantity), bangla), formatMoney(order.rows[i].rate, bangla: bangla))),
              trailing: Text(formatMoney(order.rows[i].lineTotal, bangla: bangla), style: const TextStyle(fontWeight: FontWeight.w700, color: AppColors.forest)),
            ),
          ],
        ],
      ),
    );
  }

  static String _qty(double q) => q == q.roundToDouble() ? q.toStringAsFixed(0) : q.toStringAsFixed(2);
}

class _Totals extends StatelessWidget {
  const _Totals({required this.order});

  final Order order;

  @override
  Widget build(BuildContext context) {
    final bangla = context.isBangla;
    final l10n = context.l10n;
    final muted = TextStyle(color: AppColors.muted, fontSize: 15);

    Widget row(String label, String value, {bool bold = false, bool accent = false}) => Padding(
          padding: const EdgeInsets.symmetric(vertical: 3),
          child: Row(
            children: [
              Expanded(child: Text(label, style: bold ? const TextStyle(fontWeight: FontWeight.w700, fontSize: 17) : muted)),
              Text(value, style: bold ? const TextStyle(fontWeight: FontWeight.w700, fontSize: 18, color: AppColors.forest) : TextStyle(fontSize: 15, color: accent ? AppColors.forest : AppColors.ink)),
            ],
          ),
        );

    return Card(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(18, 12, 18, 12),
        child: Column(
          children: [
            row(l10n.subtotal, formatMoney(order.subTotal, bangla: bangla)),
            if (order.discountAmount > 0)
              row(order.couponCode == null ? l10n.discount : '${l10n.coupon} · ${order.couponCode}', '- ${formatMoney(order.discountAmount, bangla: bangla)}', accent: true),
            if (order.taxAmount > 0) row(l10n.tax, formatMoney(order.taxAmount, bangla: bangla)),
            if (!order.isCounterSale) row(l10n.deliveryFee, order.deliveryCharge == 0 ? l10n.freeDelivery : formatMoney(order.deliveryCharge, bangla: bangla), accent: order.deliveryCharge == 0),
            const Divider(height: 18),
            row(l10n.total, formatMoney(order.totalAmount, bangla: bangla), bold: true),
          ],
        ),
      ),
    );
  }
}

class _StaffActions extends StatelessWidget {
  const _StaffActions({required this.order, required this.busy, required this.onAdvance, required this.onCancel});

  final Order order;
  final bool busy;
  final void Function(String status, String label) onAdvance;
  final VoidCallback onCancel;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final next = OrderStatuses.next(order.status);

    final label = switch (next) {
      OrderStatuses.confirmed => l10n.markConfirmed,
      OrderStatuses.processing => l10n.markProcessing,
      OrderStatuses.outForDelivery => l10n.markOutForDelivery,
      OrderStatuses.delivered => l10n.markDelivered,
      OrderStatuses.completed => l10n.markCompleted,
      _ => null,
    };

    return Column(
      children: [
        if (label != null) BuyButton(label: label, icon: Icons.arrow_forward, busy: busy, onPressed: () => onAdvance(OrderStatuses.name(next!), label)),
        if (!order.isCancelled && !order.isDelivered && order.status != OrderStatuses.completed)
          TextButton(onPressed: busy ? null : onCancel, style: TextButton.styleFrom(foregroundColor: const Color(0xFFB42318)), child: Text(l10n.cancelOrder)),
      ],
    );
  }
}

class _InvoiceCard extends StatelessWidget {
  const _InvoiceCard({required this.order, required this.busy, required this.onPrint, required this.onShare});

  final Order order;
  final bool busy;
  final VoidCallback onPrint;
  final VoidCallback onShare;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;

    return Card(
      child: Column(
        children: [
          ListTile(
            leading: const Icon(Icons.receipt_outlined, color: AppColors.forest),
            title: Text(l10n.invoice, style: const TextStyle(fontWeight: FontWeight.w600)),
            subtitle: Text('${order.orderNo}.pdf', maxLines: 1, overflow: TextOverflow.ellipsis),
          ),
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 0, 16, 14),
            child: Row(
              children: [
                Expanded(
                  child: FilledButton.tonalIcon(
                    onPressed: busy ? null : onPrint,
                    icon: const Icon(Icons.print_outlined, size: 18),
                    label: Text(l10n.printInvoice),
                  ),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: OutlinedButton.icon(
                    onPressed: busy ? null : onShare,
                    icon: const Icon(Icons.ios_share_outlined, size: 18),
                    label: Text(l10n.shareInvoice),
                    style: OutlinedButton.styleFrom(foregroundColor: AppColors.forest, side: const BorderSide(color: AppColors.forest)),
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _NoteCard extends StatelessWidget {
  const _NoteCard({required this.order});

  final Order order;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;

    return Container(
      margin: const EdgeInsets.only(bottom: 12),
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
                Text(order.notes!, style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w600)),
                const SizedBox(height: 2),
                Text(l10n.customerNoteHint, style: const TextStyle(color: AppColors.muted, fontSize: 12)),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _AdjustedNotice extends StatelessWidget {
  const _AdjustedNotice({required this.text});

  final String text;

  @override
  Widget build(BuildContext context) => Container(
        margin: const EdgeInsets.only(bottom: 12),
        padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
        decoration: BoxDecoration(color: const Color(0xFFE8F1FB), borderRadius: BorderRadius.circular(14)),
        child: Row(
          children: [
            const Icon(Icons.info_outline, color: Color(0xFF1D6FB8), size: 20),
            const SizedBox(width: 10),
            Expanded(child: Text(text, style: const TextStyle(color: Color(0xFF1D6FB8), fontWeight: FontWeight.w600))),
          ],
        ),
      );
}

class _Handover {
  const _Handover({required this.returns, required this.amountPaid, this.reason});

  final List<Map<String, dynamic>> returns;
  final double? amountPaid;
  final String? reason;
}

class _HandoverSheet extends StatefulWidget {
  const _HandoverSheet({required this.order, required this.askCash});

  final Order order;
  final bool askCash;

  @override
  State<_HandoverSheet> createState() => _HandoverSheetState();
}

class _HandoverSheetState extends State<_HandoverSheet> {
  late final Map<int, double> _back = {for (final r in widget.order.rows) r.rowId: 0};
  final _reason = TextEditingController();
  late final _cash = TextEditingController(text: _fmt(_estimate()));
  bool _cashEdited = false;

  @override
  void dispose() {
    _reason.dispose();
    _cash.dispose();
    super.dispose();
  }

  static String _fmt(double v) => v == v.roundToDouble() ? v.toStringAsFixed(0) : v.toStringAsFixed(2);

  bool get _anythingBack => _back.values.any((q) => q > 0);

  bool get _everythingBack => widget.order.rows.every((r) => (_back[r.rowId] ?? 0) >= r.quantity);

  double _estimate() {
    if (_everythingBack) return 0;
    final returnedValue = widget.order.rows.fold<double>(0, (sum, r) => sum + (_back[r.rowId] ?? 0) * r.rate);
    return (widget.order.totalAmount - returnedValue).clamp(0, double.infinity);
  }

  void _set(OrderLine row, double q) => setState(() {
        _back[row.rowId] = q.clamp(0, row.quantity);
        if (!_cashEdited) _cash.text = _fmt(_estimate());
      });

  void _done() {
    final returns = [
      for (final r in widget.order.rows)
        if ((_back[r.rowId] ?? 0) > 0) {'rowId': r.rowId, 'quantity': _back[r.rowId]},
    ];
    final amount = widget.askCash && !_everythingBack ? (double.tryParse(_cash.text.trim()) ?? 0).clamp(0, _estimate()).toDouble() : null;
    Navigator.of(context).pop(_Handover(returns: returns, amountPaid: amount, reason: _reason.text.trim().isEmpty ? null : _reason.text.trim()));
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final theme = Theme.of(context);
    final estimate = _estimate();

    return Padding(
      padding: EdgeInsets.fromLTRB(20, 0, 20, 20 + MediaQuery.viewInsetsOf(context).bottom),
      child: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text(widget.askCash ? l10n.handingOver : l10n.itemsCameBack, style: theme.textTheme.titleLarge),
            const SizedBox(height: 4),
            Text(l10n.anythingBack, style: const TextStyle(fontWeight: FontWeight.w600)),
            Text(l10n.anythingBackHint, style: const TextStyle(color: AppColors.muted, fontSize: 12)),
            const SizedBox(height: 10),
            for (final r in widget.order.rows) _ReturnRow(row: r, back: _back[r.rowId] ?? 0, onChanged: (q) => _set(r, q)),
            AnimatedSize(
              duration: const Duration(milliseconds: 220),
              curve: Curves.easeOutCubic,
              alignment: Alignment.topCenter,
              child: _anythingBack
                  ? Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        const SizedBox(height: 8),
                        TextField(
                          controller: _reason,
                          decoration: InputDecoration(hintText: l10n.returnReasonHint, isDense: true),
                        ),
                        const SizedBox(height: 10),
                        Text(
                          _everythingBack ? l10n.everythingBack : l10n.newTotalAbout(formatMoney(estimate, bangla: bangla)),
                          style: TextStyle(color: _everythingBack ? const Color(0xFFB42318) : AppColors.forest, fontWeight: FontWeight.w700),
                        ),
                      ],
                    )
                  : const SizedBox(width: double.infinity),
            ),
            if (widget.askCash && !_everythingBack) ...[
              const SizedBox(height: 16),
              Text(l10n.cashCollectedNow, style: const TextStyle(fontWeight: FontWeight.w600)),
              const SizedBox(height: 8),
              Row(
                children: [
                  Expanded(
                    child: TextField(
                      controller: _cash,
                      keyboardType: const TextInputType.numberWithOptions(decimal: true),
                      onChanged: (_) => _cashEdited = true,
                      decoration: const InputDecoration(prefixText: '৳ ', isDense: true),
                    ),
                  ),
                  const SizedBox(width: 8),
                  _Chip(label: l10n.allOfIt, onTap: () => setState(() { _cashEdited = false; _cash.text = _fmt(estimate); })),
                  const SizedBox(width: 6),
                  _Chip(label: l10n.nothingNow, onTap: () => setState(() { _cashEdited = true; _cash.text = '0'; })),
                ],
              ),
              const SizedBox(height: 4),
              Text(l10n.cashCollectedHint, style: const TextStyle(color: AppColors.muted, fontSize: 12)),
            ],
            const SizedBox(height: 18),
            BuyButton(
              label: widget.askCash ? l10n.confirmDelivery : l10n.itemsCameBack,
              icon: Icons.check,
              onPressed: widget.askCash || _anythingBack ? _done : null,
            ),
          ],
        ),
      ),
    );
  }
}

class _ReturnRow extends StatelessWidget {
  const _ReturnRow({required this.row, required this.back, required this.onChanged});

  final OrderLine row;
  final double back;
  final ValueChanged<double> onChanged;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final kept = row.quantity - back;

    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 6),
      child: Row(
        children: [
          ClipRRect(borderRadius: BorderRadius.circular(8), child: SizedBox(width: 36, height: 36, child: ProductImage(url: row.imageUrl))),
          const SizedBox(width: 10),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(context.pick(row.itemName, row.itemNameBn), maxLines: 1, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w600)),
                Text(
                  back > 0
                      ? '${localizeDigits(_q(back), bangla)} ${l10n.cameBack} · ${localizeDigits(_q(kept), bangla)} ${l10n.kept}'
                      : '× ${localizeDigits(_q(row.quantity), bangla)}',
                  style: TextStyle(color: back > 0 ? const Color(0xFFB42318) : AppColors.muted, fontSize: 12),
                ),
              ],
            ),
          ),
          _StepButton(icon: Icons.remove, enabled: back > 0, onTap: () => onChanged(back - 1)),
          SizedBox(width: 28, child: Text(localizeDigits(_q(back), bangla), textAlign: TextAlign.center, style: const TextStyle(fontWeight: FontWeight.w700))),
          _StepButton(icon: Icons.add, enabled: back < row.quantity, onTap: () => onChanged(back + 1)),
        ],
      ),
    );
  }

  static String _q(double q) => q == q.roundToDouble() ? q.toStringAsFixed(0) : q.toStringAsFixed(2);
}

class _StepButton extends StatelessWidget {
  const _StepButton({required this.icon, required this.enabled, required this.onTap});

  final IconData icon;
  final bool enabled;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => InkWell(
        onTap: enabled ? onTap : null,
        borderRadius: BorderRadius.circular(10),
        child: Container(
          width: 32,
          height: 32,
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(10),
            border: Border.all(color: enabled ? AppColors.forest : AppColors.line, width: 1.5),
          ),
          child: Icon(icon, size: 18, color: enabled ? AppColors.forest : AppColors.line),
        ),
      );
}

class _Chip extends StatelessWidget {
  const _Chip({required this.label, required this.onTap});

  final String label;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(10),
        child: Container(
          padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 9),
          decoration: BoxDecoration(color: const Color(0xFFECEEEA), borderRadius: BorderRadius.circular(10)),
          child: Text(label, style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600, color: AppColors.forest)),
        ),
      );
}

class _CashSheet extends StatefulWidget {
  const _CashSheet({required this.due});

  final double due;

  @override
  State<_CashSheet> createState() => _CashSheetState();
}

class _CashSheetState extends State<_CashSheet> {
  late final _amount = TextEditingController(text: widget.due == widget.due.roundToDouble() ? widget.due.toStringAsFixed(0) : widget.due.toStringAsFixed(2));

  @override
  void dispose() {
    _amount.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final value = double.tryParse(_amount.text.trim()) ?? 0;
    final ok = value > 0 && value <= widget.due + 0.005;

    return Padding(
      padding: EdgeInsets.fromLTRB(20, 0, 20, 20 + MediaQuery.viewInsetsOf(context).bottom),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(l10n.recordPayment, style: Theme.of(context).textTheme.titleLarge),
          const SizedBox(height: 4),
          Text(l10n.dueAmount(formatMoney(widget.due, bangla: bangla)), style: const TextStyle(color: Color(0xFFB42318), fontWeight: FontWeight.w600)),
          const SizedBox(height: 14),
          TextField(
            controller: _amount,
            autofocus: true,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            onChanged: (_) => setState(() {}),
            decoration: InputDecoration(label: requiredLabel(l10n.amountReceived), prefixText: '৳ '),
          ),
          const SizedBox(height: 16),
          BuyButton(label: l10n.recordPayment, icon: Icons.check, onPressed: ok ? () => Navigator.of(context).pop(value) : null),
        ],
      ),
    );
  }
}
