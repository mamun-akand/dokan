import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api_exception.dart';
import '../../core/l10n.dart';
import '../../core/layout.dart';
import '../../core/toast.dart';
import '../../core/language_toggle.dart';
import '../../core/theme.dart';
import '../../models/admin.dart';
import '../../state/providers.dart';
import '../shop_widgets.dart';
import 'bilingual_name.dart';
import 'categories_screen.dart' show CommonTag;

class MasterDataScreen extends ConsumerWidget {
  const MasterDataScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;

    return DefaultTabController(
      length: 2,
      child: Builder(
        builder: (context) => Scaffold(
          appBar: AppBar(
            title: Text(l10n.brandsAndUnits),
            actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
            bottom: TabBar(
              labelColor: AppColors.forest,
              unselectedLabelColor: AppColors.muted,
              indicatorColor: AppColors.forest,
              indicatorSize: TabBarIndicatorSize.label,
              dividerColor: AppColors.line,
              tabs: [Tab(text: l10n.brands), Tab(text: l10n.units)],
            ),
          ),
          floatingActionButton: FloatingActionButton.extended(
            onPressed: () => DefaultTabController.of(context).index == 0 ? _editBrand(context, ref, null) : _editUnit(context, ref, null),
            icon: const Icon(Icons.add),
            label: Text(l10n.add),
          ),
          body: ReadingColumn(child: TabBarView(
            children: [
              ref.watch(brandsProvider).when(
                    loading: () => const ListSkeleton(),
                    error: (e, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, e)),
                    data: (brands) => brands.isEmpty
                        ? EmptyState(icon: Icons.sell_outlined, title: l10n.nothingHereYet)
                        : _RowsCard(
                            rows: [
                              for (final b in brands)
                                _Row(
                                  badge: b.name.trim().isEmpty ? '?' : b.name.trim()[0].toUpperCase(),
                                  title: b.name,
                                  subtitle: b.nameBn ?? '—',
                                  faded: !b.isActive,
                                  shared: b.isShared,
                                  onTap: () => _editBrand(context, ref, b),
                                ),
                            ],
                          ),
                  ),
              ref.watch(unitsProvider).when(
                    loading: () => const ListSkeleton(),
                    error: (e, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, e)),
                    data: (units) => units.isEmpty
                        ? EmptyState(icon: Icons.straighten_outlined, title: l10n.nothingHereYet)
                        : _RowsCard(
                            rows: [
                              for (final u in units)
                                _Row(
                                  badge: u.shortName,
                                  title: '${u.name}${u.nameBn == null ? '' : ' · ${u.nameBn}'}',
                                  subtitle: u.shortNameBn == null ? u.shortName : '${u.shortName} · ${u.shortNameBn}',
                                  tag: u.decimalPlaces == 0 ? l10n.wholeUnits : localizeDigits(l10n.decimalsTag(u.decimalPlaces), context.isBangla),
                                  shared: u.isShared,
                                  onTap: () => _editUnit(context, ref, u),
                                ),
                            ],
                          ),
                  ),
            ],
          )),
        ),
      ),
    );
  }

  Future<void> _editBrand(BuildContext context, WidgetRef ref, Brand? existing) async {
    if (existing != null && existing.isShared) {
      showToast(title: context.l10n.commonCannotChange, icon: Icons.public);
      return;
    }
    final ok = await showModalBottomSheet<bool>(context: context, isScrollControlled: true, showDragHandle: true, builder: (_) => _BrandSheet(existing: existing));
    if (ok == true && context.mounted) {
      ref.invalidate(brandsProvider);
      showToast(title: context.l10n.brandSaved);
    }
  }

  Future<void> _editUnit(BuildContext context, WidgetRef ref, Unit? existing) async {
    if (existing != null && existing.isShared) {
      showToast(title: context.l10n.commonCannotChange, icon: Icons.public);
      return;
    }
    final ok = await showModalBottomSheet<bool>(context: context, isScrollControlled: true, showDragHandle: true, builder: (_) => _UnitSheet(existing: existing));
    if (ok == true && context.mounted) {
      ref.invalidate(unitsProvider);
      ref.invalidate(setupCountsProvider);
      showToast(title: context.l10n.unitSaved);
    }
  }
}

class _RowsCard extends StatelessWidget {
  const _RowsCard({required this.rows});

  final List<Widget> rows;

  @override
  Widget build(BuildContext context) => ListView(
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 96),
        children: [
          Card(
            clipBehavior: Clip.antiAlias,
            child: Column(
              children: [
                for (var i = 0; i < rows.length; i++) ...[
                  if (i > 0) const Divider(height: 1, indent: 68),
                  rows[i],
                ],
              ],
            ),
          ),
        ],
      );
}

class _Row extends StatelessWidget {
  const _Row({required this.badge, required this.title, required this.subtitle, required this.onTap, this.tag, this.faded = false, this.shared = false});

  final String badge;
  final String title;
  final String subtitle;
  final String? tag;
  final bool faded;

  final bool shared;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => ListTile(
        onTap: onTap,
        leading: Container(
          width: 40,
          height: 40,
          alignment: Alignment.center,
          decoration: BoxDecoration(color: faded ? const Color(0xFFECEEEA) : AppColors.limeSoft, borderRadius: BorderRadius.circular(12)),
          child: Text(badge, style: TextStyle(color: faded ? AppColors.muted : AppColors.forest, fontWeight: FontWeight.w800, fontSize: badge.length > 2 ? 11 : 13)),
        ),
        title: Text(title, style: TextStyle(fontWeight: FontWeight.w600, color: faded ? AppColors.muted : AppColors.ink)),
        subtitle: Text(subtitle, style: const TextStyle(fontSize: 12)),
        trailing: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (tag != null)
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                decoration: BoxDecoration(color: const Color(0xFFECEEEA), borderRadius: BorderRadius.circular(8)),
                child: Text(tag!, style: const TextStyle(fontSize: 11, color: AppColors.muted, fontWeight: FontWeight.w600)),
              ),
            const SizedBox(width: 8),
            if (shared) const CommonTag() else const Icon(Icons.edit_outlined, size: 20, color: AppColors.muted),
          ],
        ),
      );
}

class _BrandSheet extends ConsumerStatefulWidget {
  const _BrandSheet({required this.existing});

  final Brand? existing;

  @override
  ConsumerState<_BrandSheet> createState() => _BrandSheetState();
}

class _BrandSheetState extends ConsumerState<_BrandSheet> {
  final _formKey = GlobalKey<FormState>();
  late final _name = TextEditingController(text: widget.existing?.name ?? '');
  late final _nameBn = TextEditingController(text: widget.existing?.nameBn ?? '');
  late bool _active = widget.existing?.isActive ?? true;
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _name.dispose();
    _nameBn.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref.read(adminServiceProvider).saveBrand(brandId: widget.existing?.brandId, name: _name.text.trim(), nameBn: _nameBn.text.trim(), isActive: _active);
      if (mounted) Navigator.of(context).pop(true);
    } on ApiException catch (error) {
      setState(() {
        _busy = false;
        _error = error.localized(context);
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Padding(
      padding: EdgeInsets.fromLTRB(24, 0, 24, 24 + MediaQuery.viewInsetsOf(context).bottom),
      child: Form(
        key: _formKey,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                Expanded(child: Text(widget.existing == null ? l10n.addBrand : l10n.editBrand, style: Theme.of(context).textTheme.titleLarge)),
                const SheetClose(),
              ],
            ),
            const SizedBox(height: 16),
            BilingualNameFields(english: _name, bangla: _nameBn, autofocus: widget.existing == null),
            if (widget.existing != null)
              SwitchListTile(contentPadding: EdgeInsets.zero, value: _active, activeThumbColor: AppColors.forest, title: Text(l10n.activeItem), onChanged: (v) => setState(() => _active = v)),
            if (_error != null) ...[const SizedBox(height: 12), Text(_error!, style: TextStyle(color: Theme.of(context).colorScheme.error))],
            const SizedBox(height: 20),
            FilledButton(onPressed: _busy ? null : _save, style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(50)), child: Text(l10n.save)),
          ],
        ),
      ),
    );
  }
}

class _UnitSheet extends ConsumerStatefulWidget {
  const _UnitSheet({required this.existing});

  final Unit? existing;

  @override
  ConsumerState<_UnitSheet> createState() => _UnitSheetState();
}

class _UnitSheetState extends ConsumerState<_UnitSheet> {
  final _formKey = GlobalKey<FormState>();
  late final _name = TextEditingController(text: widget.existing?.name ?? '');
  late final _nameBn = TextEditingController(text: widget.existing?.nameBn ?? '');
  late final _short = TextEditingController(text: widget.existing?.shortName ?? '');
  late final _shortBn = TextEditingController(text: widget.existing?.shortNameBn ?? '');
  late int _decimals = widget.existing?.decimalPlaces ?? 0;
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    for (final c in [_name, _nameBn, _short, _shortBn]) {
      c.dispose();
    }
    super.dispose();
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref.read(adminServiceProvider).saveUnit(
            unitId: widget.existing?.unitId,
            name: _name.text.trim(),
            nameBn: _nameBn.text.trim(),
            shortName: _short.text.trim(),
            shortNameBn: _shortBn.text.trim().isEmpty ? null : _shortBn.text.trim(),
            decimalPlaces: _decimals,
          );
      if (mounted) Navigator.of(context).pop(true);
    } on ApiException catch (error) {
      setState(() {
        _busy = false;
        _error = error.localized(context);
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Padding(
      padding: EdgeInsets.fromLTRB(24, 0, 24, 24 + MediaQuery.viewInsetsOf(context).bottom),
      child: SingleChildScrollView(
        child: Form(
          key: _formKey,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Row(
                children: [
                  Expanded(child: Text(widget.existing == null ? l10n.addUnit : l10n.editUnit, style: Theme.of(context).textTheme.titleLarge)),
                  const SheetClose(),
                ],
              ),
              const SizedBox(height: 16),
              BilingualNameFields(english: _name, bangla: _nameBn, autofocus: widget.existing == null),
              const SizedBox(height: 12),
              Row(
                children: [
                  Expanded(
                    child: TextFormField(
                      controller: _short,
                      decoration: InputDecoration(label: requiredLabel(l10n.shortName), hintText: 'kg'),
                      validator: (v) => (v == null || v.trim().isEmpty) ? l10n.requiredField : null,
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(child: TextFormField(controller: _shortBn, decoration: InputDecoration(labelText: l10n.shortNameBangla, hintText: 'কেজি'))),
                ],
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<int>(
                initialValue: _decimals,
                decoration: InputDecoration(labelText: l10n.decimalPlaces, helperText: l10n.decimalsHint),
                items: [for (final d in [0, 1, 2, 3]) DropdownMenuItem(value: d, child: Text('$d'))],
                onChanged: (v) => setState(() => _decimals = v ?? 0),
              ),
              if (_error != null) ...[const SizedBox(height: 12), Text(_error!, style: TextStyle(color: Theme.of(context).colorScheme.error))],
              const SizedBox(height: 20),
              FilledButton(onPressed: _busy ? null : _save, style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(50)), child: Text(l10n.save)),
            ],
          ),
        ),
      ),
    );
  }
}
