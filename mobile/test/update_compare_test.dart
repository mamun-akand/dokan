import 'package:ecommerce_saas/services/update_service.dart';
import 'package:flutter_test/flutter_test.dart';

AppUpdate feed(String version, int build) =>
    AppUpdate(version: version, build: build, minBuild: 4, notes: '', arm64Url: 'a', arm32Url: 'b');

void main() {
  test('split-per-abi version codes read as the plain build', () {
    expect(plainBuildOf(2009), 9);
    expect(plainBuildOf(1009), 9);
    expect(plainBuildOf(9), 9);
  });

  test('a new-style feed (2000 + build) is newer than an installed arm64 or arm32 build', () {
    final next = feed('1.3.6', 2010);
    expect(next.isNewerThan(InstalledApp(version: '1.3.5', build: plainBuildOf(2009))), isTrue);
    expect(next.isNewerThan(InstalledApp(version: '1.3.5', build: plainBuildOf(1009))), isTrue);
  });

  test('the same release is not offered again', () {
    expect(feed('1.3.6', 2010).isNewerThan(const InstalledApp(version: '1.3.6', build: 10)), isFalse);
  });

  test('a newer version name wins even when build numbers disagree', () {
    expect(feed('1.3.6', 9).isNewerThan(const InstalledApp(version: '1.3.5', build: 9)), isTrue);
    expect(compareVersions('1.3.10', '1.3.9'), 1);
    expect(compareVersions('1.3.5', '1.3.5+9'), 0);
  });
}
