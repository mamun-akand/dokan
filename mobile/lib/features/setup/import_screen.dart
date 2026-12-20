import 'dart:typed_data';

import 'package:file_picker/file_picker.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:share_plus/share_plus.dart';

import '../../core/api_exception.dart';
import '../../core/l10n.dart';
import '../../core/layout.dart';
import '../../core/toast.dart';
import '../../core/language_toggle.dart';
import '../../core/theme.dart';
import '../../models/admin.dart';
import '../../state/providers.dart';
import '../shop_widgets.dart';

enum ImportKind { items, prices }

class ImportScreen extends ConsumerStatefulWidget {
  const ImportScreen({super.key, required this.kind});

  final ImportKind kind;

  @override
  ConsumerState<ImportScreen> createState() => _ImportScreenState();
}

class _ImportScreenState extends ConsumerState<ImportScreen> {
  bool _downloading = false;
  bool _uploading = false;
  ImportOutcome? _outcome;
  String? _error;

  String get _kind => widget.kind == ImportKind.items ? 'items' : 'prices';

  Future<void> _download() async {
    setState(() {
      _downloading = true;
      _error = null;
    });
    try {
      final bytes = await ref.read(adminServiceProvider).template(_kind);
      final name = widget.kind == ImportKind.items ? 'items.xlsx' : 'prices-${DateTime.now().toIso8601String().substring(0, 10)}.xlsx';
      await SharePlus.instance.share(ShareParams(
        files: [XFile.fromData(bytes, name: name, mimeType: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet')],
        fileNameOverrides: [name],
        title: name,
      ));
      if (mounted) showToast(title: context.l10n.sheetShared, icon: Icons.ios_share);
    } on ApiException catch (error) {
      setState(() => _error = error.localized(context));
    } finally {
      if (mounted) setState(() => _downloading = false);
    }
  }

  Future<void> _upload() async {
    final picked = await FilePicker.pickFile(type: FileType.custom, allowedExtensions: ['xlsx']);
    if (picked == null) return;
    setState(() {
      _uploading = true;
      _error = null;
      _outcome = null;
    });
    try {
      final Uint8List bytes = await picked.readAsBytes();
      final outcome = await ref.read(adminServiceProvider).upload(_kind, bytes, picked.name);
      setState(() => _outcome = outcome);
      itemsChanged(ref);
      ref.invalidate(adminCategoriesProvider);
      ref.invalidate(categoriesProvider);
      ref.invalidate(unitsProvider);
      ref.invalidate(brandsProvider);
      ref.invalidate(setupCountsProvider);
    } on ApiException catch (error) {
      setState(() => _error = error.fieldErrors['file'] ?? error.localized(context));
    } finally {
      if (mounted) setState(() => _uploading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final bangla = context.isBangla;
    final items = widget.kind == ImportKind.items;
    final outcome = _outcome;

    return Scaffold(
      appBar: AppBar(
        title: Text(items ? l10n.uploadItems : l10n.todaysPrices),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(child: ListView(
        padding: const EdgeInsets.fromLTRB(16, 8, 16, 32),
        children: [
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Text(items ? l10n.uploadItemsSteps : l10n.pricesSteps, style: const TextStyle(height: 1.5)),
            ),
          ),
          const SizedBox(height: 16),
          OutlinedButton.icon(
            onPressed: _downloading ? null : _download,
            icon: _downloading ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2)) : const Icon(Icons.download_outlined),
            label: Text(items ? l10n.downloadTemplate : l10n.downloadPriceSheet),
            style: OutlinedButton.styleFrom(minimumSize: const Size.fromHeight(50), foregroundColor: AppColors.forest, side: const BorderSide(color: AppColors.forest), shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14))),
          ),
          const SizedBox(height: 12),
          BuyButton(label: _uploading ? l10n.uploading : l10n.chooseFile, icon: Icons.upload_file_outlined, busy: _uploading, onPressed: _upload),
          if (_error != null) ...[
            const SizedBox(height: 16),
            Text(_error!, style: TextStyle(color: Theme.of(context).colorScheme.error)),
          ],
          if (outcome != null) ...[
            const SizedBox(height: 20),
            Text(l10n.sheetResult, style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w700)),
            const SizedBox(height: 8),
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  children: [
                    if (outcome.created > 0) _Pill(text: localizeDigits(l10n.rowsCreated(outcome.created), bangla), color: AppColors.forest),
                    if (outcome.updated > 0) _Pill(text: localizeDigits(l10n.rowsUpdated(outcome.updated), bangla), color: const Color(0xFF1D6FB8)),
                    if (outcome.unchanged > 0) _Pill(text: localizeDigits(l10n.rowsUnchanged(outcome.unchanged), bangla), color: AppColors.muted),
                    if (outcome.stockLines > 0) _Pill(text: localizeDigits(l10n.stockLinesPosted(outcome.stockLines), bangla), color: AppColors.forest),
                    if (outcome.failed > 0) _Pill(text: localizeDigits(l10n.rowsFailed(outcome.failed), bangla), color: const Color(0xFFB42318)),
                  ],
                ),
              ),
            ),
            if (outcome.errors.isNotEmpty) ...[
              const SizedBox(height: 8),
              Card(
                child: Column(
                  children: [
                    for (final e in outcome.errors)
                      ListTile(
                        dense: true,
                        leading: const Icon(Icons.error_outline, color: Color(0xFFB42318), size: 20),
                        title: Text(e.row > 0 ? localizeDigits(l10n.rowLabel(e.row), bangla) : l10n.sheetResult, style: const TextStyle(fontWeight: FontWeight.w600)),
                        subtitle: Text(e.message),
                      ),
                  ],
                ),
              ),
            ],
          ],
        ],
      )),
    );
  }
}

class _Pill extends StatelessWidget {
  const _Pill({required this.text, required this.color});

  final String text;
  final Color color;

  @override
  Widget build(BuildContext context) => Container(
        padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 5),
        decoration: BoxDecoration(color: color.withValues(alpha: 0.12), borderRadius: BorderRadius.circular(10)),
        child: Text(text, style: TextStyle(color: color, fontWeight: FontWeight.w700, fontSize: 13)),
      );
}
