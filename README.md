# الحق التمر (Save the dates)

A free Piffle-style ball game for Saudi and Gulf players, built in Unity 6.6 (URP 2D). A street teen from the حارة
kicks his way through five Saudi regions of 25 levels (الأحساء، القصيم، العلا، نجد، واحة الأحساء), with a map, a look shop,
a daily gift and challenge, a weekly challenge and achievements. The first town is free, with an ad on the map after a level; one
purchase opens the full game without ads.

## Play it in the Editor

1. Open the project in Unity 6.6.
2. Open `Assets/_Game/Scenes/Main.unity` (or choose **Alhaq → Build Main Scene** to rebuild it).
3. Set the Game view to a portrait phone size (1170 × 2532 or any 9:19.5 size) and press **Play**.
   - Title → العب. A new player goes straight into level 1; after that you land on the map.
   - In a level: touch anywhere and drag down to aim, like pulling back a نبّاطة (the kick goes the opposite way;
     a short drag or a push upwards cancels), then release to kick. The kid kicks from where the first ball landed.
     While the balls fly, tap the board or تسريع for ×2; it switches itself off when they are back, so every kick
     starts at normal speed. رجّع الكور appears after 8 seconds in the air.
   - **Escape** works like the Android back button.
4. **Alhaq → Apply Project Settings** sets portrait only, IL2CPP ARM64, target API 36, the app icon (Android adaptive
   layers included), no Unity splash, the bundle id `com.alhaq.savethedates` and version 1.2.0 (Android code 6,
   iOS build 6). Phones show the name **«الحق التمر»** under the icon: Unity's product name stays the file-safe
   "Save the Dates" (a non-ASCII Xcode `PRODUCT_NAME` breaks App Store uploads with ITMS-90035), and the Arabic name
   is written into Android's `app_name` after Gradle generation (`Editor/AppName.cs`) and into iOS's
   `CFBundleDisplayName` (`Editor/IosPostBuild.cs`).

## What is in the game

| Part | Where |
| --- | --- |
| Title, map (125 trays in five regions, star basket, تحدي اليوم, المتجر / الخريطة / الهدية), level card (goal, best, ball slot, 3 boosts), in-play bars, pause, win and lose cards with the one save, settings, star chest, daily gift, shop (looks with a try-on mirror, items and boosts) | `Scripts/Game/UI/Screens` |
| The level in play: concept backdrop, fronds that follow the rows, concept date blocks with Eastern Arabic numbers, the dress-up kid (kicks from where the first ball landed, runs under falling dates with his thobe held up as a pouch, «+N» back at the ball), the goat's five moods and her neck-stretching bite when the dates reach her, harvest-day farmers and nets, فزعة, items, combos with the kid's voice lines, the last-kick line, the تسريع ×2 for the kick in the air, the red danger glow | `Scripts/Game/Play`, `BoardView.cs`, `BallsView.cs` |
| Regions (1.2): 25 levels each, in order الأحساء (palm farms and canals), القصيم (the dates market), العلا (red rocks), نجد (mud towers), واحة الأحساء (the oasis). A green road sign marks each border on the map and the first visit to a region pops a «أهلًا بك في» sign. The region picks the scenery; the gameplay pieces still follow the world number | `Core/Regions.cs`, `Play/Scenery.cs`, `UI/Screens/MapScreen.cs` (`RoadSign`, `RegionWelcome`) |
| Times of day: they change every 3 levels so night comes early: levels 1–3 of a region day, 4–6 عصر, 7–9 night, 10–12 winter (or summer in the green regions), then round again; the harvest-day boss is day. Each has its own sky, light, props (moon and stars, lit windows, lanterns, fireflies, bats; a low sun and a kite; clouds, drizzle and a campfire; a white-hot sun and butterflies) and ambience loop. The town lives in every one: cats on the wall that meet and touch noses, sparrows, a grazing goat, the coffee seller, the bike kid, grandpa, flocks, a falcon, balloons | `Core/Regions.cs` (`TimeSlot`), `Play/Scenery.cs` (`ThemeForId`) |
| The teen kid (1.2): about 14, curly hair with faded sides, a plaster on his cheek, a شماغ over his shoulder, rolled sleeves, sports socks and red trainers. One script draws every picture of him (42 dress-up layers, the shop's icons and ready looks, the title kick and level 4's card); the 1.1 little kid is kept in `Tools/_archive/kid_1.1`. His voice is a 10-year-old Najdi boy's (31 short lines, a designed voice cloned line by line at 48 kHz with no pitch shifting, see `Tools/VoiceLines.md`) | `Tools/teen` (`kit.py`, README), `Play/Kid.cs`, `UI/KidPortrait.cs` |
| Update 1.2 on the map and cards: the score each star needs on the level card; replays with a practice switch (no score bar, no stars) and a time-of-day picker (after the world's harvest day); the win played out on the map (new stars fly up to the basket meter, the kid hops to the next tray, which pops open); coins pouring from the win card into the counter; تحدي الأسبوع (12 tuned weekly levels in turn, a board of your best five scores, a weekly prize); الإنجازات (14 achievements that pay coins once, a banner and a list) | `UI/Screens/Cards.cs`, `MapScreen.cs`, `UI/Juice.cs`, `Core/Achievements.cs`, `Core/Progress.cs` |
| Update 1.2 in play: a short loading curtain (on the way to the map a close-up of the kid in the player's look taking a date from a خوص basket, popping it in, chewing and grinning, `UI/KidBust.cs`; pulls back the نبّاطة, or bounces his football, on the way into a level); slow motion and a camera push-in when the winning bunch breaks; the kid's face follows the balls, the aim and the dates; the rare golden goat (1 level in 12 from level 8, never on harvest days or challenges) eats the row that reaches her instead of ending the level, once | `UI/Loader.cs`, `Play/PlaySession.cs`, `Play/Kid.cs`, `Play/Goat.cs`, `Core/TurnLoop.cs` |
| Seasons: Ramadan (lanterns and a crescent over the alley and under the map's bar, «رمضان كريم»), the two Eids (bright bunting), National Day 19–27 Sep and Founding Day 19–25 Feb (green-and-white bunting, green falling dates, green-and-white confetti). Hijri dates from the Umm al-Qura calendar | `Meta/Season.cs`, `Play/Scenery.cs` (`BuildSeason`), `MapScreen.cs` (`SeasonBand`) |
| Save file, levels, sound, the one-ad rule | `Scripts/Game/Meta` |
| Soundtrack: 11 loops in three styles (Gulf band, cartoon, cinematic) for the title, map, levels and harvest-day bosses. Each new level picks a random track from its group and never repeats the one before; a retry or a revive keeps the same track | `Resources/Audio/music_*`, `Meta/Sound.cs` |
| Sound effects (1.2): the eating close-up's pick, bite, chews and sparkle are synthesised at 44.1 kHz (`Tools/sfx/eat_sfx.py`); the bounces, date catches, buttons and map hop keep their tone but got a short bright attack so they read on phone speakers (`Tools/sfx/crisp_sfx.py`, originals in `Tools/_archive/sfx_1.2a`, `ab_demo.py` plays before and after) | `Resources/Audio`, `Tools/sfx` |
| Map ground drawn from the concept: grass with canals in الأحساء, sand for القصيم's market and نجد, red sand at العلا, ponds at the oasis, wavy borders, a road sign at each region, palms, houses, townsfolk and animals beside the path | `UI/Screens/MapScreen.cs` (`MapGround`, `PlaceScenery`) |
| Rules, ball physics, levels, scoring, gear, economy, looks, the bot, the generator and tuner | `Scripts/Core` (no UnityEngine; also runs under plain .NET) |
| Level editor (7-column grid, palette, live rule checks, Play, automatic tester) | **Alhaq → Level Editor** |

Arabic text uses UI Toolkit's Advanced Text Generator (HarfBuzz shaping and bidi) with Baloo Bhaijaan 2 (OFL).
Numbers on blocks are drawn with the same font in Eastern Arabic digits. The art under `Resources/Art` was cut from
the approved concept SVGs; its import settings (size in board units, pivots) come from `Resources/Art/manifest.json`
through `Scripts/Editor/ArtImport.cs`. Concept layers the game doesn't load (full-screen composites, unused poses) are
kept in `Assets/_Game/ArtArchive`, outside `Resources`, so they stay out of the builds (that took 50 MB of texture data out of every build).

## Levels

`Resources/Levels/level_001.json` … `level_125.json`, generated and tuned with the automatic tester:

```
dotnet run -c Release --project Tools/LevelLab -- all            # every level (about 17 minutes on 16 threads)
dotnet run -c Release --project Tools/LevelLab -- retune 13 57   # slower, steadier pass for chosen levels
dotnet run -c Release --project Tools/LevelLab -- test 41 500    # the bot plays one level 500 times
dotnet run -c Release --project Tools/LevelLab -- daily 31       # تحدي اليوم levels into Resources/Daily
dotnet run -c Release --project Tools/LevelLab -- weekly 12      # تحدي الأسبوع levels into Resources/Weekly (45–62% first-try wins)
```

Win-rate targets (Port Plan): levels 1–10 over 90%, normal levels 60–76%, bosses 40–52%, never below 35%. Each run
writes `Tools/LevelLab/report.csv`. Stars (recalibrated in 1.1): a casual bot (9 aims a turn, a 5° unsteady finger,
the best shot only 40% of the time) plays each level 120 times; three stars at its 60th-percentile winning score, two
at its 25th, never harder than the sharp tester's median and top quarter (`Tester.PlayerStars`). On a casual
player's wins that moved 3 stars from 16% to 44% and 2+ stars from 35% to 77%.

## Tests

`dotnet test Tools/CoreTests` (114 tests), or **Window → General → Test Runner → EditMode → Run All** in Unity.
They cover the ball rules and every special piece (replay tests), gear, boosts, items, the one save, praise,
level files, the bot, the save file, the economy, the chest, the daily gift and challenge, the golden goat, practice
replays, the weekly board, the achievements, the regions and times of day, and every shipped level against the level rules.

## Purchase and ads

**The purchase** is one product, `unlock_all_levels`, bought once and kept (non-consumable, 9.99 SAR), through Unity IAP
(`com.unity.purchasing`). `Meta/Purchases.cs` is the one door to it; the page is `Cards.UnlockAll`. The game is opened and
saved before the purchase is closed at the store, so a purchase cut off by a crash comes back at the next start. In the
Editor Unity's pretend store answers, and `[shots]` buys from it and photographs the page.

**The ads** are Google AdMob interstitials (`com.google.ads.mobile`, from OpenUPM as Google documents). `Meta/Ads.cs` has the
rule: one ad on the map after every finished level, none for a player who bought the game, none on an instant retry, none at
the start of a level. `Meta/AdMobAds.cs` loads and shows them. **`Meta/AdIds.cs` is the only place for the AdMob ids**;
while it is empty the game shows Google's own test ads. The Editor shows none.

| Limit on the ads | Where |
| --- | --- |
| Rating G (all ages) at most | in the code, `AdMobAds.Init` |
| Every request marked as for a child: no ads chosen from interests, no advertising id, no tracking question on iPhone | in the code, `AdMobAds.Init` |
| Android's advertising id permission taken out of the app | in the code, `Editor/AdSetup.cs` |
| Block Dating, Reference to sex, Sexual and reproductive health, Birth control, Drugs & supplements, Social Casino Games | on AdMob's website: the app > Blocking controls > Sensitive categories |
| Leave Gambling & Betting (18+) and Alcohol as they are: AdMob blocks both until someone allows them | on AdMob's website, the same page |

**A report about an ad.** Apple asks every app with ads to let players report a bad one (review rule 2.5.18). «بلّغ عن إعلان» in the
settings (`Cards.ReportAd`) opens the player's mail app with a ready mail to `Meta/AdMail.cs` `Address`, or copies it for a phone
without one. The mail carries the game's version, the phone's model and system, and the time and Google code (ad response ID) of the
last three ads, which the phone keeps for this (`Core/AdReport.cs`). To block the ad, within 30 days: admob.google.com > Blocking
controls > Ad review center > search by the ad response ID > open the ad > More > Block and report ad. Press **Enable** in the
Ad review center once, before the release.

**Before the public release**

1. App Store Connect and Google Play Console: make the product `unlock_all_levels`, non-consumable (one-time), 9.99 SAR.
2. AdMob: add the iPhone and the Android app, one Interstitial ad unit each, and put the four ids in `Meta/AdIds.cs`.
3. AdMob: block the categories in the table, for both apps.
4. `Purchases.FreeUntilTheStoreOpens` to `false`. Left on, a player with no internet gets the full game for nothing.
5. Buy, restore, see an ad and report it on a real iPhone and a real Android phone, with store test accounts and test ads.
6. Publish the new privacy policy (ads and purchase) together with the release, and answer the stores' data forms for
   Google AdMob and Unity IAP.
7. `app-ads.txt` from AdMob, at the root of the developer website that the store pages name.

A phone that used the testers' free unlock keeps the full game after an update: reinstall to test the purchase or the ads.

The Xcode project brings Google's ads in as Swift packages, which `xcodebuild -project` fetches by itself. The `Podfile` beside it
is empty: no CocoaPods step is needed.

## Build and publish

Everything is under **Alhaq → Build**. Builds land in `Builds/` (kept out of git).

| Menu item | Makes | Use it for |
| --- | --- | --- |
| Android APK (install on a phone) | `Builds/Android/SaveTheDates-1.2.0-3.apk` | Copy to an Android phone and open it to install (allow "install unknown apps" once). |
| Android AAB (Google Play) | `Builds/Android/SaveTheDates-1.2.0-3.aab` | Upload to Google Play Console. |
| iOS Xcode project (finish on a Mac) | `Builds/iOS/Xcode/` | Compile into an .ipa on a Mac, or with the cloud build below. |
| Android Gradle project (build in the cloud) | `Builds/Android/Gradle/` | The cloud APK build below, when the PC is short of memory for a full Android build. |

**Cloud builds.** The PC only exports (light work); GitHub-hosted machines do the compiling, which is the heavy,
memory-hungry part. Steps and scripts are in `Tools/cloud/README.md`: export, push the export to a transport branch,
start the workflow by hand (*Android APK (manual)* on a Windows machine, *iOS IPA (unsigned, manual)* on a Mac), and
for Android re-sign the result on the PC with the upload key, which never leaves the PC.

**Android signing.** `Tools/_signing/aw-upload.keystore` (certificate CN=AW, O=AW, C=SA, made 13 November 2026) is the Google Play
*upload key* and `Tools/_signing/signing.json` holds its password. The first key (CN=Alhaq, builds 3 to 8) is kept as
`alhaq-upload.keystore` with `signing-alhaq.json`; a phone with an Alhaq-signed build must uninstall it once before an AW-signed
build installs. Both stay out of git. Back them up somewhere safe (a password manager or a private drive):
every update you ever upload must be signed with this same key. Google Play App Signing keeps the real app-signing
key on Google's side, so a lost upload key can be reset through Play Console support, but it takes time.

**Google Play checklist**
- A developer account (one-time US$25).
- New personal accounts must run a closed test with at least 12 testers for 14 days in a row before the app can go
  to production.
- Target API level: the project targets Android 16 (API 36), which Google Play requires for new apps and updates
  since 31 August 2026.
- Store listing: name «الحق التمر» (set it in Play Console and App Store Connect; the builds already show it under the icon), short and
  full description, the 512 × 512 icon (`Assets/_Game/Art/Icon/app_icon.png` scaled down), at least two phone
  screenshots, a content rating questionnaire, the data-safety form (Google AdMob and Unity IAP both collect some data: see «Purchase and ads»)
  and a privacy policy URL.

**iOS checklist**
- An Apple Developer Program membership (US$99 a year) is required for TestFlight and the App Store.
- Unity on Windows exports the Xcode project; compiling it into an .ipa needs Xcode on macOS. Three ways:
  - **Free cloud build (set up):** the workflow *iOS IPA (unsigned, manual)* in `.github/workflows/ios-ipa.yml`
    compiles the export on a GitHub-hosted Mac. It only runs when started by hand (Actions tab → Run workflow,
    build number N), reads the Xcode project from the branch `ios-xcode-N` (the export as `xcode.tar.gz.part*`),
    and publishes `SaveTheDates.ipa` as a run artifact and on the pre-release `ios-build-N`. The private repo gets
    about $12 of free Actions compute a month, roughly 190 macOS minutes; one build takes about 20–40.
    The .ipa is unsigned: install it with [Sideloadly](https://sideloadly.io) on Windows and your Apple ID
    (free Apple ID: the app must be re-installed every 7 days, at most 3 such apps).
  - **A Mac** (yours, borrowed or rented): copy `Builds/iOS/Xcode` over, run `sh prepare_on_mac.sh` once (a Windows
    export loses the executable bit on a few scripts), open `Unity-iPhone.xcodeproj`, choose your Team under
    *Signing & Capabilities*, then **Product → Archive → Distribute App → App Store Connect**.
  - **Unity Build Automation** (Unity's cloud Macs; 100 free Mac build minutes a month since March 2026) builds and
    signs from the repository once you upload an Apple certificate (.p12) and provisioning profile.
- The export already answers the export-compliance question (`ITSAppUsesNonExemptEncryption = NO`) and lists Arabic
  as the app's language.

## Design documents

- [Gameplay Port Plan](https://claude.ai/artifact/FPiq9ic7gRfeNb1bNsasMa)
- [120 fps animation plan](https://claude.ai/artifact/K7m3eFJykUqaUQNmw7gfcN)
- [Concept art canvas](https://claude.ai/artifact/Kf59xemovkNb2UkXBNhAbu)
- [Teen kid and regions concept](https://claude.ai/artifact/B8pLjo5j8ftUFig87KNkm4) (update 1.2)

## Build 7 (12 November 2026): what came after build 6

- **The little kid is back** in place of update 1.2's teen: in play, on the map, in the shop, on the title, in the loaders and on the cards. His pictures are the 1.1 ones; the teen's are in `Tools/_archive/teen_1.2`. The eating close-up (`KidBust`) has new faces and points for him (`Tools/kid/faces.py`).
- **His name is حمودي (Hamodi).** A speech bubble on the title screen, a name tag beside the shop mirror, the praise on the win card, and two spoken lines (`voice_name_1`, `voice_name_2`, in `Tools/VoiceLines.md`).
- **English** is a choice in the settings; Arabic stays the default. `Core/Loc.cs` looks every Arabic phrase up in `Core/LocTable.cs` (how it works and how to add a phrase: `Tools/loc/README.md`; `python Tools/loc/check.py` lists phrases with no English).
- **One ball.** The waiting balls show as a single ball at his foot; a kick sends them out of it one by one, and each ball that lands rolls back into it (`BallsView`).
- **The Flash kick.** While the balls leave, his leg from the knee down is a blur with lightning round it, one swing a ball (`KidView` in `Kid.cs`; pictures from `Tools/kid/flash_kick.py`).
- **A clearer catch.** While dates fall he looks up at the lowest one, holds the hem out wide and hops as each one lands in it.

- **Build 7** (1.2.0, Android versionCode 7, iOS build 7) holds everything in this section, plus: the on-screen praise is `ممتاز` instead of `كفو`; the lose card says how close it was; a bigger goal text; the daily gift's seven-day streak; a freeze frame on the biggest combo and a jealous goat; a *less motion* switch; and the *open all levels* page (`Cards.UnlockAll`), which sells nothing yet: `Game/Meta/Purchases.cs` is the one file to fill in once the store accounts exist. Not in build 7: new music, the recording of the third small-combo line, and a re-recording of `voice_t2_3`. The voice tool no longer lives on this PC (its scripts are on the branch `voice-tools-backup`).

## Build 8 (13 November 2026): what came after build 7

- **Fixes from the phone test:** the back of a ghutra or shemagh hangs behind his body; under the taqiyah he is drawn with the short cut (his own cut is kept); his spoken lines have their own audio channel, so a big combo no longer cuts his last line; the boss level's farmers sit on the palm trunks; the map's top bar is clear of the Dynamic Island and the bottom bar reaches the screen's bottom edge.
- **Chapters:** chapter 1 is 15 levels and its boss (level 16); everything after it needs the *open all levels* unlock, free until the store is connected (`Purchases.FreeUntilTheStoreOpens`, turn it off before a public release). `Core/Chapters.cs` holds the layout; old saves are moved to the new numbers when they load.
- **New app icon:** the kid and the goat looking up at three cartoon dates (`Tools/icon/dates.py`).
- **New music:** four voice-only loops made from the developer's recordings (`Tools/music`); the old tracks are in `Tools/_archive/music_1.2`.
- **Build 8** (1.3.0, Android versionCode 8, iOS build 8; first made as 1.2.0) holds everything in this section. Files: `Builds/Android/SaveTheDates-1.3.0-8.apk` (re-signed on 13 November with the new AW upload key; the first copy had the Alhaq key) and `Builds/iOS/SaveTheDates-1.3.0-8.ipa` (unsigned; also on the release `ios-build-8`). The unlock page's button still opens the levels for free (`Purchases.FreeUntilTheStoreOpens`).

## Build 9, version 1.4.0 (13 November 2026): what came after build 8

- **Slingshots and bows:** 11 نبّاطات and 4 bows in a new shop tab, **السلاح** (between محل الشكل and العدّة), with
  the ball skins moved there too. Each slingshot has its own مخباة at his hip and each bow its own جعبة on his back.
  Twelve حصى styles leave their own trails (fire, water, lightning, leaves and more); with a bow they become arrows in
  the same style. Looks only: nothing changes a shot's strength (`Core/Looks.cs`, `Game/Play/WeaponLooks.cs`,
  `TrailFx.cs`, art from `Tools/weapons`).
- **The aim, as an archer:** his weapon arm stretches toward the shot and the other hand pulls the string or pouch back
  to his jaw, then lets go with a follow-through, pulling again for each shot of a stream; his eyes stay clear on steep
  shots. The arms cast a soft shadow on his thobe and his chest goes into shade while he aims (`Game/Play/WeaponRig.cs`).
  Shots are drawn leaving the weapon and ease onto their path; the launch point is unchanged.
- **Getting the shots back:** stones roll in and hop into the مخباة when he is close; arrows stick in the ground and fly
  back into the جعبة when the turn ends (`Game/BallsView.cs`).
- **Ball or slingshot:** from level 4 the level card offers the slingshot (or bow) or the football, both taking 2 a hit
  (levels 1–3 stay at 1, always the slingshot). The special shots keep their own looks with either.
- **Also:** a focused face while he aims; هز النخلة brings the small numbers to the rows nearest him and lifts the dates a
  row; tapping outside a map popup closes it; «رجّع الكورة» is gone; the combo pill stays on one line past 100; the
  loading curtain shows his slingshot or bow.
- **Voice:** new «حلو», «روعة», «شفت وش سويت», and «يا الله» (amazed, replacing «يمّه»; and delighted, replacing the eating
  hum). See `Tools/VoiceLines.md`.
- **Build 9** (1.4.0, Android versionCode 9, iOS build 9). Files: `Builds/Android/SaveTheDates-1.4.0.apk` (signed with
  the AW upload key) and `Builds/iOS/SaveTheDates-1.4.0.ipa` (unsigned; also on the release `ios-build-9`). From this
  build the files are named by version only, without the build number.

## Build 10, version 1.5.0 (14 November 2026): what came after build 9

- **Every hit takes 1**, so the number on a date is the hits it needs: 10 stones can no longer knock down a 20
  (`GearRules.Damage`). From level 4 every shot used to take 2, so the numbers in the level, daily and weekly files from
  level 4 on were halved, rounded up (`Core/LevelScale.cs`, run once): each date takes exactly the hits it took before.
  Points per hit stay the same (`GearRules.ScoreWeight`), a date's kind and the dates it drops are picked as before
  (`Board.HpScale`), and the star lines moved up by the few points the rounding adds (measured by replaying the casual
  bot's shots on the old and new files). The firecracker takes 2 off its neighbours (3 at the old scale) and the ember's
  burn is now a full hit.
- **Special shots are a stock**, like Piffle's super balls: the twin, the ember and the rocket each open after a boss with
  3, and every level played with one uses one (a retry of that level keeps it). More come from the star basket, the daily
  gift and the shop's new **الذخيرة الخاصة** shelf in العدّة (300 dates each); the plain shot is free. Saves from before
  get 3 of each special they had opened (`Progress.IntroduceSpecials`).
- **Looks:** the twin keeps your حصى, arrow or ball and its trail; every ball skin has its own trail (chalk dust, water,
  sun sparkles, grass, smoke), also on the السلاح stage; with a weapon he stands on both legs; the +1 pickup's حصى sit in
  the middle of their disc; the line beside حبحبة is gone; the three stars sit evenly along the star bar (close star
  lines used to put two on top of each other).
- **Boosts named for the weapon:** «المطّاط الذهبي» and «كيس الحصى» with a نبّاطة, «الوتر الذهبي» and «جعبة السهام» with a
  bow, «الجزمة الذهبية» and «كيس الكور» with the football, with their own pictures (`Progress.BoostName`, `El.BoostSprite`).
- **Voice:** the win line «أنا حمودي!» is now «أنا حمودي بطل الحارة!», made from his two approved clips (`Tools/VoiceLines.md`).
- **Build 10** (1.5.0, Android versionCode 10, iOS build 10). Files: `Builds/Android/SaveTheDates-1.5.0.apk` (signed with
  the AW upload key) and `Builds/iOS/SaveTheDates-1.5.0.ipa` (unsigned; also on the release `ios-build-10`). 134 tests pass.

## Build 12, version 1.6.1 (14 November 2026): what came after build 10

- **One weapon button on the level card:** a tap goes نبّاطة → قوس → كورة → نبّاطة (the bow joins once one is bought),
  with small dots for the one that is on (`GearRules.NextWeapon`). Beside it, a button of its own picks the special shot
  (twin, ember or rocket) for that weapon, with its count; it stays locked until the first boss (`Cards.ShotRow`). The
  three boosts sit in their own row, named and drawn for the weapon.
- **The bow is its own weapon,** with its own shelf, **أقواس**, in السلاح (`Shelf.Bow`, `Profile.bow`). The نبّاطة and the
  bow share the حصى styles (arrows from the bow). In old saves, a bow worn in the نبّاطة's place becomes the bow.
- **Harvest-day climbers:** two new farmers, أبو صالح and أبو فهد, climb the boss level's palms with a كَرّ (the
  palm-fibre rope round the trunk and their backs) and keep just below the lowest bunches on their side. On the harvest
  turn they throw nets that open in the air, land on the bunches and are tugged tight and tied (`Game/Play/Climber.cs`;
  art from `Tools/boss/climbers.py`). The old farmers' pictures are in `ArtArchive/boss`.
- **Fixes from the 1.6.0 phone test:** in a level, the top bar (coins, level, pause) sits below the Dynamic Island,
  worked out from the phone's safe area (`Hud.TopBarY`; phones without an island are unchanged). The shop's head-wear
  tiles are drawn from the same layers as the character, so the طاقية tile shows the short cut under the cap
  (`Game/UI/KidHead.cs`).
- **Build 12** (1.6.1, Android versionCode 12, iOS build 12). Build 11 (1.6.0) had everything here but the two fixes; its
  IPA is on the release `ios-build-11` and its APK was never signed. Files: `Builds/Android/SaveTheDates-1.6.1.apk`
  (signed with the AW upload key) and `Builds/iOS/SaveTheDates-1.6.1.ipa` (unsigned; also on the release
  `ios-build-12`). 136 tests pass.

## Build 13, version 1.6.2 (15 November 2026): what came after build 12

- **Tips** (`Core/Tips.cs`, `Game/UI/TipBubble.cs`): on levels 1 and 2 a short card explains the numbers, the goat, bounces,
  the stars and تسريع; after that, the first time each new piece, the golden date, the farmers' net or a new kind of goal is
  on the screen, a card points at it. Each shows once (`Profile.tips`); «التلميحات من جديد» in the settings shows them again.
- **The +1 takes a ball that touches its ring** (`GameRules.FootballRadius` 24, was 14 at the centre).
- **The loading curtain's kid stands on both feet** (`shop/parts/body_*_stand.png`, `Tools/kid/stand_bodies.py`).
- **Build 13** (1.6.2, Android versionCode 13, iOS build 13). Files: `Builds/Android/SaveTheDates-1.6.2.apk` (signed with
  the AW upload key) and `Builds/iOS/SaveTheDates-1.6.2.ipa` (unsigned; also on the release `ios-build-13`). 148 tests pass.

## Working from the repo, without the PC (since 1.7.2, 25 December 2026)

- Branch `claude/game` is the game: the whole Unity project. It was copied from the PC and checked file by file (SHA-256).
- `unity-check.yml` compiles the project and runs the tests on every push. `ios-cloud.yml` makes the unsigned IPA: start it by hand,
  or put `[ipa]` in the commit message.
- Both need the repository secrets `UNITY_EMAIL` and `UNITY_PASSWORD`, and GitHub Actions minutes on the account.
- `ios-ipa.yml` still builds from an export made on the PC (`ios-xcode-<build>`); it needs no Unity secrets.
- Left out on purpose: `Tools/_signing` (the upload keys and passwords live only on the PC: back them up), Library, Builds, logs.
- Binaries are in plain git, not LFS.
