import 'package:flutter/material.dart';

import '../../core/l10n.dart';
import '../../core/theme.dart';
import '../../models/item_check.dart';
import '../shop_widgets.dart';

/// The product sources by the name staff know them by.
String sourceLabel(BuildContext context, String source) => switch (source) {
      'reference' => context.l10n.sourceReference,
      'shops' => context.l10n.sourceShops,
      'openfoodfacts' => 'Open Food Facts',
      'openbeautyfacts' => 'Open Beauty Facts',
      'openproductsfacts' => 'Open Products Facts',
      'upcitemdb' => 'UPCitemdb',
      _ => source,
    };

const _red = Color(0xFFB42318);
const _redSoft = Color(0xFFFDECEA);
const _amber = Color(0xFFB54708);
const _amberSoft = Color(0xFFFFF4E5);

/// What every source says about the item being edited, in one card: a verdict line, then each thing that
/// looks wrong with its fix one tap away. Quiet when all is well; it never blocks saving.
class ItemCheckCard extends StatelessWidget {
  const ItemCheckCard({
    super.key,
    required this.check,
    required this.checking,
    required this.onUseName,
    required this.onUseBrand,
    required this.onUsePicture,
    required this.onRecheck,
    this.pictureBusy = false,
  });

  final ItemCheck? check;
  final bool checking;
  final ValueChanged<String> onUseName;
  final ValueChanged<int> onUseBrand;
  final ValueChanged<String> onUsePicture;
  final VoidCallback onRecheck;
  final bool pictureBusy;

  @override
  Widget build(BuildContext context) {
    final check = this.check;

    return AnimatedSize(
      duration: const Duration(milliseconds: 250),
      curve: Curves.easeOutCubic,
      alignment: Alignment.topCenter,
      child: AnimatedSwitcher(
        duration: const Duration(milliseconds: 200),
        child: check == null
            ? (checking ? _Checking(key: const ValueKey('checking')) : const SizedBox.shrink(key: ValueKey('none')))
            : _Result(
                key: ValueKey(check),
                check: check,
                checking: checking,
                onUseName: onUseName,
                onUseBrand: onUseBrand,
                onUsePicture: onUsePicture,
                onRecheck: onRecheck,
                pictureBusy: pictureBusy,
              ),
      ),
    );
  }
}

class _Checking extends StatelessWidget {
  const _Checking({super.key});

  @override
  Widget build(BuildContext context) => Container(
        margin: const EdgeInsets.only(top: 12),
        padding: const EdgeInsets.all(12),
        decoration: BoxDecoration(color: AppColors.ground, borderRadius: BorderRadius.circular(12), border: Border.all(color: AppColors.line)),
        child: Row(
          children: [
            const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2, color: AppColors.forest)),
            const SizedBox(width: 12),
            Expanded(child: Text(context.l10n.checkingSources, style: const TextStyle(color: AppColors.muted, fontWeight: FontWeight.w600))),
          ],
        ),
      );
}

class _Result extends StatefulWidget {
  const _Result({
    super.key,
    required this.check,
    required this.checking,
    required this.onUseName,
    required this.onUseBrand,
    required this.onUsePicture,
    required this.onRecheck,
    required this.pictureBusy,
  });

  final ItemCheck check;
  final bool checking;
  final ValueChanged<String> onUseName;
  final ValueChanged<int> onUseBrand;
  final ValueChanged<String> onUsePicture;
  final VoidCallback onRecheck;
  final bool pictureBusy;

  @override
  State<_Result> createState() => _ResultState();
}

class _ResultState extends State<_Result> {
  bool _showSources = false;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final check = widget.check;
    final verified = check.verified;
    final unknown = check.confidence == 'none';

    final (Color ink, Color fill, IconData icon, String title) = check.hasError
        ? (_red, _redSoft, Icons.error_outline_rounded, l10n.checkFixFirst)
        : check.hasWarning
            ? (_amber, _amberSoft, Icons.warning_amber_rounded, l10n.checkPleaseLook)
            : unknown
                ? (AppColors.muted, AppColors.ground, Icons.help_outline_rounded, l10n.checkUnknownTitle)
                : verified != null
                    ? (AppColors.forest, AppColors.limeSoft, Icons.verified_outlined, l10n.checkVerified(verified.count ?? 1))
                    : (AppColors.forest, AppColors.limeSoft, Icons.check_circle_outline_rounded, l10n.checkLooksRight);

    final origin = context.isBangla ? (check.originNameBn ?? check.originName) : check.originName;
    // The sources' small disagreements among themselves (a marketplace listing another size) stay in "what each
    // source says"; the card lists only what staff should look at or can fix.
    final findings = check.findings
        .where((f) => f.code != 'verified' && _sentence(context, f) != null)
        .where((f) => !(f.severity == 'info' && (f.code == 'size-conflict' || f.code == 'sources-disagree')))
        .toList();

    return Container(
      margin: const EdgeInsets.only(top: 12),
      padding: const EdgeInsets.fromLTRB(12, 8, 4, 8),
      decoration: BoxDecoration(color: fill, borderRadius: BorderRadius.circular(12)),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(icon, color: ink, size: 20),
              const SizedBox(width: 10),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(title, style: TextStyle(fontWeight: FontWeight.w700, color: ink)),
                    if (origin != null) Text(l10n.checkOrigin(origin), style: const TextStyle(fontSize: 12, color: AppColors.muted)),
                  ],
                ),
              ),
              widget.checking
                  ? const Padding(padding: EdgeInsets.all(14), child: SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2)))
                  : IconButton(icon: const Icon(Icons.refresh_rounded, size: 20), color: AppColors.muted, tooltip: l10n.checkRecheck, onPressed: widget.onRecheck),
            ],
          ),
          for (final f in findings) _FindingRow(finding: f, text: _sentence(context, f)!, action: _action(context, f), pictureBusy: widget.pictureBusy),
          if (check.sources.isNotEmpty) ...[
            InkWell(
              borderRadius: BorderRadius.circular(8),
              onTap: () => setState(() => _showSources = !_showSources),
              child: Padding(
                padding: const EdgeInsets.fromLTRB(0, 8, 8, 4),
                child: Row(
                  children: [
                    Text(l10n.checkWhatSourcesSay(check.sources.length), style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: AppColors.forest)),
                    AnimatedRotation(
                      turns: _showSources ? 0.5 : 0,
                      duration: const Duration(milliseconds: 200),
                      child: const Icon(Icons.expand_more_rounded, size: 18, color: AppColors.forest),
                    ),
                  ],
                ),
              ),
            ),
            if (_showSources)
              for (final s in check.sources)
                Padding(
                  padding: const EdgeInsets.only(top: 6, right: 8),
                  child: Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Icon(s.agrees ? Icons.check_rounded : Icons.close_rounded, size: 16, color: s.agrees ? AppColors.forest : _amber),
                      const SizedBox(width: 8),
                      Expanded(
                        child: Text.rich(
                          TextSpan(children: [
                            TextSpan(text: '${sourceLabel(context, s.source)}  ', style: const TextStyle(fontWeight: FontWeight.w600, color: AppColors.ink)),
                            TextSpan(text: [s.name, if (s.size != null && !s.name.contains(s.size!)) s.size!].join(' · ')),
                          ]),
                          style: const TextStyle(fontSize: 12, color: AppColors.muted),
                        ),
                      ),
                    ],
                  ),
                ),
          ],
        ],
      ),
    );
  }

  String? _sentence(BuildContext context, CheckFinding f) {
    final l10n = context.l10n;
    final value = f.value ?? '';
    final suggestion = f.suggestion ?? '';

    return switch (f.code) {
      'barcode-invalid' => l10n.checkBarcodeInvalid,
      'barcode-store-only' => l10n.checkBarcodeStoreOnly,
      'barcode-duplicate' => l10n.checkBarcodeDuplicate(value),
      'unknown' => l10n.checkUnknown,
      'sources-disagree' => l10n.checkSourcesDisagree(value),
      'reference-doubtful' => l10n.checkReferenceDoubtful(value),
      'size-conflict' => l10n.checkSizeConflict(value),
      'name-mismatch' => l10n.checkNameMismatch(suggestion),
      'size-mismatch' => l10n.checkSizeMismatch(value, suggestion),
      'size-missing' => l10n.checkSizeMissing(suggestion),
      'brand-missing' => f.brandId != null ? l10n.checkBrandMissing(suggestion) : l10n.checkBrandHint(suggestion),
      'brand-mismatch' => l10n.checkBrandMismatch(suggestion, value),
      'picture-missing' => l10n.checkPictureMissing,
      _ => null,
    };
  }

  VoidCallback? _action(BuildContext context, CheckFinding f) {
    final suggestion = f.suggestion;
    if (suggestion == null || suggestion.isEmpty) return null;

    return switch (f.code) {
      'reference-doubtful' || 'name-mismatch' || 'size-mismatch' || 'size-missing' => () => widget.onUseName(suggestion),
      'brand-missing' || 'brand-mismatch' when f.brandId != null => () => widget.onUseBrand(f.brandId!),
      'picture-missing' => () => widget.onUsePicture(suggestion),
      _ => null,
    };
  }
}

class _FindingRow extends StatelessWidget {
  const _FindingRow({required this.finding, required this.text, required this.action, required this.pictureBusy});

  final CheckFinding finding;
  final String text;
  final VoidCallback? action;
  final bool pictureBusy;

  @override
  Widget build(BuildContext context) {
    final picture = finding.code == 'picture-missing' ? finding.suggestion : null;
    final (IconData icon, Color color) = switch (finding.severity) {
      'error' => (Icons.error_outline_rounded, _red),
      'warn' => (Icons.warning_amber_rounded, _amber),
      _ => (Icons.info_outline_rounded, AppColors.muted),
    };

    return Padding(
      padding: const EdgeInsets.only(top: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.center,
        children: [
          if (picture != null)
            ClipRRect(
              borderRadius: BorderRadius.circular(8),
              child: SizedBox(width: 40, height: 40, child: ProductImage(url: picture)),
            )
          else
            Icon(icon, size: 18, color: color),
          const SizedBox(width: 10),
          Expanded(child: Text(text, style: const TextStyle(fontSize: 13, color: AppColors.ink))),
          if (action != null)
            picture != null && pictureBusy
                ? const Padding(padding: EdgeInsets.all(12), child: SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2)))
                : TextButton(onPressed: action, child: Text(context.l10n.useThis, style: const TextStyle(fontWeight: FontWeight.w700))),
          if (action == null) const SizedBox(width: 8),
        ],
      ),
    );
  }
}
