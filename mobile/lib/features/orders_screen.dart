import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../models/branch.dart';
import '../models/commerce.dart';
import '../state/providers.dart';
import 'login_screen.dart';
import 'order_screen.dart';
import 'bottom_bar.dart';
import 'shop_widgets.dart';

class MyOrdersScreen extends ConsumerWidget {
  const MyOrdersScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final guest = ref.watch(authControllerProvider).isGuest;
    final orders = guest ? const AsyncValue<Paged<OrderSummary>>.loading() : ref.watch(myOrdersProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.myOrders),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: ChromeFolder(
        child: guest
            ? EmptyState(
                icon: Icons.receipt_long_outlined,
                title: l10n.signInToSeeOrders,
                hint: l10n.signInToSeeOrdersHint,
                action: FilledButton(onPressed: () => AuthScreen.open(context), child: Text(l10n.signIn)),
              )
            : orders.when(
          loading: () => const ListSkeleton(),
          error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
          data: (page) => page.items.isEmpty
              ? EmptyState(
                  icon: Icons.receipt_long_outlined,
                  title: l10n.noOrdersYet,
                  hint: l10n.noOrdersYetHint,
                  action: FilledButton(
                    onPressed: () => ref.read(homeTabProvider.notifier).go(HomeTab.shop),
                    child: Text(l10n.startShopping),
                  ),
                )
              : RefreshIndicator(
                  onRefresh: () async => ref.invalidate(myOrdersProvider),
                  child: ListView.separated(
                    padding: const EdgeInsets.fromLTRB(16, 4, 16, BottomBar.clearance),
                    itemCount: page.items.length,
                    separatorBuilder: (_, _) => const SizedBox(height: 10),
                    itemBuilder: (context, i) => OrderTile(order: page.items[i], showCustomer: false),
                  ),
                ),
        ),
      )),
    );
  }
}

class ShopOrdersScreen extends ConsumerStatefulWidget {
  const ShopOrdersScreen({super.key, this.initialStatus, this.initialDue = false});

  final int? initialStatus;
  final bool initialDue;

  @override
  ConsumerState<ShopOrdersScreen> createState() => _ShopOrdersScreenState();
}

class _ShopOrdersScreenState extends ConsumerState<ShopOrdersScreen> {
  late ShopOrderFilter _filter = ShopOrderFilter(status: widget.initialStatus, due: widget.initialDue);

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final orders = ref.watch(shopOrdersProvider(_filter));

    final filters = <(ShopOrderFilter, String)>[
      (const ShopOrderFilter(), l10n.allOrders),
      (const ShopOrderFilter(status: OrderStatuses.pending), l10n.statusPending),
      (const ShopOrderFilter(status: OrderStatuses.confirmed), l10n.statusConfirmed),
      (const ShopOrderFilter(status: OrderStatuses.processing), l10n.statusProcessing),
      (const ShopOrderFilter(status: OrderStatuses.outForDelivery), l10n.statusOutForDelivery),
      (const ShopOrderFilter(status: OrderStatuses.delivered), l10n.statusDelivered),
      (const ShopOrderFilter(due: true), l10n.due),
    ];

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.shopOrders),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: Column(
        children: [
          SizedBox(
            height: 44,
            child: ListView.separated(
              scrollDirection: Axis.horizontal,
              padding: const EdgeInsets.symmetric(horizontal: 16),
              itemCount: filters.length,
              separatorBuilder: (_, _) => const SizedBox(width: 8),
              itemBuilder: (context, i) => ChoiceChip(
                label: Text(filters[i].$2),
                selected: _filter == filters[i].$1,
                showCheckmark: false,
                selectedColor: filters[i].$1.due ? const Color(0xFFB42318) : AppColors.forest,
                backgroundColor: Colors.white,
                labelStyle: TextStyle(color: _filter == filters[i].$1 ? Colors.white : AppColors.ink, fontWeight: FontWeight.w500),
                onSelected: (_) => setState(() => _filter = filters[i].$1),
              ),
            ),
          ),
          Expanded(
            child: ChromeFolder(
              child: orders.when(
                loading: () => const ListSkeleton(),
                error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
                data: (page) => page.items.isEmpty
                    ? EmptyState(icon: Icons.receipt_long_outlined, title: l10n.noOrdersYet)
                    : RefreshIndicator(
                        onRefresh: () async => ref.invalidate(shopOrdersProvider(_filter)),
                        child: ListView.separated(
                          padding: const EdgeInsets.fromLTRB(16, 12, 16, BottomBar.clearance),
                          itemCount: page.items.length,
                          separatorBuilder: (_, _) => const SizedBox(height: 10),
                          itemBuilder: (context, i) => OrderTile(order: page.items[i], showCustomer: true),
                        ),
                      ),
              ),
            ),
          ),
        ],
      )),
    );
  }
}

class OrderTile extends StatelessWidget {
  const OrderTile({super.key, required this.order, required this.showCustomer});

  final OrderSummary order;
  final bool showCustomer;

  @override
  Widget build(BuildContext context) {
    final bangla = context.isBangla;
    final l10n = context.l10n;
    final color = orderStatusColor(order.status);

    return Card(
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => OrderScreen(headerId: order.headerId))),
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Row(
            children: [
              ClipRRect(
                borderRadius: BorderRadius.circular(12),
                child: SizedBox(width: 56, height: 56, child: ProductImage(url: order.firstImageUrl)),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(showCustomer ? order.customerName : order.orderNo, style: const TextStyle(fontWeight: FontWeight.w700)),
                    Text(
                      '${showCustomer ? '${order.orderNo} · ' : ''}${l10n.cartItemsCount(order.itemCount)} · ${formatWhen(order.orderDate, bangla: bangla)}',
                      style: const TextStyle(color: AppColors.muted, fontSize: 12),
                    ),
                    const SizedBox(height: 6),
                    Wrap(
                      spacing: 6,
                      runSpacing: 4,
                      children: [
                        Container(
                          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                          decoration: BoxDecoration(color: color.withValues(alpha: 0.12), borderRadius: BorderRadius.circular(8)),
                          child: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              if (order.isLive) ...[LiveDot(color: color), const SizedBox(width: 5)],
                              Text(orderStatusLabel(context, order.status), style: TextStyle(color: color, fontSize: 12, fontWeight: FontWeight.w700)),
                            ],
                          ),
                        ),
                        if (order.isDue) DueTag(amount: order.dueAmount),
                      ],
                    ),
                  ],
                ),
              ),
              const SizedBox(width: 8),
              Text(
                formatMoney(order.totalAmount, bangla: bangla),
                style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700, fontSize: 16),
              ),
              const Icon(Icons.chevron_right, color: AppColors.muted),
            ],
          ),
        ),
      ),
    );
  }

}

class LiveDot extends StatefulWidget {
  const LiveDot({super.key, required this.color, this.size = 7});

  final Color color;
  final double size;

  @override
  State<LiveDot> createState() => _LiveDotState();
}

class _LiveDotState extends State<LiveDot> with SingleTickerProviderStateMixin {
  late final AnimationController _pulse = AnimationController(vsync: this, duration: const Duration(milliseconds: 1400))..repeat(reverse: true);

  @override
  void dispose() {
    _pulse.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => FadeTransition(
        opacity: Tween(begin: 0.35, end: 1.0).animate(CurvedAnimation(parent: _pulse, curve: Curves.easeInOut)),
        child: Container(width: widget.size, height: widget.size, decoration: BoxDecoration(color: widget.color, shape: BoxShape.circle)),
      );
}
