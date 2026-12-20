import 'dart:js_interop';

import 'package:web/web.dart' as web;

// Sound in the browser, the iPhone home-screen app above all. iOS only lets a page play sound
// after a tap, and only through media elements that were started inside one - so on the first
// tap every order sound gets its own <audio> element, started and paused at once (silent), and
// from then on any of them can be played by code. Web Audio's decoder rejects the MP3s this app
// ships, so the elements are the whole mechanism, not a fallback.

final _elements = <String, web.HTMLAudioElement>{};
bool _unlocked = false;

web.HTMLAudioElement _element(String url) => _elements[url] ??= (web.HTMLAudioElement()
  ..src = url
  ..preload = 'auto');

/// Called on the first tap anywhere with every sound's URL: starts and pauses each one inside the
/// gesture, which is what makes later programmatic plays allowed.
Future<void> unlockWebAudio(List<String> urls) async {
  if (_unlocked) return;
  _unlocked = true;
  for (final url in urls) {
    final element = _element(url);
    try {
      // play() then pause() in the same tick: nothing audible, but the element is now allowed.
      final started = element.play();
      element.pause();
      element.currentTime = 0;
      await started.toDart;
    } catch (_) {
      // A pause right after play rejects the promise (AbortError) - that is expected and fine.
    }
  }
}

/// Silences whatever is playing: a preview left behind, or one replaced by the next.
void stopWebSounds() {
  for (final element in _elements.values) {
    element.pause();
    element.currentTime = 0;
  }
}

Future<bool> playWebSound(String url) async {
  try {
    // One sound at a time: a preview or a new order replaces whatever was still ringing.
    stopWebSounds();
    final element = _element(url);
    element.muted = false;
    element.volume = 1;
    element.currentTime = 0;
    await element.play().toDart;
    return true;
  } catch (_) {
    return false;
  }
}
