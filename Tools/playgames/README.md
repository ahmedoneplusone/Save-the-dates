# Google Play Games plugin for Unity (for the cloud save on Android)

`GooglePlayGamesPlugin-2.3.0.unitypackage`, Google's official plugin (github.com/playgameservices/play-games-plugin-for-unity,
current-build, 5 October 2026). Not imported yet, on purpose:

- Until the game has a Play Console entry with Play Games Services, there is no app id to give it, so it can do nothing.
- Imported but not set up, it shows a "Google Play Games not configured!" dialog after every Android build, which would
  stop the automated exports.

When the Play Console account exists:
1. Play Console: create the game, add Play Games Services, add the OAuth credentials for the upload key and for Play
   App Signing, switch Saved Games on (Configuration > Edit properties), and add testers.
2. Before importing, turn on Player Settings > Publishing > Custom Main Gradle Template and set the External Dependency
   Manager to patch mainTemplate.gradle, so the Android libraries are fetched by the cloud build, not on this PC.
3. Import this package, run Window > Google Play Games > Setup > Android Setup with the resources from the Play Console.
4. Add ALHAQ_PGS to the Android scripting defines: that builds Assets/_Game/Scripts/PlayGames (PlayGamesStore).
