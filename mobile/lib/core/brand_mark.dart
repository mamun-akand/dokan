import 'package:flutter/material.dart';

import 'theme.dart';

/// The shop's trolley on the app's green, ringed in lime - no দোকান lettering, the shop's name is beside it.
/// Built by tools/brand/generate-icons.js; edit the source in docs/brand, never the PNG.
class BrandMark extends StatelessWidget {
  const BrandMark({super.key, this.size = 40});

  final double size;

  @override
  Widget build(BuildContext context) => Container(
    width: size,
    height: size,
    // A lime rim, the colour of the branch pin beside it: sets the tile apart from the green header.
    decoration: BoxDecoration(
      borderRadius: BorderRadius.circular(size * 0.26),
      border: Border.all(color: AppColors.lime, width: 1.5),
      boxShadow: [BoxShadow(color: Colors.black.withValues(alpha: 0.18), blurRadius: 8, offset: const Offset(0, 3))],
    ),
    child: ClipRRect(
      borderRadius: BorderRadius.circular(size * 0.26),
      child: Image.asset('assets/brand/dokan-logo.png', width: size, height: size, fit: BoxFit.cover, filterQuality: FilterQuality.medium),
    ),
  );
}
