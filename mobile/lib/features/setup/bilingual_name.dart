import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api_exception.dart';
import '../../core/l10n.dart';
import '../../core/theme.dart';
import '../../state/providers.dart';
import '../shop_widgets.dart';

class BilingualNameFields extends ConsumerStatefulWidget {
  const BilingualNameFields({
    super.key,
    required this.english,
    required this.bangla,
    this.englishLabel,
    this.banglaLabel,
    this.banglaRequired = true,
    this.onEnglishChanged,
    this.autofocus = false,
    this.suggestNow = false,
    this.englishFocusNode,
    this.banglaFocusNode,
  });

  final TextEditingController english;
  final TextEditingController bangla;
  final String? englishLabel;
  final String? banglaLabel;
  final bool banglaRequired;
  final ValueChanged<String>? onEnglishChanged;
  final bool autofocus;
  final FocusNode? englishFocusNode;
  final FocusNode? banglaFocusNode;

  /// The English name arrived filled in (a scan draft): suggest the Bangla one straight away.
  final bool suggestNow;

  @override
  ConsumerState<BilingualNameFields> createState() => _BilingualNameFieldsState();
}

class _BilingualNameFieldsState extends ConsumerState<BilingualNameFields> {
  Timer? _debounce;
  bool _suggestedEn = false;
  bool _suggestedBn = false;
  bool _busy = false;

  @override
  void initState() {
    super.initState();
    if (widget.suggestNow && widget.english.text.trim().isNotEmpty && widget.bangla.text.trim().isEmpty) {
      _schedule('en');
    }
  }

  @override
  void dispose() {
    _debounce?.cancel();
    super.dispose();
  }

  void _schedule(String from) {
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 700), () => _suggest(from));
  }

  Future<void> _suggest(String from) async {
    final source = (from == 'en' ? widget.english : widget.bangla).text.trim();
    final target = from == 'en' ? widget.bangla : widget.english;
    final targetWasSuggested = from == 'en' ? _suggestedBn : _suggestedEn;
    if (source.isEmpty || (target.text.trim().isNotEmpty && !targetWasSuggested)) return;

    setState(() => _busy = true);
    try {
      final suggestion = await ref.read(adminServiceProvider).suggestName(source, to: from == 'en' ? 'bn' : 'en');
      if (!mounted || suggestion == null) return;
      if (target.text.trim().isEmpty || (from == 'en' ? _suggestedBn : _suggestedEn)) {
        setState(() {
          target.text = suggestion;
          if (from == 'en') {
            _suggestedBn = true;
          } else {
            _suggestedEn = true;
          }
        });
      }
    } on ApiException {
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final busyIcon = _busy ? const Padding(padding: EdgeInsets.all(12), child: SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))) : null;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        TextFormField(
          controller: widget.english,
          focusNode: widget.englishFocusNode,
          autofocus: widget.autofocus,
          textCapitalization: TextCapitalization.words,
          textInputAction: TextInputAction.next,
          decoration: InputDecoration(
            label: requiredLabel(widget.englishLabel ?? l10n.nameEnglish),
            helperText: _suggestedEn ? l10n.suggestedName : null,
            helperStyle: const TextStyle(color: AppColors.forest),
            suffixIcon: busyIcon,
          ),
          validator: (v) => (v == null || v.trim().isEmpty) ? l10n.requiredField : null,
          onChanged: (v) {
            _suggestedEn = false;
            widget.onEnglishChanged?.call(v);
            _schedule('en');
          },
        ),
        const SizedBox(height: 12),
        TextFormField(
          controller: widget.bangla,
          focusNode: widget.banglaFocusNode,
          textInputAction: TextInputAction.next,
          decoration: InputDecoration(
            label: widget.banglaRequired ? requiredLabel(widget.banglaLabel ?? l10n.nameBangla) : Text(widget.banglaLabel ?? l10n.nameBangla),
            helperText: _suggestedBn ? l10n.suggestedName : null,
            helperStyle: const TextStyle(color: AppColors.forest),
            suffixIcon: busyIcon,
          ),
          validator: widget.banglaRequired ? (v) => (v == null || v.trim().isEmpty) ? l10n.requiredField : null : null,
          onChanged: (_) {
            _suggestedBn = false;
            _schedule('bn');
          },
        ),
      ],
    );
  }
}
