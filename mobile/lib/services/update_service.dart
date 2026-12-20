import 'dart:convert';
import 'dart:io';

import 'package:device_info_plus/device_info_plus.dart';
import 'package:dio/dio.dart';
import 'package:open_filex/open_filex.dart';
import 'package:package_info_plus/package_info_plus.dart';
import 'package:path_provider/path_provider.dart';

/// The public "store": every release puts a latest.json next to the APKs, and this URL always
/// redirects to the newest one.
const latestReleaseUrl = 'https://github.com/mamun-akand/dokan-releases/releases/latest/download/latest.json';

class AppUpdate {
  const AppUpdate({
    required this.version,
    required this.build,
    required this.minBuild,
    required this.notes,
    required this.arm64Url,
    required this.arm32Url,
  });

  factory AppUpdate.fromJson(Map<String, dynamic> json) {
    final apk = (json['apk'] as Map<String, dynamic>?) ?? const {};
    return AppUpdate(
      version: json['version'] as String? ?? '',
      build: (json['build'] as num?)?.toInt() ?? 0,
      minBuild: (json['minBuild'] as num?)?.toInt() ?? 0,
      notes: (json['notes'] as String? ?? '').trim(),
      arm64Url: apk['arm64'] as String? ?? '',
      arm32Url: apk['arm32'] as String? ?? '',
    );
  }

  final String version;

  /// As published: 2000 + the build, so apps up to 1.3.5 (which compare it with their raw
  /// versionCode) see it. Compare [plainBuild].
  final int build;
  final int minBuild;
  final String notes;

  int get plainBuild => plainBuildOf(build);

  /// Newer than what is installed, by build number or, as a backstop, by the version itself.
  bool isNewerThan(InstalledApp installed) =>
      plainBuild > installed.build || compareVersions(version, installed.version) > 0;
  final String arm64Url;
  final String arm32Url;
}

/// --split-per-abi installs each APK as versionCode abi*1000+build (arm64 2009, arm32 1009), and
/// that is what the phone reports - the build is the part under 1000.
int plainBuildOf(int versionCode) => versionCode % 1000;

/// "1.3.10" > "1.3.9"; -1, 0 or 1.
int compareVersions(String a, String b) {
  List<int> parts(String v) => [for (final p in v.split('+').first.split('.')) int.tryParse(p.trim()) ?? 0];
  final x = parts(a), y = parts(b);
  for (var i = 0; i < 3; i++) {
    final l = i < x.length ? x[i] : 0, r = i < y.length ? y[i] : 0;
    if (l != r) return l > r ? 1 : -1;
  }
  return 0;
}

class InstalledApp {
  const InstalledApp({required this.version, required this.build});

  final String version;
  final int build;
}

class UpdateService {
  UpdateService()
    : _dio = Dio(
        BaseOptions(
          connectTimeout: const Duration(seconds: 12),
          receiveTimeout: const Duration(minutes: 3),
          followRedirects: true,
          maxRedirects: 6,
        ),
      );

  final Dio _dio;

  Future<InstalledApp> installed() async {
    final info = await PackageInfo.fromPlatform();
    return InstalledApp(version: info.version, build: plainBuildOf(int.tryParse(info.buildNumber) ?? 0));
  }

  Future<AppUpdate> latest() async {
    // Served as octet-stream from the release CDN, so decode by hand.
    final response = await _dio.get<String>(
      latestReleaseUrl,
      // A quick look, not the 3-minute APK allowance - a hung check would leave the More row spinning.
      options: Options(responseType: ResponseType.plain, receiveTimeout: const Duration(seconds: 20), headers: const {'Cache-Control': 'no-cache'}),
    );
    return AppUpdate.fromJson(jsonDecode(response.data ?? '{}') as Map<String, dynamic>);
  }

  /// Downloads the APK for this phone's CPU into the cache folder and returns its path.
  Future<String> download(AppUpdate update, {required void Function(double fraction) onProgress}) async {
    final abis = (await DeviceInfoPlugin().androidInfo).supportedAbis;
    final url = abis.contains('arm64-v8a') || update.arm32Url.isEmpty ? update.arm64Url : update.arm32Url;

    final dir = await getTemporaryDirectory();
    final path = '${dir.path}${Platform.pathSeparator}Dokan-${update.version}.apk';

    await _dio.download(
      url,
      path,
      deleteOnError: true,
      onReceiveProgress: (received, total) {
        if (total > 0) onProgress(received / total);
      },
    );
    return path;
  }

  /// Hands the APK to Android's installer. The user confirms there; the app stays open until they do.
  Future<bool> install(String path) async {
    final result = await OpenFilex.open(path, type: 'application/vnd.android.package-archive');
    return result.type == ResultType.done;
  }
}
