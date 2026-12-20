import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/l10n.dart';
import '../../core/layout.dart';
import '../../core/language_toggle.dart';
import '../../core/theme.dart';
import '../../models/admin.dart';
import '../../state/providers.dart';
import 'categories_screen.dart';
import 'import_screen.dart';
import 'items_admin_screen.dart';
import 'master_data_screen.dart';
import 'opening_stock_screen.dart';

class SetupScreen extends ConsumerWidget {
  const SetupScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final counts = ref.watch(setupCountsProvider);
    final session = ref.watch(authControllerProvider).session;
    bool can(String p) => session?.can(p) ?? false;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.shopSetup),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: RefreshIndicator(
        onRefresh: () async => ref.invalidate(setupCountsProvider),
        child: ListView(
          padding: const EdgeInsets.fromLTRB(16, 4, 16, 32),
          children: [
            counts.maybeWhen(
              data: (c) => _Checklist(counts: c, bangla: bangla),
              orElse: () => const SizedBox.shrink(),
            ),
            const SizedBox(height: 16),
            Card(
              child: Column(
                children: [
                  if (can('category.read'))
                    _Door(icon: Icons.category_outlined, title: l10n.categories, onTap: () => _open(context, const CategoriesScreen())),
                  if (can('brand.read') || can('unit.read'))
                    _Door(icon: Icons.sell_outlined, title: l10n.brandsAndUnits, onTap: () => _open(context, const MasterDataScreen())),
                  if (can('item.read'))
                    _Door(icon: Icons.inventory_2_outlined, title: l10n.items, onTap: () => _open(context, const ItemsAdminScreen())),
                  if (can('inventory.post'))
                    _Door(icon: Icons.playlist_add_check_outlined, title: l10n.openingStock, subtitle: l10n.openingStockHint, onTap: () => _open(context, const OpeningStockScreen())),
                ],
              ),
            ),
            const SizedBox(height: 16),
            Card(
              child: Column(
                children: [
                  if (can('item.create'))
                    _Door(icon: Icons.upload_file_outlined, title: l10n.uploadItems, subtitle: l10n.uploadItemsHint, onTap: () => _open(context, const ImportScreen(kind: ImportKind.items))),
                  if (can('item.price'))
                    _Door(icon: Icons.price_change_outlined, title: l10n.todaysPrices, subtitle: l10n.todaysPricesHint, onTap: () => _open(context, const ImportScreen(kind: ImportKind.prices))),
                ],
              ),
            ),
          ],
        ),
      )),
    );
  }

  static void _open(BuildContext context, Widget screen) => Navigator.of(context).push(MaterialPageRoute(builder: (_) => screen));
}

class _Checklist extends StatelessWidget {
  const _Checklist({required this.counts, required this.bangla});

  final SetupCounts counts;
  final bool bangla;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final steps = [
      (l10n.stepCategories, counts.categories),
      (l10n.stepUnits, counts.units),
      (l10n.stepItems, counts.items),
      (l10n.stepStock, counts.stocked),
    ];
    final done = steps.where((s) => s.$2 > 0).length;

    return Container(
      padding: const EdgeInsets.fromLTRB(18, 16, 18, 14),
      decoration: BoxDecoration(
        gradient: const LinearGradient(begin: Alignment.topLeft, end: Alignment.bottomRight, colors: [AppColors.forest, AppColors.forestLight]),
        borderRadius: BorderRadius.circular(20),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(child: Text(l10n.gettingStarted, style: const TextStyle(color: Colors.white, fontSize: 17, fontWeight: FontWeight.w700))),
              Text(localizeDigits(l10n.countOf(done, steps.length), bangla), style: const TextStyle(color: AppColors.lime, fontWeight: FontWeight.w700)),
            ],
          ),
          const SizedBox(height: 10),
          ClipRRect(
            borderRadius: BorderRadius.circular(6),
            child: TweenAnimationBuilder<double>(
              tween: Tween(end: done / steps.length),
              duration: const Duration(milliseconds: 700),
              curve: Curves.easeOutCubic,
              builder: (_, v, _) => LinearProgressIndicator(value: v, minHeight: 6, backgroundColor: Colors.white24, color: AppColors.lime),
            ),
          ),
          const SizedBox(height: 12),
          for (final (label, count) in steps)
            Padding(
              padding: const EdgeInsets.symmetric(vertical: 3),
              child: Row(
                children: [
                  Icon(count > 0 ? Icons.check_circle : Icons.radio_button_unchecked, size: 18, color: count > 0 ? AppColors.lime : Colors.white54),
                  const SizedBox(width: 8),
                  Expanded(child: Text(label, style: TextStyle(color: count > 0 ? Colors.white : Colors.white70, fontWeight: FontWeight.w500))),
                  if (count > 0) Text(localizeDigits('$count', bangla), style: const TextStyle(color: Colors.white70, fontSize: 12)),
                ],
              ),
            ),
        ],
      ),
    );
  }
}

class _Door extends StatelessWidget {
  const _Door({required this.icon, required this.title, this.subtitle, required this.onTap});

  final IconData icon;
  final String title;
  final String? subtitle;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => ListTile(
        leading: Icon(icon, color: AppColors.forest),
        title: Text(title, style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: subtitle == null ? null : Text(subtitle!, maxLines: 2, style: const TextStyle(fontSize: 12)),
        trailing: const Icon(Icons.chevron_right),
        onTap: onTap,
      );
}
