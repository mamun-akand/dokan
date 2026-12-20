import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api_exception.dart';
import '../../core/category_art.dart';
import '../../core/l10n.dart';
import '../../core/layout.dart';
import '../../core/toast.dart';
import '../../core/language_toggle.dart';
import '../../core/theme.dart';
import '../../models/catalog.dart';
import '../../state/providers.dart';
import '../shop_widgets.dart';
import 'bilingual_name.dart';

class CategoriesScreen extends ConsumerWidget {
  const CategoriesScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final categories = ref.watch(adminCategoriesProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.categories),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () => _edit(context, ref, null),
        icon: const Icon(Icons.add),
        label: Text(l10n.addCategory),
      ),
      body: ReadingColumn(child: categories.when(
        loading: () => const ListSkeleton(),
        error: (error, _) => EmptyState(icon: Icons.wifi_off_outlined, title: describeError(context, error)),
        data: (list) {
          if (list.isEmpty) return EmptyState(icon: Icons.category_outlined, title: l10n.nothingHereYet);
          final groups = _grouped(list);

          return ListView.separated(
            padding: const EdgeInsets.fromLTRB(16, 4, 16, 96),
            itemCount: groups.length,
            separatorBuilder: (_, _) => const SizedBox(height: 10),
            itemBuilder: (context, i) {
              final (parent, children) = groups[i];
              return _RootCard(
                key: ValueKey(parent.categoryId),
                parent: parent,
                children: children,
                onEdit: (c) => _edit(context, ref, c),
                onSwitch: (c, on) => _switch(context, ref, c, on),
              );
            },
          );
        },
      )),
    );
  }

  Future<void> _switch(BuildContext context, WidgetRef ref, Category category, bool on) async {
    try {
      await ref.read(adminServiceProvider).setCategoryActive(category.categoryId, on);
      ref.invalidate(adminCategoriesProvider);
      ref.invalidate(categoriesProvider);
      if (context.mounted) {
        showToast(title: on ? context.l10n.categoryShown : context.l10n.categoryHidden, icon: on ? Icons.visibility_outlined : Icons.visibility_off_outlined);
      }
    } on ApiException catch (error) {
      if (context.mounted) showToast(title: error.localized(context), icon: Icons.block);
    }
  }

  static List<(Category, List<Category>)> _grouped(List<Category> all) {
    final ids = all.map((c) => c.categoryId).toSet();
    final roots = all.where((c) => c.parentCategoryId == 0 || !ids.contains(c.parentCategoryId)).toList();
    return [for (final r in roots) (r, all.where((c) => c.parentCategoryId == r.categoryId).toList())];
  }

  Future<void> _edit(BuildContext context, WidgetRef ref, Category? existing) async {
    if (existing != null && existing.isShared) {
      showToast(title: context.l10n.commonCannotChange, icon: Icons.public);
      return;
    }
    final saved = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => _CategorySheet(existing: existing, all: ref.read(adminCategoriesProvider).value ?? const []),
    );
    if (saved == true && context.mounted) {
      ref.invalidate(adminCategoriesProvider);
      ref.invalidate(categoriesProvider);
      ref.invalidate(setupCountsProvider);
      showToast(title: context.l10n.categorySaved);
    }
  }
}

class _RootCard extends StatefulWidget {
  const _RootCard({super.key, required this.parent, required this.children, required this.onEdit, required this.onSwitch});

  final Category parent;
  final List<Category> children;
  final ValueChanged<Category> onEdit;
  final void Function(Category category, bool on) onSwitch;

  @override
  State<_RootCard> createState() => _RootCardState();
}

class _RootCardState extends State<_RootCard> {
  bool _open = false;

  @override
  Widget build(BuildContext context) {
    final hasChildren = widget.children.isNotEmpty;

    return Card(
      clipBehavior: Clip.antiAlias,
      child: Column(
        children: [
          _Row(
            category: widget.parent,
            subtitle: hasChildren ? context.l10n.subCategoryCount(widget.children.length) : null,
            onTap: hasChildren ? () => setState(() => _open = !_open) : () => widget.onEdit(widget.parent),
            onEdit: () => widget.onEdit(widget.parent),
            onSwitch: (on) => widget.onSwitch(widget.parent, on),
            chevron: hasChildren
                ? AnimatedRotation(
                    turns: _open ? 0.5 : 0,
                    duration: const Duration(milliseconds: 240),
                    curve: Curves.easeOutCubic,
                    child: const Icon(Icons.expand_more_rounded, color: AppColors.muted),
                  )
                : null,
          ),
          AnimatedSize(
            duration: const Duration(milliseconds: 260),
            curve: Curves.easeOutCubic,
            alignment: Alignment.topCenter,
            child: !_open
                ? const SizedBox(width: double.infinity)
                : Column(
                    children: [
                      for (final child in widget.children) ...[
                        const Divider(height: 1, indent: 56),
                        _Row(
                          category: child,
                          child: true,
                          onTap: () => widget.onEdit(child),
                          onEdit: () => widget.onEdit(child),
                          onSwitch: (on) => widget.onSwitch(child, on),
                        ),
                      ],
                    ],
                  ),
          ),
        ],
      ),
    );
  }
}

class _Row extends StatelessWidget {
  const _Row({required this.category, required this.onTap, required this.onEdit, required this.onSwitch, this.subtitle, this.chevron, this.child = false});

  final Category category;
  final String? subtitle;
  final Widget? chevron;
  final VoidCallback onTap;
  final VoidCallback onEdit;
  final ValueChanged<bool> onSwitch;
  final bool child;

  @override
  Widget build(BuildContext context) {
    final secondLine = subtitle ?? (category.nameBn == null || context.isBangla ? null : category.nameBn);

    return AnimatedOpacity(
      duration: const Duration(milliseconds: 200),
      opacity: category.isActive ? 1 : 0.5,
      child: ListTile(
        contentPadding: EdgeInsets.fromLTRB(child ? 28 : 16, 2, 4, 2),
        leading: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (child) const Padding(padding: EdgeInsets.only(right: 6), child: Icon(Icons.subdirectory_arrow_right, size: 16, color: AppColors.muted)),
            CategoryAvatar(category: category, size: child ? 34 : 40),
          ],
        ),
        title: Text(
          context.pick(category.name, category.nameBn),
          maxLines: 1,
          overflow: TextOverflow.ellipsis,
          style: TextStyle(fontWeight: child ? FontWeight.w500 : FontWeight.w700, fontSize: child ? 14 : 15),
        ),
        subtitle: secondLine == null && !category.isShared
            ? null
            : Padding(
                padding: const EdgeInsets.only(top: 2),
                child: Row(
                  children: [
                    if (category.isShared) const Padding(padding: EdgeInsets.only(right: 6), child: CommonTag()),
                    if (secondLine != null) Flexible(child: Text(secondLine, maxLines: 1, overflow: TextOverflow.ellipsis, style: const TextStyle(fontSize: 12))),
                  ],
                ),
              ),
        trailing: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (!category.isShared)
              IconButton(
                onPressed: onEdit,
                icon: const Icon(Icons.edit_outlined, size: 20, color: AppColors.muted),
                visualDensity: VisualDensity.compact,
                tooltip: context.l10n.editCategory,
              ),
            Switch(value: category.isActive, onChanged: onSwitch),
            ?chevron,
          ],
        ),
        onTap: onTap,
      ),
    );
  }
}

class CommonTag extends StatelessWidget {
  const CommonTag({super.key});

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
        decoration: BoxDecoration(color: AppColors.limeSoft, borderRadius: BorderRadius.circular(999)),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            const Icon(Icons.public, size: 12, color: AppColors.forest),
            const SizedBox(width: 4),
            Text(context.l10n.common, style: const TextStyle(fontSize: 11, fontWeight: FontWeight.w600, color: AppColors.forest)),
          ],
        ),
      );
}

class _CategorySheet extends ConsumerStatefulWidget {
  const _CategorySheet({required this.existing, required this.all});

  final Category? existing;
  final List<Category> all;

  @override
  ConsumerState<_CategorySheet> createState() => _CategorySheetState();
}

class _CategorySheetState extends ConsumerState<_CategorySheet> {
  final _formKey = GlobalKey<FormState>();
  late final _name = TextEditingController(text: widget.existing?.name ?? '');
  late final _nameBn = TextEditingController(text: widget.existing?.nameBn ?? '');
  late final _image = TextEditingController(text: widget.existing?.imageUrl ?? '');
  late int _parentId = widget.existing?.parentCategoryId ?? 0;
  bool _busy = false;
  String? _error;

  @override
  void dispose() {
    _name.dispose();
    _nameBn.dispose();
    _image.dispose();
    super.dispose();
  }

  Future<void> _save() async {
    if (!_formKey.currentState!.validate()) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ref.read(adminServiceProvider).saveCategory(
            categoryId: widget.existing?.categoryId,
            name: _name.text.trim(),
            nameBn: _nameBn.text.trim(),
            parentId: _parentId,
            imageUrl: _image.text.trim().isEmpty ? null : _image.text.trim(),
          );
      if (mounted) Navigator.of(context).pop(true);
    } on ApiException catch (error) {
      setState(() {
        _busy = false;
        _error = error.fieldErrors.values.firstOrNull ?? error.localized(context);
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final parents = widget.all.where((c) => c.categoryId != widget.existing?.categoryId && c.parentCategoryId != widget.existing?.categoryId).toList();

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
                  Expanded(child: Text(widget.existing == null ? l10n.addCategory : l10n.editCategory, style: theme.textTheme.titleLarge)),
                  const SheetClose(),
                ],
              ),
              const SizedBox(height: 16),
              BilingualNameFields(english: _name, bangla: _nameBn, autofocus: widget.existing == null),
              const SizedBox(height: 12),
              DropdownButtonFormField<int>(
                initialValue: parents.any((c) => c.categoryId == _parentId) ? _parentId : 0,
                decoration: InputDecoration(labelText: l10n.parentCategory),
                items: [
                  DropdownMenuItem(value: 0, child: Text(l10n.noParent)),
                  for (final c in parents) DropdownMenuItem(value: c.categoryId, child: Text(context.pick(c.name, c.nameBn))),
                ],
                onChanged: (v) => setState(() => _parentId = v ?? 0),
              ),
              const SizedBox(height: 12),
              TextFormField(controller: _image, keyboardType: TextInputType.url, decoration: InputDecoration(labelText: l10n.imageUrl, hintText: 'https://…')),
              if (_error != null) ...[const SizedBox(height: 12), Text(_error!, style: TextStyle(color: theme.colorScheme.error))],
              const SizedBox(height: 20),
              FilledButton(
                onPressed: _busy ? null : _save,
                style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(50)),
                child: _busy ? const SizedBox(height: 20, width: 20, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white)) : Text(l10n.save),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
