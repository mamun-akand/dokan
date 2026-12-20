import 'package:audioplayers/audioplayers.dart';
import 'package:flutter/foundation.dart';

import 'l10n.dart';
import 'web_audio_stub.dart' if (dart.library.js_interop) 'web_audio_web.dart';

const orderSounds = ['alarm', 'chime', 'doorbell', 'register', 'voice_en', 'voice_bn'];

const orderSoundOff = 'off';

// Played on the phone's ALARM stream, not the notification stream: a shop counter is loud, and the
// notification volume is often turned down without anyone noticing. Same attributes as the Android
// channels in MainActivity, so the foreground and the background ring alike.
final _player = AudioPlayer()
  ..setReleaseMode(ReleaseMode.stop)
  ..setAudioContext(
    AudioContext(
      android: const AudioContextAndroid(
        isSpeakerphoneOn: true,
        stayAwake: false,
        contentType: AndroidContentType.sonification,
        usageType: AndroidUsageType.alarm,
        audioFocus: AndroidAudioFocus.gainTransient,
      ),
      iOS: AudioContextIOS(category: AVAudioSessionCategory.playback, options: const {}),
    ),
  )
  ..setVolume(1);

/// Browsers (iPhone Safari above all) only play sound after the person has tapped something.
/// Called on every tap; the first one is the one that matters.
String _webUrl(String name) => Uri.base.resolve('assets/assets/sounds/$name.mp3').toString();

Future<void> unlockAudio() async {
  if (kIsWeb) await unlockWebAudio([for (final name in orderSounds) _webUrl(name)]);
}

Future<void> playOrderSound(String name) async {
  if (!orderSounds.contains(name)) {
    // "Off": nothing to play, and nothing left playing either.
    await stopOrderSound();
    return;
  }
  if (kIsWeb) {
    await playWebSound(_webUrl(name));
    return;
  }
  try {
    await _player.stop();
    await _player.play(AssetSource('sounds/$name.mp3'), volume: 1);
  } catch (_) {}
}

/// Stops a sound straight away: picking "off" or another sound, or leaving the page it played on.
Future<void> stopOrderSound() async {
  if (kIsWeb) {
    stopWebSounds();
    return;
  }
  try {
    await _player.stop();
  } catch (_) {}
}

String orderSoundLabel(AppLocalizations l10n, String name) => switch (name) {
  'alarm' => l10n.soundAlarm,
  'chime' => l10n.soundChime,
  'doorbell' => l10n.soundDoorbell,
  'register' => l10n.soundRegister,
  'voice_en' => l10n.soundVoiceEn,
  'voice_bn' => l10n.soundVoiceBn,
  _ => l10n.soundOff,
};
