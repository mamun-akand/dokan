import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/l10n.dart';
import '../core/theme.dart';
import '../models/commerce.dart';
import '../state/providers.dart';
import 'bottom_bar.dart';

/// The shopper's bag, floating over the shop. It fills up as things go in, leans into a drag,
/// springs against the nearer edge when let go, and tucks itself half out of the way when it is
/// left alone, so it never sits on a product for long. A touch brings it straight back.
class CartBag extends ConsumerStatefulWidget {
  const CartBag({super.key, required this.area});

  /// The box it may move in. On a monitor the shop is a column narrower than the window, and the
  /// window would put the bag outside it, where it is clipped away.
  final Size area;

  static const size = 62.0;
  static const edgeGap = 12.0;

  /// The band it may be parked in: clear of the shop's header and of the bottom bar.
  static const topMargin = 120.0;
  static const bottomMargin = BottomBar.clearance + 8;

  /// How long it waits, untouched, before slipping half off the edge.
  static const restsAfter = Duration(seconds: 4);

  @override
  ConsumerState<CartBag> createState() => _CartBagState();
}

class _CartBagState extends ConsumerState<CartBag> with TickerProviderStateMixin {
  late bool _onLeft;
  late double _height;

  /// Where the finger has it, in screen pixels; null when it is parked.
  Offset? _drag;
  bool _held = false;
  bool _resting = false;
  bool _pressed = false;

  /// How far it leans: a drag to the right tips it right, like a bag being carried.
  double _tilt = 0;

  Timer? _rest;
  late final AnimationController _jig = AnimationController(vsync: this, duration: const Duration(milliseconds: 620));
  int _lastCount = 0;

  @override
  void initState() {
    super.initState();
    final tokens = ref.read(tokenStoreProvider);
    _onLeft = tokens.bagOnLeft;
    _height = tokens.bagHeight;
    _sleepLater();
  }

  @override
  void dispose() {
    _rest?.cancel();
    _jig.dispose();
    super.dispose();
  }

  void _sleepLater() {
    _rest?.cancel();
    _rest = Timer(CartBag.restsAfter, () {
      if (mounted && !_held) setState(() => _resting = true);
    });
  }

  void _wakeUp() {
    if (_resting) setState(() => _resting = false);
    _sleepLater();
  }

  ({double top, double bottom}) _band(Size screen) => (
        top: CartBag.topMargin,
        bottom: screen.height - CartBag.bottomMargin - CartBag.size,
      );

  void _pickUp(Offset at) {
    HapticFeedback.selectionClick();
    _rest?.cancel();
    setState(() {
      _resting = false;
      _held = true;
      _drag = at;
    });
  }

  void _moveTo(Offset at, Size screen, Offset delta) {
    final band = _band(screen);
    setState(() {
      _drag = Offset(
        at.dx.clamp(CartBag.edgeGap, screen.width - CartBag.size - CartBag.edgeGap),
        at.dy.clamp(band.top, band.bottom),
      );
      // Leans with the swipe and settles back once the finger stops moving.
      _tilt = (_tilt * 0.6 + (delta.dx / 90) * 0.4).clamp(-0.22, 0.22);
    });
  }

  void _letGo(Size screen, Velocity velocity) {
    final where = _drag;
    if (where == null) return;

    final band = _band(screen);
    final height = ((where.dy - band.top) / (band.bottom - band.top)).clamp(0.0, 1.0);

    // A flick decides the side by itself; a slow drop goes to whichever edge is nearer.
    final flick = velocity.pixelsPerSecond.dx;
    final onLeft = flick.abs() > 260 ? flick < 0 : where.dx + CartBag.size / 2 < screen.width / 2;

    HapticFeedback.lightImpact();
    setState(() {
      _drag = null;
      _held = false;
      _tilt = 0;
      _onLeft = onLeft;
      _height = height;
    });

    ref.read(tokenStoreProvider).saveBagSpot(onLeft: onLeft, height: height);
    _sleepLater();
  }

  Future<void> _open() async {
    HapticFeedback.mediumImpact();
    setState(() => _pressed = true);
    await Future<void>.delayed(const Duration(milliseconds: 110));
    if (!mounted) return;
    setState(() => _pressed = false);
    ref.read(homeTabProvider.notifier).go(HomeTab.cart);
  }

  @override
  Widget build(BuildContext context) {
    final cart = ref.watch(cartProvider).value ?? const Cart.empty();
    final count = cart.items.length;

    // Something new in the bag: it wakes up, jiggles, and shows the fresh number.
    if (count != _lastCount) {
      final grew = count > _lastCount;
      _lastCount = count;
      if (grew) {
        _jig.forward(from: 0);
        WidgetsBinding.instance.addPostFrameCallback((_) {
          if (mounted) _wakeUp();
        });
      }
    }

    final screen = widget.area;
    final band = _band(screen);
    final drag = _drag;

    // At rest it slides a third of itself past the edge, out of the shopper's way.
    final tuck = _resting && drag == null ? CartBag.size * 0.34 : 0.0;
    final parked = _onLeft ? CartBag.edgeGap - tuck : screen.width - CartBag.size - CartBag.edgeGap + tuck;

    final left = drag?.dx ?? parked;
    final top = drag?.dy ?? band.top + (band.bottom - band.top) * _height;

    return AnimatedPositioned(
      // Let go, it springs against the edge; tucking away is a quiet slide.
      duration: Duration(milliseconds: drag != null ? 0 : 520),
      curve: _resting ? Curves.easeOutCubic : Curves.elasticOut,
      left: left,
      top: top,
      child: GestureDetector(
        onTap: _open,
        onPanStart: (_) => _pickUp(Offset(left, top)),
        onPanUpdate: (details) => _moveTo((_drag ?? Offset(left, top)) + details.delta, screen, details.delta),
        onPanEnd: (details) => _letGo(screen, details.velocity),
        onPanCancel: () => setState(() {
          _drag = null;
          _held = false;
          _tilt = 0;
        }),
        // Solid even at rest: faded, the green over the page read as a washed-out blue.
        child: AnimatedRotation(
          turns: _tilt / (2 * math.pi),
          duration: const Duration(milliseconds: 120),
          child: AnimatedScale(
            scale: _pressed ? 0.9 : (_held ? 1.14 : 1),
            duration: const Duration(milliseconds: 140),
            curve: Curves.easeOutBack,
            child: _Bag(count: count, held: _held, jig: _jig, onLeft: _onLeft),
          ),
        ),
      ),
    );
  }
}

class _Bag extends StatelessWidget {
  const _Bag({required this.count, required this.held, required this.jig, required this.onLeft});

  final int count;
  final bool held;
  final Animation<double> jig;

  /// Which edge it is parked on. The count sits on the corner facing into the screen, so tucking
  /// half past the edge never hides it.
  final bool onLeft;

  /// The bag reads as full at a basket's worth of lines; past that it simply looks full.
  static const _fullAt = 8;

  @override
  Widget build(BuildContext context) {
    final fill = (count / _fullAt).clamp(0.0, 1.0);

    return AnimatedBuilder(
      animation: jig,
      builder: (context, child) {
        if (!jig.isAnimating) return child!;
        // Two quick wags that fade out: enough to catch the eye, over before it annoys.
        final wag = math.sin(jig.value * math.pi * 4) * (1 - jig.value) * 0.16;
        final swell = 1 + math.sin(jig.value * math.pi) * 0.16;
        return Transform.rotate(angle: wag, child: Transform.scale(scale: swell, child: child));
      },
      child: SizedBox(
        width: CartBag.size,
        height: CartBag.size,
        child: Stack(
          clipBehavior: Clip.none,
          children: [
            AnimatedContainer(
              duration: const Duration(milliseconds: 180),
              width: CartBag.size,
              height: CartBag.size,
              decoration: BoxDecoration(
                gradient: const LinearGradient(
                  begin: Alignment.topLeft,
                  end: Alignment.bottomRight,
                  colors: [AppColors.forestLight, AppColors.forestDeep],
                ),
                borderRadius: BorderRadius.circular(CartBag.size * 0.34),
                border: Border.all(color: Colors.white.withValues(alpha: 0.9), width: 2),
                boxShadow: [
                  BoxShadow(
                    color: AppColors.forest.withValues(alpha: held ? 0.45 : 0.3),
                    blurRadius: held ? 28 : 18,
                    offset: Offset(0, held ? 14 : 8),
                  ),
                ],
              ),
              child: Center(
                child: CustomPaint(size: const Size(34, 30), painter: _TrolleyPainter(fill: fill)),
              ),
            ),
            if (count > 0)
              Positioned(
                top: -6,
                right: onLeft ? -6 : null,
                left: onLeft ? null : -6,
                child: AnimatedSwitcher(
                  duration: const Duration(milliseconds: 260),
                  transitionBuilder: (child, a) => ScaleTransition(
                    scale: CurvedAnimation(parent: a, curve: Curves.easeOutBack),
                    child: child,
                  ),
                  child: Container(
                    key: ValueKey(count),
                    constraints: const BoxConstraints(minWidth: 25),
                    height: 25,
                    padding: const EdgeInsets.symmetric(horizontal: 6),
                    decoration: BoxDecoration(
                      color: AppColors.lime,
                      borderRadius: BorderRadius.circular(13),
                      border: Border.all(color: Colors.white, width: 2),
                      boxShadow: [BoxShadow(color: AppColors.forest.withValues(alpha: 0.25), blurRadius: 6, offset: const Offset(0, 2))],
                    ),
                    child: Center(
                      child: Text(
                        localizeDigits('$count', context.isBangla),
                        style: const TextStyle(color: AppColors.forest, fontSize: 12, fontWeight: FontWeight.w800, height: 1),
                      ),
                    ),
                  ),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

/// The trolley from the shop's logo, drawn rather than borrowed from an icon set so that it can fill up:
/// a white frame with its push-handle, the orange basket rising as lines are added (heaped over the rim
/// when full), and two orange wheels.
class _TrolleyPainter extends CustomPainter {
  const _TrolleyPainter({required this.fill});

  /// 0 is an empty trolley, 1 a full one.
  final double fill;

  /// The logo's trolley orange.
  static const orange = Color(0xFFF5A46A);

  @override
  void paint(Canvas canvas, Size size) {
    final w = size.width;
    final h = size.height;
    final frame = Paint()
      ..color = Colors.white
      ..style = PaintingStyle.stroke
      ..strokeWidth = w * 0.09
      ..strokeCap = StrokeCap.round
      ..strokeJoin = StrokeJoin.round;

    // The basket: wider at the top, as on the logo.
    final basket = Path()
      ..moveTo(w * 0.20, h * 0.26)
      ..lineTo(w * 0.96, h * 0.26)
      ..lineTo(w * 0.86, h * 0.62)
      ..lineTo(w * 0.32, h * 0.62)
      ..close();

    // Its contents: an empty trolley shows a thin orange floor, a full one is heaped over the rim.
    canvas.save();
    canvas.clipPath(basket);
    final level = h * 0.62 - (h * 0.36) * (0.14 + 0.86 * fill);
    final crest = fill >= 1 ? h * 0.05 : 0.0;
    final contents = Path()
      ..moveTo(0, level + crest)
      ..quadraticBezierTo(w * 0.45, level - crest, w, level + crest * 0.3)
      ..lineTo(w, h)
      ..lineTo(0, h)
      ..close();
    canvas.drawPath(contents, Paint()..color = orange);
    canvas.restore();

    canvas.drawPath(basket, frame);

    // The push-handle, and the frame down to the wheels.
    canvas.drawPath(
      Path()
        ..moveTo(0, h * 0.08)
        ..lineTo(w * 0.12, h * 0.08)
        ..lineTo(w * 0.32, h * 0.74)
        ..lineTo(w * 0.88, h * 0.74),
      frame,
    );

    final wheel = Paint()..color = orange;
    final rim = Paint()
      ..color = Colors.white
      ..style = PaintingStyle.stroke
      ..strokeWidth = w * 0.05;
    for (final x in [w * 0.40, w * 0.80]) {
      canvas.drawCircle(Offset(x, h * 0.89), w * 0.085, wheel);
      canvas.drawCircle(Offset(x, h * 0.89), w * 0.085, rim);
    }
  }

  @override
  bool shouldRepaint(_TrolleyPainter old) => old.fill != fill;
}
