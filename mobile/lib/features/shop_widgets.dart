import 'package:cached_network_image/cached_network_image.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/theme.dart';
import '../models/commerce.dart';
import '../state/providers.dart';

class AddControl extends ConsumerStatefulWidget {
  const AddControl({super.key, required this.itemId, this.variantId = 0, this.isSellable = true, this.compact = true, this.fullWidth = false});

  final int itemId;
  final int variantId;
  final bool isSellable;

  final bool compact;

  final bool fullWidth;

  @override
  ConsumerState<AddControl> createState() => _AddControlState();
}

class _AddControlState extends ConsumerState<AddControl> {
  bool _busy = false;

  Future<void> _run(Future<void> Function() action) async {
    if (_busy) return;
    setState(() => _busy = true);
    HapticFeedback.lightImpact();
    try {
      await action();
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final cart = ref.watch(cartProvider).value ?? const Cart.empty();
    final line = cart.lineFor(widget.itemId, widget.variantId);
    final controller = ref.read(cartProvider.notifier);
    final size = widget.compact ? 34.0 : 48.0;
    final bangla = context.isBangla;

    if (!widget.isSellable) {
      return const SizedBox.shrink();
    }

    return AnimatedSize(
      duration: const Duration(milliseconds: 240),
      curve: Curves.easeOutCubic,
      alignment: Alignment.centerRight,
      child: AnimatedSwitcher(
        duration: const Duration(milliseconds: 240),
        switchInCurve: Curves.easeOutCubic,
        switchOutCurve: Curves.easeInCubic,
        layoutBuilder: (current, previous) => Stack(alignment: Alignment.centerRight, children: [...previous, if (current != null) current]),
        transitionBuilder: (child, animation) => FadeTransition(
          opacity: animation,
          child: ScaleTransition(scale: Tween(begin: 0.85, end: 1.0).animate(animation), child: child),
        ),
        child: widget.fullWidth
          ? (line == null ? _wideAdd(controller) : _wideStepper(line, controller, bangla))
            : (line == null ? _plus(controller, size) : _stepper(line, controller, size, bangla)),
      ),
    );
  }

  Widget _wideAdd(CartController controller) => SizedBox(
        key: const ValueKey('wide-add'),
        height: 34,
        child: Material(
          color: AppColors.lime,
          borderRadius: BorderRadius.circular(17),
          child: InkWell(
            borderRadius: BorderRadius.circular(17),
            onTap: () => _run(() => controller.add(widget.itemId, variantId: widget.variantId)),
            child: Center(
              child: _busy
                  ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2, color: AppColors.forest))
                  : Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        const Icon(Icons.add, size: 18, color: AppColors.forest),
                        const SizedBox(width: 2),
                        Text(context.l10n.add, style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w800, fontSize: 13)),
                      ],
                    ),
            ),
          ),
        ),
      );

  Widget _wideStepper(CartLine line, CartController controller, bool bangla) {
    final atLimit = line.available > 0 && line.quantity >= line.available;

    return Container(
      key: const ValueKey('wide-stepper'),
      height: 34,
      decoration: BoxDecoration(color: AppColors.forest, borderRadius: BorderRadius.circular(17)),
      child: Row(
        children: [
          Expanded(
            child: InkWell(
              borderRadius: BorderRadius.circular(17),
              onTap: () => _run(() => controller.setQuantity(line.cartItemId, line.quantity - 1)),
              child: Icon(line.quantity <= 1 ? Icons.delete_outline : Icons.remove, color: Colors.white, size: 16),
            ),
          ),
          _busy
              ? const SizedBox(width: 14, height: 14, child: CircularProgressIndicator(strokeWidth: 2, color: AppColors.lime))
              : Text(localizeDigits(_quantity(line.quantity), bangla), style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w700, fontSize: 14)),
          Expanded(
            child: InkWell(
              borderRadius: BorderRadius.circular(17),
              onTap: atLimit ? null : () => _run(() => controller.setQuantity(line.cartItemId, line.quantity + 1)),
              child: Icon(Icons.add, color: atLimit ? Colors.white38 : AppColors.lime, size: 18),
            ),
          ),
        ],
      ),
    );
  }

  Widget _plus(CartController controller, double size) => _Round(
        key: const ValueKey('plus'),
        size: size,
        color: Colors.white,
        outlined: true,
        busy: _busy,
        onTap: () => _run(() => controller.add(widget.itemId, variantId: widget.variantId)),
        child: Icon(Icons.add, color: AppColors.forest, size: widget.compact ? 20 : 26),
      );

  Widget _stepper(CartLine line, CartController controller, double size, bool bangla) {
    final atLimit = line.available > 0 && line.quantity >= line.available;

    return Container(
      key: const ValueKey('stepper'),
      height: size,
      decoration: BoxDecoration(color: AppColors.forest, borderRadius: BorderRadius.circular(size / 2)),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          _Round(
            size: size,
            color: Colors.transparent,
            busy: false,
            onTap: () => _run(() => controller.setQuantity(line.cartItemId, line.quantity - 1)),
            child: Icon(line.quantity <= 1 ? Icons.delete_outline : Icons.remove, color: Colors.white, size: widget.compact ? 18 : 22),
          ),
          ConstrainedBox(
            constraints: BoxConstraints(minWidth: widget.compact ? 22 : 32),
            child: _busy
                ? SizedBox(width: 14, height: 14, child: CircularProgressIndicator(strokeWidth: 2, color: AppColors.lime))
                : Text(
                    localizeDigits(_quantity(line.quantity), bangla),
                    textAlign: TextAlign.center,
                    style: TextStyle(color: Colors.white, fontWeight: FontWeight.w700, fontSize: widget.compact ? 15 : 18),
                  ),
          ),
          _Round(
            size: size,
            color: Colors.transparent,
            busy: false,
            onTap: atLimit ? null : () => _run(() => controller.setQuantity(line.cartItemId, line.quantity + 1)),
            child: Icon(Icons.add, color: atLimit ? Colors.white38 : AppColors.lime, size: widget.compact ? 20 : 24),
          ),
        ],
      ),
    );
  }

  static String _quantity(double q) => q == q.roundToDouble() ? q.toStringAsFixed(0) : q.toStringAsFixed(2);
}

class _Round extends StatelessWidget {
  const _Round({super.key, required this.size, required this.color, required this.busy, required this.onTap, required this.child, this.outlined = false});

  final double size;
  final Color color;
  final bool outlined;
  final bool busy;
  final VoidCallback? onTap;
  final Widget child;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: color,
      shape: CircleBorder(side: outlined ? const BorderSide(color: AppColors.forest, width: 1.5) : BorderSide.none),
      child: InkWell(
        customBorder: const CircleBorder(),
        onTap: onTap,
        child: SizedBox(
          width: size,
          height: size,
          child: Center(
            child: busy ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2, color: AppColors.forest)) : child,
          ),
        ),
      ),
    );
  }
}

class CartBar extends ConsumerWidget {
  const CartBar({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final cart = ref.watch(cartProvider).value ?? const Cart.empty();
    final l10n = context.l10n;
    final bangla = context.isBangla;

    return AnimatedSlide(
      duration: const Duration(milliseconds: 220),
      curve: Curves.easeOutCubic,
      offset: cart.isEmpty ? const Offset(0, 1.4) : Offset.zero,
      child: SafeArea(
        top: false,
        minimum: const EdgeInsets.fromLTRB(16, 0, 16, 12),
        child: Material(
          color: AppColors.forest,
          borderRadius: BorderRadius.circular(20),
          elevation: 6,
          shadowColor: AppColors.forest.withValues(alpha: 0.35),
          child: InkWell(
            borderRadius: BorderRadius.circular(20),
            onTap: () => ref.read(homeTabProvider.notifier).go(HomeTab.cart),
            child: Padding(
              padding: const EdgeInsets.fromLTRB(18, 14, 14, 14),
              child: Row(
                children: [
                  Container(
                    width: 36,
                    height: 36,
                    decoration: const BoxDecoration(color: AppColors.lime, shape: BoxShape.circle),
                    child: Center(
                      child: Text(
                        localizeDigits(cart.items.length.toString(), bangla),
                        style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700),
                      ),
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: Column(
                      mainAxisSize: MainAxisSize.min,
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(l10n.cartItemsCount(cart.items.length), style: const TextStyle(color: Colors.white70, fontSize: 12)),
                        Text(
                          formatMoney(cart.summary.total, bangla: bangla),
                          style: const TextStyle(color: Colors.white, fontSize: 18, fontWeight: FontWeight.w700),
                        ),
                      ],
                    ),
                  ),
                  Text(l10n.viewCart, style: const TextStyle(color: AppColors.lime, fontWeight: FontWeight.w700)),
                  const Icon(Icons.chevron_right, color: AppColors.lime),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class ProductImage extends StatelessWidget {
  const ProductImage({super.key, required this.url, this.fit = BoxFit.cover});

  final String? url;
  final BoxFit fit;

  @override
  Widget build(BuildContext context) {
    if (url == null || url!.isEmpty) {
      return Container(color: AppColors.ground, child: const Icon(Icons.image_outlined, color: AppColors.muted, size: 32));
    }

    // The browser keeps its own image cache, and the disk-cache package misbehaves there (pictures
    // decay to black or broken while on screen), so the web uses the plain image widget.
    if (kIsWeb) {
      return Image.network(
        url!,
        fit: fit,
        frameBuilder: (context, child, frame, wasSync) => wasSync
            ? child
            : AnimatedOpacity(opacity: frame == null ? 0 : 1, duration: const Duration(milliseconds: 260), curve: Curves.easeOut, child: child),
        errorBuilder: (context, _, _) => Container(color: AppColors.ground, child: const Icon(Icons.image_not_supported_outlined, color: AppColors.muted, size: 28)),
        loadingBuilder: (context, child, progress) => progress == null ? child : Container(color: AppColors.ground),
      );
    }

    // On the phone: kept on disk between launches (capped by the cache manager), so a shop that
    // was seen once shows its pictures at once the next time, even offline.
    return CachedNetworkImage(
      imageUrl: url!,
      fit: fit,
      fadeInDuration: const Duration(milliseconds: 260),
      fadeOutDuration: const Duration(milliseconds: 120),
      placeholder: (context, _) => Container(color: AppColors.ground),
      errorWidget: (context, _, _) => Container(color: AppColors.ground, child: const Icon(Icons.image_not_supported_outlined, color: AppColors.muted, size: 28)),
    );
  }
}

/// A product name at the standard size: two lines, and a "more" that opens the rest when it is longer.
class ExpandableName extends StatefulWidget {
  const ExpandableName(this.text, {super.key, this.maxLines = 2, this.style});

  final String text;
  final int maxLines;
  final TextStyle? style;

  @override
  State<ExpandableName> createState() => _ExpandableNameState();
}

class _ExpandableNameState extends State<ExpandableName> {
  bool _open = false;

  @override
  Widget build(BuildContext context) {
    final style = widget.style ?? const TextStyle(fontSize: 15, fontWeight: FontWeight.w600, color: AppColors.ink, height: 1.3);

    return LayoutBuilder(builder: (context, box) {
      final painter = TextPainter(
        text: TextSpan(text: widget.text, style: DefaultTextStyle.of(context).style.merge(style)),
        maxLines: widget.maxLines,
        textDirection: Directionality.of(context),
        textScaler: MediaQuery.textScalerOf(context),
      )..layout(maxWidth: box.maxWidth);
      final long = painter.didExceedMaxLines;
      painter.dispose();

      final name = AnimatedSize(
        duration: const Duration(milliseconds: 200),
        curve: Curves.easeOutCubic,
        alignment: Alignment.topLeft,
        child: Text(widget.text, maxLines: _open ? null : widget.maxLines, overflow: _open ? null : TextOverflow.ellipsis, style: style),
      );
      if (!long) return name;

      return GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTap: () => setState(() => _open = !_open),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            name,
            Text(_open ? context.l10n.showLess : context.l10n.showMore, style: const TextStyle(color: AppColors.forest, fontSize: 13, fontWeight: FontWeight.w700)),
          ],
        ),
      );
    });
  }
}

class PriceLine extends StatelessWidget {
  const PriceLine({super.key, required this.price, this.mrp, this.size = 16});

  final double price;
  final double? mrp;
  final double size;

  @override
  Widget build(BuildContext context) {
    final bangla = context.isBangla;
    final showMrp = mrp != null && mrp! > price;

    return Row(
      crossAxisAlignment: CrossAxisAlignment.end,
      mainAxisSize: MainAxisSize.min,
      children: [
        Flexible(
          child: Text(
            formatMoney(price, bangla: bangla),
            maxLines: 1,
            overflow: TextOverflow.ellipsis,
            style: TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700, fontSize: size),
          ),
        ),
        if (showMrp) ...[
          const SizedBox(width: 6),
          Flexible(
            child: Text(
              formatMoney(mrp!, bangla: bangla),
              maxLines: 1,
              overflow: TextOverflow.ellipsis,
              style: TextStyle(color: AppColors.muted, decoration: TextDecoration.lineThrough, fontSize: size * 0.78),
            ),
          ),
        ],
      ],
    );
  }
}

class EmptyState extends StatelessWidget {
  const EmptyState({super.key, required this.icon, required this.title, this.hint, this.action});

  final IconData icon;
  final String title;
  final String? hint;
  final Widget? action;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Center(
      child: Padding(
        padding: const EdgeInsets.all(32),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
              width: 84,
              height: 84,
              decoration: const BoxDecoration(color: AppColors.limeSoft, shape: BoxShape.circle),
              child: Icon(icon, size: 38, color: AppColors.forest),
            ),
            const SizedBox(height: 18),
            Text(title, textAlign: TextAlign.center, style: theme.textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w600)),
            if (hint != null) ...[
              const SizedBox(height: 6),
              Text(hint!, textAlign: TextAlign.center, style: theme.textTheme.bodyMedium?.copyWith(color: AppColors.muted)),
            ],
            if (action != null) ...[const SizedBox(height: 20), ConstrainedBox(constraints: const BoxConstraints(maxWidth: 360), child: action)],
          ],
        ),
      ),
    );
  }
}

class BuyButton extends StatelessWidget {
  const BuyButton({super.key, required this.label, required this.onPressed, this.busy = false, this.icon});

  final String label;
  final VoidCallback? onPressed;
  final bool busy;
  final IconData? icon;

  @override
  Widget build(BuildContext context) {
    return FilledButton(
      onPressed: busy ? null : onPressed,
      style: FilledButton.styleFrom(
        backgroundColor: AppColors.lime,
        foregroundColor: AppColors.forest,
        disabledBackgroundColor: AppColors.lime.withValues(alpha: 0.5),
        disabledForegroundColor: AppColors.forest.withValues(alpha: 0.6),
        minimumSize: const Size.fromHeight(56),
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
        textStyle: const TextStyle(fontSize: 17, fontWeight: FontWeight.w700),
      ),
      child: busy
          ? const SizedBox(width: 22, height: 22, child: CircularProgressIndicator(strokeWidth: 2.5, color: AppColors.forest))
          : Row(
              mainAxisAlignment: MainAxisAlignment.center,
              mainAxisSize: MainAxisSize.min,
              children: [
                if (icon != null) ...[Icon(icon, size: 20), const SizedBox(width: 8)],
                Flexible(child: FittedBox(fit: BoxFit.scaleDown, child: Text(label, maxLines: 1))),
              ],
            ),
    );
  }
}

Widget requiredLabel(String text) => Text.rich(
      TextSpan(text: text, children: const [
        TextSpan(text: ' *', style: TextStyle(color: Color(0xFFB42318), fontWeight: FontWeight.w700)),
      ]),
    );

const _monthsEn = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const _monthsBn = ['জানু', 'ফেব', 'মার্চ', 'এপ্রিল', 'মে', 'জুন', 'জুলাই', 'আগস্ট', 'সেপ্টে', 'অক্টো', 'নভে', 'ডিসে'];

String formatWhen(DateTime t, {required bool bangla, bool withTime = true}) {
  final month = (bangla ? _monthsBn : _monthsEn)[t.month - 1];
  final h = t.hour % 12 == 0 ? 12 : t.hour % 12;
  final m = t.minute.toString().padLeft(2, '0');
  final ampm = bangla ? (t.hour < 12 ? 'AM' : 'PM') : (t.hour < 12 ? 'AM' : 'PM');
  final date = '${t.day} $month';
  return localizeDigits(withTime ? '$date, $h:$m $ampm' : date, bangla);
}

class DueTag extends StatelessWidget {
  const DueTag({super.key, required this.amount});

  final double amount;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
        decoration: BoxDecoration(color: const Color(0xFFFEE4E2), borderRadius: BorderRadius.circular(8)),
        child: Text(
          context.l10n.dueAmount(formatMoney(amount, bangla: context.isBangla)),
          style: const TextStyle(color: Color(0xFFB42318), fontSize: 12, fontWeight: FontWeight.w700),
        ),
      );
}

String orderStatusLabel(BuildContext context, int status) {
  final l10n = context.l10n;
  return switch (status) {
    OrderStatuses.returned => l10n.statusReturned,
    OrderStatuses.pending => l10n.statusPending,
    OrderStatuses.confirmed => l10n.statusConfirmed,
    OrderStatuses.processing => l10n.statusProcessing,
    OrderStatuses.shipped || OrderStatuses.outForDelivery => l10n.statusOutForDelivery,
    OrderStatuses.delivered => l10n.statusDelivered,
    OrderStatuses.completed => l10n.statusCompleted,
    OrderStatuses.cancelled => l10n.statusCancelled,
    _ => l10n.statusPending,
  };
}

Color orderStatusColor(int status) => switch (status) {
      OrderStatuses.returned || OrderStatuses.cancelled => const Color(0xFFB42318),
      OrderStatuses.delivered || OrderStatuses.completed => AppColors.forest,
      OrderStatuses.pending => const Color(0xFFB45309),
      _ => const Color(0xFF1D6FB8),
    };

class SavingPill extends StatelessWidget {
  const SavingPill({super.key, required this.percent});

  final int percent;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
        decoration: BoxDecoration(color: AppColors.lime, borderRadius: BorderRadius.circular(8)),
        child: Text(
          localizeDigits('-$percent%', context.isBangla),
          style: const TextStyle(color: AppColors.forest, fontSize: 11, fontWeight: FontWeight.w800),
        ),
      );
}

class ListSkeleton extends StatelessWidget {
  const ListSkeleton({super.key, this.rows = 4});

  final int rows;

  @override
  Widget build(BuildContext context) => ListView.separated(
        padding: const EdgeInsets.fromLTRB(16, 8, 16, 24),
        physics: const NeverScrollableScrollPhysics(),
        itemCount: rows,
        separatorBuilder: (_, _) => const SizedBox(height: 10),
        itemBuilder: (_, _) => const ListRowSkeleton(),
      );
}

/// One list row's shape while its content is on the way.
class ListRowSkeleton extends StatelessWidget {
  const ListRowSkeleton({super.key});

  @override
  Widget build(BuildContext context) => Card(
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Row(
            children: [
              const Skeleton(width: 56, height: 56, radius: 12),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: const [Skeleton(width: 150), SizedBox(height: 8), Skeleton(width: 90, height: 12)],
                ),
              ),
              const Skeleton(width: 48, height: 18),
            ],
          ),
        ),
      );
}

/// Grows a scrolled list: renders [items] and, while more is coming, a couple of skeleton rows
/// (or a retry row) after them. Asks for the next page a few rows before the end.
class ScrollingListView<T> extends StatelessWidget {
  const ScrollingListView({
    super.key,
    required this.items,
    required this.hasMore,
    required this.moreFailed,
    required this.onLoadMore,
    required this.itemBuilder,
    this.padding = const EdgeInsets.fromLTRB(16, 0, 16, 96),
    this.spacing = 8,
  });

  final List<T> items;
  final bool hasMore;
  final bool moreFailed;
  final VoidCallback onLoadMore;
  final Widget Function(BuildContext context, T item) itemBuilder;
  final EdgeInsets padding;
  final double spacing;

  static const _prefetchAhead = 6;
  static const _skeletonRows = 2;

  @override
  Widget build(BuildContext context) {
    final tail = !hasMore ? 0 : (moreFailed ? 1 : _skeletonRows);

    return ListView.separated(
      padding: padding,
      itemCount: items.length + tail,
      separatorBuilder: (_, _) => SizedBox(height: spacing),
      itemBuilder: (context, i) {
        if (i >= items.length) {
          if (moreFailed) {
            return Center(child: TextButton.icon(onPressed: onLoadMore, icon: const Icon(Icons.refresh), label: Text(context.l10n.retry)));
          }
          return const ListRowSkeleton();
        }
        if (hasMore && i >= items.length - _prefetchAhead) {
          WidgetsBinding.instance.addPostFrameCallback((_) => onLoadMore());
        }
        return itemBuilder(context, items[i]);
      },
    );
  }
}

/// Tucks the header and bottom bar away on a long downward scroll of the screen's own list and
/// brings them back on any upward one. Off on the web: a browser owns the scrolling there (rubber
/// bands, the keyboard) and a bar that vanishes is worse than one that stays.
class ChromeFolder extends ConsumerStatefulWidget {
  const ChromeFolder({super.key, required this.child});

  final Widget child;

  @override
  ConsumerState<ChromeFolder> createState() => _ChromeFolderState();
}

class _ChromeFolderState extends ConsumerState<ChromeFolder> {
  double _downwards = 0;

  @override
  Widget build(BuildContext context) {
    if (kIsWeb) return widget.child;

    return NotificationListener<ScrollUpdateNotification>(
      onNotification: (n) {
        if (n.metrics.axis != Axis.vertical || n.depth != 0) return false;
        final chrome = ref.read(chromeVisibleProvider.notifier);
        final delta = n.scrollDelta ?? 0;
        if (n.metrics.pixels <= 0 || delta < 0) {
          _downwards = 0;
          chrome.show();
          return false;
        }
        _downwards += delta;
        if (_downwards > 48 && n.metrics.pixels > 80) chrome.hide();
        return false;
      },
      child: widget.child,
    );
  }
}

/// The way out of a sheet or a dialog, in the corner where a thumb looks for it. The drag handle
/// and a tap outside still work; this is for everyone who expects a cross.
class SheetClose extends StatelessWidget {
  const SheetClose({super.key, this.onClose});

  final VoidCallback? onClose;

  @override
  Widget build(BuildContext context) => IconButton(
        onPressed: onClose ?? () => Navigator.of(context).maybePop(),
        icon: const Icon(Icons.close_rounded),
        tooltip: context.l10n.close,
        color: AppColors.muted,
      );
}

/// A sheet's first line: what it is on the left, the cross on the right.
class SheetHeader extends StatelessWidget {
  const SheetHeader({super.key, required this.title, this.subtitle, this.trailing});

  final String title;
  final String? subtitle;
  final Widget? trailing;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.fromLTRB(20, 4, 8, 8),
        child: Row(
          children: [
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                mainAxisSize: MainAxisSize.min,
                children: [
                  Text(title, style: Theme.of(context).textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w700)),
                  if (subtitle != null)
                    Text(subtitle!, style: const TextStyle(fontSize: 12, color: AppColors.muted, fontWeight: FontWeight.w600)),
                ],
              ),
            ),
            ?trailing,
            const SheetClose(),
          ],
        ),
      );
}

/// "Save 12%" - the same chip wherever a price is shown with its old one beside it.
class SavingBadge extends StatelessWidget {
  const SavingBadge({super.key, required this.percent});

  final int percent;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
        decoration: BoxDecoration(color: AppColors.limeSoft, borderRadius: BorderRadius.circular(6)),
        child: Text(
          context.l10n.savePercent(localizeDigits('$percent', context.isBangla)),
          style: const TextStyle(color: AppColors.forest, fontSize: 12, fontWeight: FontWeight.w700),
        ),
      );
}
