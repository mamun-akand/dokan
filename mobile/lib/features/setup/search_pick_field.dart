import 'package:flutter/material.dart';

import '../../core/l10n.dart';
import '../../core/theme.dart';
import '../shop_widgets.dart';

/// One choice in a [SearchPickField]: shown in the reader's language, found by either.
class PickOption<T> {
  const PickOption({required this.value, required this.english, this.bangla, this.extra = ''});

  final T value;
  final String english;
  final String? bangla;

  /// More text to search by (a unit's long name, say), never shown.
  final String extra;

  String label(BuildContext context) => context.pick(english, bangla);

  /// Every word typed must be found somewhere in the English, the Bengali or the extra text.
  bool matches(String query) {
    final haystack = '$english ${bangla ?? ''} $extra'.toLowerCase();
    return query.toLowerCase().split(RegExp(r'\s+')).where((w) => w.isNotEmpty).every(haystack.contains);
  }
}

/// A form field that looks like a dropdown but opens a list you can search - for long lists
/// (brands, units, categories) where scrolling to the right one takes too long.
class SearchPickField<T> extends StatelessWidget {
  const SearchPickField({
    super.key,
    required this.label,
    required this.title,
    required this.options,
    required this.value,
    required this.onChanged,
    this.none,
  });

  /// The field's label (may carry the "required" star).
  final Widget label;

  /// The sheet's heading.
  final String title;
  final List<PickOption<T>> options;
  final T? value;
  final ValueChanged<T> onChanged;

  /// An empty choice at the top ("No brand"); null when a choice is required.
  final PickOption<T>? none;

  @override
  Widget build(BuildContext context) {
    final all = [?none, ...options];
    final selected = all.where((o) => o.value == value).firstOrNull;

    return InkWell(
      borderRadius: BorderRadius.circular(12),
      onTap: () async {
        final picked = await showModalBottomSheet<PickOption<T>>(
          context: context,
          isScrollControlled: true,
          showDragHandle: true,
          builder: (_) => _PickSheet<T>(title: title, options: all, selected: value),
        );
        if (picked != null) onChanged(picked.value);
      },
      child: InputDecorator(
        decoration: InputDecoration(label: label, suffixIcon: const Icon(Icons.arrow_drop_down)),
        isEmpty: selected == null,
        child: selected == null ? null : Text(selected.label(context), maxLines: 1, overflow: TextOverflow.ellipsis),
      ),
    );
  }
}

class _PickSheet<T> extends StatefulWidget {
  const _PickSheet({required this.title, required this.options, required this.selected});

  final String title;
  final List<PickOption<T>> options;
  final T? selected;

  @override
  State<_PickSheet<T>> createState() => _PickSheetState<T>();
}

class _PickSheetState<T> extends State<_PickSheet<T>> {
  String _query = '';

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final shown = _query.trim().isEmpty ? widget.options : widget.options.where((o) => o.matches(_query)).toList();
    final keyboard = MediaQuery.viewInsetsOf(context).bottom;

    return Padding(
      padding: EdgeInsets.only(bottom: keyboard),
      child: SizedBox(
        height: MediaQuery.sizeOf(context).height * 0.8,
        child: Column(
          children: [
            SheetHeader(title: widget.title),
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 0, 16, 8),
              child: TextField(
                autofocus: true,
                onChanged: (v) => setState(() => _query = v),
                textInputAction: TextInputAction.search,
                decoration: InputDecoration(
                  hintText: l10n.typeToSearch,
                  prefixIcon: const Icon(Icons.search),
                  isDense: true,
                ),
              ),
            ),
            Expanded(
              child: shown.isEmpty
                  ? Center(child: Text(l10n.nothingMatches, style: const TextStyle(color: AppColors.muted)))
                  : ListView.builder(
                      itemCount: shown.length,
                      itemBuilder: (context, i) {
                        final o = shown[i];
                        final chosen = o.value == widget.selected;
                        final other = context.isBangla ? o.english : o.bangla;
                        return ListTile(
                          dense: true,
                          title: Text(o.label(context), style: TextStyle(fontWeight: chosen ? FontWeight.w700 : FontWeight.w500)),
                          subtitle: other == null || other.isEmpty || other == o.label(context) ? null : Text(other),
                          trailing: chosen ? const Icon(Icons.check_circle, color: AppColors.forest) : null,
                          onTap: () => Navigator.of(context).pop(o),
                        );
                      },
                    ),
            ),
          ],
        ),
      ),
    );
  }
}
