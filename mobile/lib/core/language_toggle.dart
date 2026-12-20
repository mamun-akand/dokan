import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import 'l10n.dart';
import 'theme.dart';

class LanguageToggle extends ConsumerWidget {
  const LanguageToggle({super.key, this.onDark = false, this.compact = false});

  final bool onDark;

  /// 26px tall with 12px text, to sit in a row of header chips.
  final bool compact;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    return TextButton.icon(
      onPressed: () => ref.read(localeProvider.notifier).toggle(),
      style: TextButton.styleFrom(
        foregroundColor: onDark ? Colors.white : AppColors.ink,
        backgroundColor: onDark
            ? Colors.white.withValues(alpha: 0.14)
            : AppColors.line.withValues(alpha: 0.7),
        padding: compact ? const EdgeInsets.symmetric(horizontal: 10) : const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
        minimumSize: Size(0, compact ? 26 : 36),
        fixedSize: compact ? const Size.fromHeight(26) : null,
        tapTargetSize: MaterialTapTargetSize.shrinkWrap,
        shape: const StadiumBorder(),
        visualDensity: VisualDensity.compact,
      ),
      icon: Icon(Icons.translate, size: compact ? 14 : 16),
      label: Text(
        context.l10n.switchToOtherLanguage,
        style: TextStyle(fontWeight: FontWeight.w600, fontSize: compact ? 12 : null),
      ),
    );
  }
}
