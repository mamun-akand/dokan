import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/theme.dart';
import '../models/catalog.dart';
import '../state/providers.dart';
import 'shop_tools.dart';
import 'shop_widgets.dart';

/// The product, the way a shopper expects it: a quick view that slides up over the shelf with the
/// picture, the name, the price and the + on one line. Nothing to scroll for before adding. On a
/// wide screen it is a centred card instead of a sheet. Paints at once from the shelf's own copy of
/// the product; the full detail (options, pictures, description) fills in behind it.
Future<void> showProductSheet(BuildContext context, Product product) {
  if (isWide(context)) {
    return showDialog<void>(
      context: context,
      builder: (_) => Dialog(
        insetPadding: const EdgeInsets.all(24),
        clipBehavior: Clip.antiAlias,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(24)),
        child: ConstrainedBox(constraints: const BoxConstraints(maxWidth: 880, maxHeight: 640), child: _QuickView(product: product, wide: true)),
      ),
    );
  }

  return showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    useSafeArea: true,
    showDragHandle: true,
    backgroundColor: Colors.white,
    constraints: BoxConstraints(maxHeight: MediaQuery.sizeOf(context).height * 0.92),
    builder: (_) => _QuickView(product: product, wide: false),
  );
}

class _QuickView extends ConsumerStatefulWidget {
  const _QuickView({required this.product, required this.wide});

  final Product product;
  final bool wide;

  @override
  ConsumerState<_QuickView> createState() => _QuickViewState();
}

class _QuickViewState extends ConsumerState<_QuickView> {
  int? _variantId;
  bool _aboutOpen = false;

  @override
  Widget build(BuildContext context) {
    final loaded = ref.watch(productDetailProvider(widget.product.itemId));
    final detail = loaded.value;
    final product = detail?.product ?? widget.product;
    final variants = detail?.variants ?? const <ProductVariant>[];
    final images = detail == null || detail.images.isEmpty ? [if (product.imageUrl != null) product.imageUrl!] : detail.images;
    final selected = variants.where((v) => v.variantId == _variantId).firstOrNull;

    final picture = _Gallery(images: images);
    final facts = _Facts(
      withBuy: widget.wide,
      product: product,
      variants: variants,
      selected: selected,
      onVariant: (id) => setState(() => _variantId = id),
      about: detail == null ? null : _about(context, detail),
      aboutOpen: _aboutOpen,
      onAboutToggle: () => setState(() => _aboutOpen = !_aboutOpen),
      error: loaded.hasError ? describeError(context, loaded.error!) : null,
    );

    if (widget.wide) {
      return Stack(
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              SizedBox(width: 400, child: AspectRatio(aspectRatio: 1, child: picture)),
              Expanded(
                child: SingleChildScrollView(padding: const EdgeInsets.fromLTRB(28, 24, 28, 24), child: facts),
              ),
            ],
          ),
          const Positioned(top: 8, right: 8, child: SheetClose()),
        ],
      );
    }

    // On a phone the buy button is pinned to the bottom of the sheet, under the thumb, instead of
    // sitting at the end of the price line where it has to be reached for.
    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        Flexible(
          child: SingleChildScrollView(
            padding: const EdgeInsets.fromLTRB(20, 0, 20, 16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Stack(
                  children: [
                    ClipRRect(borderRadius: BorderRadius.circular(20), child: AspectRatio(aspectRatio: 1.25, child: picture)),
                    const Positioned(
                      top: 6,
                      right: 6,
                      child: CircleAvatar(backgroundColor: Colors.white, radius: 18, child: SheetClose()),
                    ),
                  ],
                ),
                const SizedBox(height: 16),
                facts,
              ],
            ),
          ),
        ),
        _BuyBar(product: product, selected: selected, needsChoice: variants.isNotEmpty && selected == null),
      ],
    );
  }

  static String? _about(BuildContext context, ProductDetail detail) {
    final long = context.pick(detail.description ?? '', detail.descriptionBn);
    if (long.trim().isNotEmpty) return long;
    final short = context.pick(detail.product.shortDescription ?? '', detail.product.shortDescriptionBn);
    return short.trim().isNotEmpty ? short : null;
  }
}

/// The phone sheet's foot: the price on the left, the way into the bag on the right, both always
/// on screen however far the sheet is scrolled.
class _BuyBar extends StatelessWidget {
  const _BuyBar({required this.product, required this.selected, required this.needsChoice});

  final Product product;
  final ProductVariant? selected;
  final bool needsChoice;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final sellable = product.isSellableOnline && product.isActive;

    return Container(
      padding: EdgeInsets.fromLTRB(20, 12, 20, 18 + MediaQuery.paddingOf(context).bottom),
      decoration: const BoxDecoration(
        color: Colors.white,
        border: Border(top: BorderSide(color: AppColors.line)),
      ),
      child: Row(
        children: [
          Expanded(
            child: !sellable || needsChoice
                ? Text(
                    needsChoice ? l10n.chooseSize : l10n.inStoreOnly,
                    style: const TextStyle(color: AppColors.muted, fontWeight: FontWeight.w600),
                  )
                : Wrap(
                    crossAxisAlignment: WrapCrossAlignment.center,
                    spacing: 8,
                    runSpacing: 2,
                    children: [
                      PriceLine(price: selected?.price ?? product.price, mrp: selected == null ? product.mrp : null, size: 20),
                      if (product.hasSaving && selected == null) SavingBadge(percent: product.discountPercent),
                    ],
                  ),
          ),
          // Kept to the right, where a thumb already rests, rather than stretched across the foot.
          if (sellable && !needsChoice)
            SizedBox(
              width: 150,
              child: AddControl(itemId: product.itemId, variantId: selected?.variantId ?? 0, compact: false, fullWidth: true),
            ),
        ],
      ),
    );
  }
}

class _Facts extends StatelessWidget {
  const _Facts({
    required this.withBuy,
    required this.product,
    required this.variants,
    required this.selected,
    required this.onVariant,
    required this.about,
    required this.aboutOpen,
    required this.onAboutToggle,
    required this.error,
  });

  /// The wide dialog keeps the add button on the price line; the phone sheet has it pinned at the
  /// foot instead, so here there is nothing to draw.
  final bool withBuy;
  final Product product;
  final List<ProductVariant> variants;
  final ProductVariant? selected;
  final ValueChanged<int?> onVariant;
  final String? about;
  final bool aboutOpen;
  final VoidCallback onAboutToggle;
  final String? error;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final l10n = context.l10n;

    final name = context.pick(product.name, product.nameBn);
    final brand = product.brandName == null ? null : context.pick(product.brandName!, product.brandNameBn);
    final unit = product.unitShortName == null ? null : context.pick(product.unitShortName!, product.unitShortNameBn);
    final under = [if (brand != null) brand, if (unit != null) l10n.perUnit(unit)].join(' · ');
    final price = selected?.price ?? product.price;
    final needsChoice = variants.isNotEmpty && selected == null;
    final sellable = product.isSellableOnline && product.isActive;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(name, style: theme.textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w700, height: 1.2)),
        if (under.isNotEmpty) ...[
          const SizedBox(height: 4),
          Text(under, style: theme.textTheme.bodyMedium?.copyWith(color: AppColors.muted)),
        ],
        const SizedBox(height: 14),
        // Price and the + on one line: the two things a shopper came for, never apart. On a phone
        // both live in the bar pinned at the foot instead, so this line would only repeat them.
        if (withBuy)
        Row(
          children: [
            Expanded(
              child: Wrap(
                crossAxisAlignment: WrapCrossAlignment.center,
                spacing: 8,
                runSpacing: 4,
                children: [
                  PriceLine(price: price, mrp: selected == null ? product.mrp : null, size: 24),
                  if (product.hasSaving && selected == null) SavingBadge(percent: product.discountPercent),
                ],
              ),
            ),
            if (withBuy) ...[
              const SizedBox(width: 12),
              if (!sellable)
                Text(l10n.inStoreOnly, style: const TextStyle(color: AppColors.muted, fontWeight: FontWeight.w600))
              else if (needsChoice)
                Text(l10n.chooseSize, style: const TextStyle(color: AppColors.muted, fontWeight: FontWeight.w600))
              else
                AddControl(itemId: product.itemId, variantId: selected?.variantId ?? 0, compact: false),
            ],
          ],
        ),
        ShopTools(product: product),
        if (variants.isNotEmpty) ...[
          const SizedBox(height: 18),
          Text(l10n.options, style: theme.textTheme.titleSmall?.copyWith(fontWeight: FontWeight.w700)),
          const SizedBox(height: 8),
          Wrap(
            spacing: 8,
            runSpacing: 8,
            children: [
              for (final variant in variants)
                ChoiceChip(
                  label: Text(_variantLabel(context, variant, product)),
                  selected: selected?.variantId == variant.variantId,
                  showCheckmark: false,
                  backgroundColor: Colors.white,
                  selectedColor: AppColors.forest,
                  labelStyle: TextStyle(
                    color: selected?.variantId == variant.variantId ? Colors.white : theme.colorScheme.onSurface,
                    fontWeight: FontWeight.w500,
                  ),
                  side: BorderSide(color: selected?.variantId == variant.variantId ? Colors.transparent : AppColors.line),
                  onSelected: (_) => onVariant(selected?.variantId == variant.variantId ? null : variant.variantId),
                ),
            ],
          ),
        ],
        if (about != null) ...[
          const SizedBox(height: 18),
          Text(l10n.about, style: theme.textTheme.titleSmall?.copyWith(fontWeight: FontWeight.w700)),
          const SizedBox(height: 6),
          GestureDetector(
            onTap: onAboutToggle,
            child: AnimatedSize(
              duration: const Duration(milliseconds: 200),
              alignment: Alignment.topCenter,
              child: Text(
                about!,
                maxLines: aboutOpen ? null : 3,
                overflow: aboutOpen ? TextOverflow.visible : TextOverflow.ellipsis,
                style: theme.textTheme.bodyMedium?.copyWith(height: 1.5),
              ),
            ),
          ),
        ],
        if (error != null) ...[
          const SizedBox(height: 14),
          Text(error!, style: const TextStyle(color: AppColors.muted, fontSize: 13)),
        ],
      ],
    );
  }

  static String _variantLabel(BuildContext context, ProductVariant variant, Product product) {
    final full = context.pick(variant.name, variant.nameBn);
    final prefix = '${context.pick(product.name, product.nameBn)} - ';
    return full.startsWith(prefix) ? full.substring(prefix.length) : full;
  }
}

class _Gallery extends StatefulWidget {
  const _Gallery({required this.images});

  final List<String> images;

  @override
  State<_Gallery> createState() => _GalleryState();
}

class _GalleryState extends State<_Gallery> {
  final _controller = PageController();
  int _page = 0;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    if (widget.images.isEmpty) {
      return Container(color: AppColors.ground, child: const Icon(Icons.image_outlined, size: 56, color: AppColors.muted));
    }

    return Stack(
      fit: StackFit.expand,
      children: [
        PageView.builder(
          controller: _controller,
          onPageChanged: (page) => setState(() => _page = page),
          itemCount: widget.images.length,
          itemBuilder: (context, index) => ProductImage(url: widget.images[index]),
        ),
        if (widget.images.length > 1)
          Positioned(
            bottom: 12,
            left: 0,
            right: 0,
            child: Row(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                for (var i = 0; i < widget.images.length; i++)
                  AnimatedContainer(
                    duration: const Duration(milliseconds: 200),
                    margin: const EdgeInsets.symmetric(horizontal: 3),
                    width: i == _page ? 18 : 6,
                    height: 6,
                    decoration: BoxDecoration(
                      color: i == _page ? AppColors.forest : Colors.white.withValues(alpha: 0.8),
                      borderRadius: BorderRadius.circular(3),
                    ),
                  ),
              ],
            ),
          ),
      ],
    );
  }
}
