import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:mobile_scanner/mobile_scanner.dart';

import '../../core/barcode_check.dart';
import '../../core/l10n.dart';
import '../../core/theme.dart';

class ScanScreen extends StatefulWidget {
  const ScanScreen({super.key});

  /// The code exactly as printed under the bars (a 12-digit UPC stays 12 digits), or null if cancelled.
  static Future<String?> scan(BuildContext context) =>
      Navigator.of(context).push<String>(MaterialPageRoute(fullscreenDialog: true, builder: (_) => const ScanScreen()));

  @override
  State<ScanScreen> createState() => _ScanScreenState();
}

class _ScanScreenState extends State<ScanScreen> {
  /// Product barcodes, plus Code 128 for the shop's own labels. No QR codes (not a product number) and
  /// no Code 39 (no check digit, and a blurred EAN can pass for one).
  /// Every frame is looked at (not "no duplicates"): a code is accepted only after repeated matching reads.
  final _controller = MobileScannerController(
    detectionSpeed: DetectionSpeed.normal,
    detectionTimeoutMs: 120,
    formats: const [BarcodeFormat.ean13, BarcodeFormat.ean8, BarcodeFormat.upcA, BarcodeFormat.upcE, BarcodeFormat.code128],
  );
  final _stable = StableScan();
  bool _done = false;
  bool _holding = false;

  /// The box on screen; only codes inside it count, so a QR or label elsewhere on the pack is ignored.
  static const _boxWidth = 300.0;
  static const _boxHeight = 180.0;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  static ScanCandidate? _candidate(Barcode barcode) {
    final value = barcode.rawValue;
    if (value == null) return null;
    return switch (barcode.format) {
      BarcodeFormat.ean13 || BarcodeFormat.ean8 || BarcodeFormat.upcA => ScanCandidate(value, CodeKind.product),
      BarcodeFormat.upcE => ScanCandidate(value, CodeKind.product, upcE: true),
      _ => ScanCandidate(value, CodeKind.other),
    };
  }

  void _onDetect(BarcodeCapture capture) {
    if (_done) return;
    final frame = [for (final b in capture.barcodes) ?_candidate(b)];
    final accepted = _stable.feed(frame);
    if (accepted == null) {
      final holding = _stable.seen > 0;
      if (holding != _holding && mounted) setState(() => _holding = holding);
      return;
    }
    _done = true;
    HapticFeedback.mediumImpact();
    Navigator.of(context).pop(accepted);
  }

  /// A worn label, or a browser without a camera: the number under the bars, typed.
  /// A product-length number whose check digit is wrong is almost always a typo, so it asks once more.
  Future<void> _type() async {
    final input = TextEditingController();
    final l10n = context.l10n;
    String? warned;
    final typed = await showDialog<String>(
      context: context,
      builder: (context) => StatefulBuilder(
        builder: (context, setDialog) {
          void submit() {
            final value = input.text.trim();
            if (value.isEmpty) return;
            final looksLikeProduct = RegExp(r'^\d{8}$|^\d{12,13}$').hasMatch(value);
            if (looksLikeProduct && !hasValidCheckDigit(value) && warned != value) {
              setDialog(() => warned = value);
              return;
            }
            Navigator.of(context).pop(value);
          }

          return AlertDialog(
            title: Text(l10n.typeTheNumber),
            content: TextField(
              controller: input,
              autofocus: true,
              keyboardType: TextInputType.number,
              decoration: InputDecoration(labelText: l10n.barcode, errorText: warned == null ? null : l10n.checkTheNumber, errorMaxLines: 4),
              onChanged: (_) {
                if (warned != null) setDialog(() => warned = null);
              },
              onSubmitted: (_) => submit(),
            ),
            actions: [
              TextButton(onPressed: () => Navigator.of(context).pop(), child: Text(l10n.cancel)),
              FilledButton(onPressed: submit, child: Text(l10n.scanBarcode)),
            ],
          );
        },
      ),
    );
    input.dispose();
    if (!mounted || typed == null || typed.trim().isEmpty || _done) return;
    _done = true;
    Navigator.of(context).pop(typed.trim());
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;

    return Scaffold(
      backgroundColor: Colors.black,
      appBar: AppBar(
        backgroundColor: Colors.black,
        foregroundColor: Colors.white,
        title: Text(l10n.scanBarcode),
        actions: [
          IconButton(onPressed: () => _controller.toggleTorch(), icon: const Icon(Icons.flashlight_on_outlined)),
        ],
      ),
      body: LayoutBuilder(
        builder: (context, constraints) {
          final box = Rect.fromCenter(
            center: constraints.biggest.center(Offset.zero),
            width: _boxWidth,
            height: _boxHeight,
          );

          return Stack(
            fit: StackFit.expand,
            children: [
              MobileScanner(
                controller: _controller,
                onDetect: _onDetect,
                // The browser scanner cannot report where a code is, so the window applies on phones only.
                scanWindow: kIsWeb ? null : box,
                errorBuilder: (context, error) => Center(
                  child: Padding(
                    padding: const EdgeInsets.all(24),
                    child: Text(error.errorDetails?.message ?? l10n.errorGeneric, style: const TextStyle(color: Colors.white), textAlign: TextAlign.center),
                  ),
                ),
              ),
              // Everything outside the box is dimmed: that is where codes are ignored.
              IgnorePointer(
                child: CustomPaint(painter: _Dimmer(box)),
              ),
              Positioned.fromRect(
                rect: box,
                child: IgnorePointer(
                  child: AnimatedContainer(
                    duration: const Duration(milliseconds: 150),
                    decoration: BoxDecoration(
                      border: Border.all(color: _holding ? Colors.white : AppColors.lime, width: _holding ? 4 : 3),
                      borderRadius: BorderRadius.circular(16),
                    ),
                  ),
                ),
              ),
              Positioned(
                left: 0,
                right: 0,
                top: box.bottom + 16,
                child: Text(
                  _holding ? l10n.scanHolding : l10n.scanInBox,
                  textAlign: TextAlign.center,
                  style: const TextStyle(color: Colors.white, fontSize: 14, fontWeight: FontWeight.w600),
                ),
              ),
              Positioned(
                left: 0,
                right: 0,
                bottom: 40,
                child: Center(
                  child: OutlinedButton.icon(
                    onPressed: _type,
                    icon: const Icon(Icons.keyboard_outlined),
                    label: Text(l10n.typeTheNumber),
                    style: OutlinedButton.styleFrom(foregroundColor: Colors.white, side: const BorderSide(color: Colors.white54)),
                  ),
                ),
              ),
            ],
          );
        },
      ),
    );
  }
}

/// Darkens the camera view around the scan box.
class _Dimmer extends CustomPainter {
  _Dimmer(this.box);

  final Rect box;

  @override
  void paint(Canvas canvas, Size size) {
    final outside = Path()
      ..addRect(Offset.zero & size)
      ..addRRect(RRect.fromRectAndRadius(box, const Radius.circular(16)))
      ..fillType = PathFillType.evenOdd;
    canvas.drawPath(outside, Paint()..color = Colors.black.withValues(alpha: 0.45));
  }

  @override
  bool shouldRepaint(_Dimmer old) => old.box != box;
}
