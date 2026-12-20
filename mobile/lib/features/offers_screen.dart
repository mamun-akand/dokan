import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/toast.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../models/commerce.dart';
import '../state/providers.dart';
import 'bottom_bar.dart';
import 'products_screen.dart';
import 'shop_widgets.dart';

class OffersScreen extends ConsumerWidget {
  const OffersScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final products = ref.watch(offersProvider);
    final banners = ref.watch(offerBannersProvider).value ?? const <OfferBanner>[];

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.offers),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ChromeFolder(
        child: products.when(
          loading: () => const ListSkeleton(),
          error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
          data: (items) => items.isEmpty && banners.isEmpty
              ? EmptyState(icon: Icons.local_offer_outlined, title: l10n.noOffersNow, hint: l10n.noOffersNowHint)
              : RefreshIndicator(
                  onRefresh: () async {
                    ref.invalidate(offersProvider);
                    ref.invalidate(offerBannersProvider);
                  },
                  child: CustomScrollView(
                    slivers: [
                      if (banners.isNotEmpty) ...[
                        SliverToBoxAdapter(child: _SectionTitle(l10n.currentOffers)),
                        SliverPadding(
                          padding: const EdgeInsets.fromLTRB(16, 0, 16, 8),
                          sliver: SliverList.separated(
                            itemCount: banners.length,
                            separatorBuilder: (_, _) => const SizedBox(height: 8),
                            itemBuilder: (context, i) => _OfferCard(banner: banners[i]),
                          ),
                        ),
                      ],
                      if (items.isNotEmpty) ...[
                        SliverToBoxAdapter(child: _SectionTitle(l10n.reducedPrices)),
                        SliverPadding(
                          padding: const EdgeInsets.fromLTRB(16, 0, 16, BottomBar.clearance),
                          sliver: SliverGrid.builder(
                            gridDelegate: const SliverGridDelegateWithMaxCrossAxisExtent(maxCrossAxisExtent: 230, mainAxisSpacing: 12, crossAxisSpacing: 12, childAspectRatio: 0.74),
                            itemCount: items.length,
                            itemBuilder: (context, i) => ProductCard(product: items[i], showSaving: true),
                          ),
                        ),
                      ] else
                        const SliverToBoxAdapter(child: SizedBox(height: BottomBar.clearance)),
                    ],
                  ),
                ),
        ),
      ),
    );
  }
}

class _SectionTitle extends StatelessWidget {
  const _SectionTitle(this.text);

  final String text;

  @override
  Widget build(BuildContext context) => Padding(
        padding: const EdgeInsets.fromLTRB(20, 12, 20, 10),
        child: Text(text, style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w700, color: AppColors.ink)),
      );
}

class _OfferCard extends StatelessWidget {
  const _OfferCard({required this.banner});

  final OfferBanner banner;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final icon = switch (banner.kind) {
      'coupon' => Icons.confirmation_number_outlined,
      'delivery' => Icons.local_shipping_outlined,
      _ => Icons.local_offer_outlined,
    };

    return Card(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(14, 14, 14, 14),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Container(
              width: 40,
              height: 40,
              decoration: BoxDecoration(color: AppColors.limeSoft, borderRadius: BorderRadius.circular(12)),
              child: Icon(icon, color: AppColors.forest, size: 22),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(context.pick(banner.title, banner.titleBn), style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 15)),
                  const SizedBox(height: 2),
                  Text(context.pick(banner.subtitle, banner.subtitleBn), style: const TextStyle(color: AppColors.muted, fontSize: 13, height: 1.35)),
                  if (banner.endsAt != null) ...[
                    const SizedBox(height: 4),
                    Text(l10n.endsOn(formatWhen(banner.endsAt!, bangla: bangla, withTime: false)), style: const TextStyle(color: AppColors.muted, fontSize: 12)),
                  ],
                ],
              ),
            ),
            if (banner.code != null) ...[
              const SizedBox(width: 8),
              InkWell(
                borderRadius: BorderRadius.circular(10),
                onTap: () {
                  Clipboard.setData(ClipboardData(text: banner.code!));
                  showToast(title: l10n.codeCopied(banner.code!), icon: Icons.content_copy_rounded);
                },
                child: Container(
                  padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                  decoration: BoxDecoration(border: Border.all(color: AppColors.forest, width: 1.2), borderRadius: BorderRadius.circular(10)),
                  child: Text(banner.code!, style: const TextStyle(color: AppColors.forest, fontWeight: FontWeight.w700, fontSize: 12, letterSpacing: 0.5)),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
