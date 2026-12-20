import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/language_toggle.dart';
import '../models/branch.dart';
import '../state/providers.dart';
import 'branch_location_screen.dart';
import 'home_shell.dart';

class BranchesScreen extends ConsumerWidget {
  const BranchesScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final session = ref.watch(authControllerProvider).session!;
    final branches = ref.watch(branchesProvider);
    final l10n = context.l10n;

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.branches),
        actions: [
          if (session.branches.length > 1)
            IconButton(
              tooltip: l10n.switchBranch,
              onPressed: () => showBranchSwitcher(context, ref),
              icon: const Icon(Icons.swap_horiz),
            ),
          const Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle()),
        ],
      ),
      body: ReadingColumn(child: branches.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (error, _) => _Message(icon: Icons.wifi_off_outlined, text: describeError(context, error)),
        data: (page) => page.items.isEmpty
            ? _Message(icon: Icons.store_outlined, text: l10n.noBranchesYet)
            : RefreshIndicator(
                onRefresh: () async => ref.invalidate(branchesProvider),
                child: ListView.separated(
                  padding: const EdgeInsets.fromLTRB(16, 8, 16, 24),
                  itemCount: page.items.length,
                  separatorBuilder: (_, _) => const SizedBox(height: 10),
                  itemBuilder: (context, index) => _BranchTile(
                    branch: page.items[index],
                    isActive: page.items[index].branchId == session.activeBranchId,
                    canPlace: session.can('branch.update'),
                  ),
                ),
              ),
      )),
    );
  }
}

class _BranchTile extends StatelessWidget {
  const _BranchTile({required this.branch, required this.isActive, required this.canPlace});

  final Branch branch;
  final bool isActive;

  /// Owners and managers who may edit the branch can put it on the shop map.
  final bool canPlace;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final name = context.pick(branch.name, branch.nameBn);

    return Card(
      child: ListTile(
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
        leading: CircleAvatar(
          backgroundColor: isActive ? theme.colorScheme.primary : theme.colorScheme.surfaceContainerHighest,
          foregroundColor: isActive ? Colors.white : theme.colorScheme.onSurfaceVariant,
          child: Text(branch.branchCode.substring(0, branch.branchCode.length.clamp(0, 2))),
        ),
        title: Text(name, style: const TextStyle(fontWeight: FontWeight.w600)),
        subtitle: Text([
          branch.branchCode,
          if (branch.city != null && branch.city!.isNotEmpty) branch.city!,
          if (canPlace) branch.hasLocation ? context.l10n.onTheMap : context.l10n.locationNotSet,
        ].join(' · ')),
        trailing: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (canPlace)
              IconButton(
                tooltip: context.l10n.setLocationOnMap,
                onPressed: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => BranchLocationScreen(branch: branch))),
                icon: Icon(
                  branch.hasLocation ? Icons.where_to_vote : Icons.add_location_alt_outlined,
                  color: theme.colorScheme.primary,
                ),
              ),
            const Icon(Icons.chevron_right),
          ],
        ),
        onTap: () => Navigator.of(context).push(
          MaterialPageRoute(builder: (_) => WarehousesScreen(branch: branch)),
        ),
      ),
    );
  }
}

class WarehousesScreen extends ConsumerWidget {
  const WarehousesScreen({super.key, required this.branch});

  final Branch branch;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final warehouses = ref.watch(warehousesProvider(branch.branchId));

    return Scaffold(
      appBar: AppBar(
        title: Text(context.pick(branch.name, branch.nameBn)),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: warehouses.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (error, _) => _Message(icon: Icons.lock_outline, text: describeError(context, error)),
        data: (page) => page.items.isEmpty
            ? _Message(icon: Icons.inventory_2_outlined, text: context.l10n.noWarehousesInBranch)
            : RefreshIndicator(
                onRefresh: () async => ref.invalidate(warehousesProvider(branch.branchId)),
                child: ListView.separated(
                  padding: const EdgeInsets.fromLTRB(16, 16, 16, 24),
                  itemCount: page.items.length,
                  separatorBuilder: (_, _) => const SizedBox(height: 10),
                  itemBuilder: (context, index) {
                    final warehouse = page.items[index];

                    return Card(
                      child: ListTile(
                        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
                        leading: const CircleAvatar(child: Icon(Icons.inventory_2_outlined, size: 20)),
                        title: Text(context.pick(warehouse.name, warehouse.nameBn), style: const TextStyle(fontWeight: FontWeight.w600)),
                        subtitle: Text(warehouse.warehouseCode),
                        trailing: warehouse.isDefault
                            ? Chip(
                                label: Text(context.l10n.defaultLabel),
                                visualDensity: VisualDensity.compact,
                                side: BorderSide.none,
                                backgroundColor: Theme.of(context).colorScheme.secondaryContainer,
                              )
                            : null,
                      ),
                    );
                  },
                ),
              ),
      )),
    );
  }
}

class _Message extends StatelessWidget {
  const _Message({required this.icon, required this.text});

  final IconData icon;
  final String text;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Center(
      child: Padding(
        padding: const EdgeInsets.all(32),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, size: 40, color: theme.colorScheme.onSurfaceVariant),
            const SizedBox(height: 12),
            Text(
              text,
              textAlign: TextAlign.center,
              style: theme.textTheme.bodyMedium?.copyWith(color: theme.colorScheme.onSurfaceVariant),
            ),
          ],
        ),
      ),
    );
  }
}
