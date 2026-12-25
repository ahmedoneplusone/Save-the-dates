# Cloud builds (APK and IPA)

The PC only exports the projects, which is light work. GitHub-hosted machines do the compiling: that is the heavy,
memory-hungry part (thousands of C++ files from IL2CPP, then Gradle or Xcode). Both workflows run only when started
by hand, so nothing builds on a push.

| Step | Android APK | iOS IPA |
| --- | --- | --- |
| 1. Export on the PC | **Alhaq → Build → Android Gradle project (build in the cloud)** → `Builds/Android/Gradle` (about 2 minutes) | **Alhaq → Build → iOS Xcode project** → `Builds/iOS/Xcode` (about 1 minute) |
| 2. Send it to GitHub | `powershell -File Tools/cloud/transport.ps1 -Kind android -Build N` → branch `android-gradle-N` | `powershell -File Tools/cloud/transport.ps1 -Kind ios -Build N` → branch `ios-xcode-N` |
| 3. Build in the cloud | Actions → **Android APK (manual)** → Run workflow, build N. A Windows machine, because Unity's export carries the Windows build of its IL2CPP compiler. Result: branch `android-apk-N` | Actions → **iOS IPA (unsigned, manual)** → Run workflow, build N. A Mac. Result: `SaveTheDates.ipa` on the pre-release `ios-build-N` |
| 4. Finish | `powershell -File Tools/cloud/sign_apk.ps1 -Build N` re-signs the APK with the upload key → `Builds/Android/SaveTheDates-<version>-N.apk` (and the branch `android-apk-N-signed`) | Install with Sideloadly and your Apple ID |

Use the build number as N (the build number in **Alhaq → Apply Project Settings**; 1.3.0 is at build 8). The transport
branches can be deleted once a build is done.

**Why the APK is signed on the PC.** The cloud signs the APK with a throwaway debug key. `sign_apk.ps1` replaces that
signature with the Google Play upload key from `Tools/_signing`, so the key and its password never leave this PC,
and the APK installs over earlier ones (Android only updates an app signed with the same key).

**Costs.** The private repository gets about 2,000 free Actions minutes a month. Windows minutes count double and
macOS minutes ten times, so one Android build costs roughly 60-120 of them and one iOS build 30-400, depending on
how long the compile takes.
