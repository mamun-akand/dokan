import 'dart:math' as math;

import 'package:flutter/widgets.dart';

const wideBreakpoint = 900.0;
const pageWidth = 1200.0;
const readingWidth = 760.0;

bool isWide(BuildContext context) => MediaQuery.sizeOf(context).width >= wideBreakpoint;

class ReadingColumn extends StatelessWidget {
  const ReadingColumn({super.key, required this.child, this.maxWidth = readingWidth});

  final Widget child;
  final double maxWidth;

  @override
  Widget build(BuildContext context) => LayoutBuilder(
    builder: (context, constraints) => Align(
      alignment: Alignment.topCenter,
      heightFactor: 1,
      child: SizedBox(width: math.min(maxWidth, constraints.maxWidth), child: child),
    ),
  );
}
