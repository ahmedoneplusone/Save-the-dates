using System;
using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.Meta;
using Alhaq.Game.Play;
using Alhaq.Game.UI;
using Alhaq.Game.UI.Screens;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Alhaq.Game
{
    /// <summary>
    /// The whole game: title → farm map → level card → play → result, plus the shop, settings, the star chest,
    /// the daily gift and تحدي اليوم. Owns the save file, the sound and the one-ad rule.
    /// </summary>
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; }
        public Profile Profile { get; private set; }
        public UiRoot Ui { get; private set; }
        public PlaySession Session { get; private set; }
        public GameRules Rules { get; private set; }

        TitleScreen _title;
        MapScreen _map;
        ShopScreen _shop;
        int _leaguePoints;        // what the level just won added to the league, for the win card
        public int LeaguePoints => _leaguePoints;
        Hud _hud;
        CloudSync _cloud;
        Sound _sound;
        enum Page { Title, Map, Play, Shop }
        Page _page;
        int _lastPlayedId;
        string _day;            // the day the map was last drawn for
        float _exitAt = -10f;   // the first back press on the title (a second one soon after leaves the game)
        int _levelsStarted;     // the map picks a fresh track after each level

        void Awake()
        {
            I = this;
            FrameRate.Apply();
            Application.runInBackground = false;
            Rules = new GameRules();
            Profile = ProfileStore.Load();
#if UNITY_EDITOR
#endif
            _sound = new Sound(transform);
            Ui = new UiRoot(transform);
            El.OnSound = name => _sound.Play(name, 0.7f);
            Session = new PlaySession(transform, Rules, Ui);
            Session.Ended += OnLevelEnded;
            Session.Praised += p => _hud.ShowPraise(p);
            Session.ComboReached += (tier, line) => _hud.OnCombo(tier, line);
            Session.KidSaid += line => _hud.ShowBubble(line, 1);
            Session.CatchRound += (left, caught) => _hud.ShowCatchRound(left, caught);
            Session.ItemUsed += i => { if (i == Item.Slipper) _lent = false; _hud.OnItemUsed(i); };
            Session.DangerChanged += on => _hud.OnDanger(on);
            Session.GoldenSaved += () => { Profile.goldenGoats++; Save(); CheckAchievements(2.2f); };
            Session.ComboReached += (tier, line) => { if (tier >= 3) { Profile.legendCombos++; CheckAchievements(1.2f); } };
            Session.ComboReached += (tier, line) => { if (tier == 2) Missions.Add(Profile, MissionKind.Combo, 1); };   // saved with the level
            Session.TurnEnded += KeepRun;
            Session.ItemUsed += _ => KeepRun();
            _title = new TitleScreen(this);
            _map = new MapScreen(this);
            _shop = new ShopScreen(this);
            _hud = new Hud(this);
            Session.GoalAt = _hud.GoalAt;
            Session.SparkLanded += () => { if (_hud.Visible) _hud.Bump(); };
            ApplySettings();
            Session.Dress(Profile);
            // the save in the player's iCloud or Play Games as well (CloudSync; off in the Editor)
            _cloud = new CloudSync(() => Profile, OnCloudMerged, gameObject.name);
            Notifications.Init();
            Notifications.Clear();                                  // the game is open: nothing waiting on the lock screen
        }

        void Start()
        {
            Purchases.Start(() => Profile.allLevels, OpenFullGame);
            Ads.Start(Profile.allLevels);
#if UNITY_EDITOR
            // the Level Editor's Play button: jump straight into that level
            int test = UnityEditor.EditorPrefs.GetInt("Alhaq.PlayLevel", 0);
            if (test > 0)
            {
                UnityEditor.EditorPrefs.DeleteKey("Alhaq.PlayLevel");
                _page = Page.Map;
                Play(LevelLibrary.Get(test), new PlayOptions(Progress.GearFor(Profile, test)));
                return;
            }
#endif
            ShowTitle();
        }

        // ------------------------------------------------------------------ pages

        public void ShowTitle()
        {
            _page = Page.Title;
            Ui.PopAll();
            _map.Hide(); _shop.Hide(); _hud.Hide();
            Session.ShowScenery(1);
            Session.SetVisible(false);
            _title.Show();
            _sound.Music("title");
            _sound.Ambience("amb_day");
        }

        // ------------------------------------------------------------------ a level left in the middle

        /// <summary>
        /// Keep the level as it stands between shots (ProfileStore.SaveRun), so it can go on if the phone closes the game.
        /// Once it is won or lost there is nothing to keep.
        /// </summary>
        void KeepRun()
        {
            var loop = Session.Loop;
            if (_page != Page.Play || loop == null || loop.Phase == Phase.Flying) return;
            if (loop.Phase == Phase.Aim) ProfileStore.SaveRun(SavedRun.Write(loop, Session.ItemsUsed,
                _countedLoop == loop ? new[] { _countedDates, _countedBroken, _countedGold, _countedPickups } : null));
            else DropRun();
        }

        static void DropRun() => ProfileStore.SaveRun(null);

        /// <summary>From the title: the level that was cut off goes on where it was.</summary>
        void ResumeRun(SavedRun run)
        {
            var L = run.Loop.Level;
            Loader.Run(Ui, GearRules.WeaponFor(run.Loop.Gear, Profile.weapon) != Weapon.Ball ? LoadKind.Sling : LoadKind.Ball, Profile, run.Loop.Gear, () =>
            {
                _page = Page.Play;
                _lastPlayedId = LevelLibrary.IsSpecial(L) ? 0 : L.id;
                _levelsStarted++;
                _title.Hide(); _map.Hide(); _shop.Hide();
                Session.Dress(Profile);
                Session.Begin(run.Loop, run.ItemsUsed);
                _countedLoop = run.Loop;
                _countedDates = run.Counted[0]; _countedBroken = run.Counted[1]; _countedGold = run.Counted[2]; _countedPickups = run.Counted[3];
                _hud.Show();
            }, () => { });
        }

        public void FromTitle()
        {
            var kept = ProfileStore.LoadRun(Rules);
            if (kept != null)
            {
                Cards.GoOn(this, kept.Loop, () => ResumeRun(kept), () => { DropRun(); FromTitle(); });
                return;
            }
            // a brand-new player goes straight into level 1; everyone else lands on the map
            if (Progress.HighestBeaten(Profile) == 0) { Play(LevelLibrary.Get(1), new PlayOptions(Gear.Pebbles)); return; }
            // achievements the player already earned before they existed are paid when the map first comes up
            Loader.Run(Ui, LoadKind.Eat, Profile, Profile.gear, () => { _title.Hide(); MapPage(); }, () => { MaybeChestHint(); CheckAchievements(0.6f); });
        }

        MapScreen.Celebration _celebration;      // the last win, played out on the map when it next shows

        public void ShowMap()
        {
            Ui.PopAll();
            Session.Paused = false;
            bool fromPlay = _page == Page.Play;
            bool finished = fromPlay && Session.Loop != null && (Session.Loop.Phase == Phase.Won || Session.Loop.Phase == Phase.Lost);
            if (fromPlay) { DropRun(); TakeBack(); }             // left on purpose
            if (!fromPlay) { MapPage(); MaybeChestHint(); return; }
            // from a level: the kid snacks on dates while the map comes in, then (after a finished level) the ad, then the win plays out
            Loader.Run(Ui, LoadKind.Eat, Profile, Profile.gear, MapPage, () =>
            {
                void Celebrate() => _map.PlayCelebration(MaybeChestHint);
                if (finished) Ads.OnMap(Profile.allLevels, Celebrate); else Celebrate();
            });
        }

        /// <summary>Switch to the map page (holding the last win's celebration, if there is one, until it is played).</summary>
        void MapPage()
        {
            _page = Page.Map;
            _day = Progress.DayKey(DateTime.Now);
            _title.Hide(); _shop.Hide(); _hud.Hide();
            RollMissions();
            Session.SetVisible(false);
            var c = _celebration;
            _celebration = null;
            _map.Show(c);
            _sound.Music("map", _levelsStarted);
            _sound.Ambience(null);
        }

        public void RefreshMap() { if (_map.Visible) _map.Refresh(); }

        public void OpenShop(int page)
        {
            if (_page == Page.Play) { Ui.Toast("المتجر من الخريطة"); return; }
            _page = Page.Shop;
            Ui.PopAll();
            _map.Hide();
            _shop.Show(page);
        }

        public void OpenSettings() => Cards.Settings(this);

        public void OpenAchievements() => Cards.Achievements(this);
        public void OpenChest() => Cards.Chest(this);
        public void OpenGift() => Cards.Gift(this);
        public void OpenMissions()
        {
            if (!Missions.Open(Profile)) { Ui.Toast("المهمات تفتح بعد " + Ar.Level(Missions.OpenAfter)); return; }
            Cards.Missions(this);
        }

        /// <summary>Builds the brag image for a finished level and opens the OS share sheet (update 1.7).</summary>
        public void ShareResult(TurnLoop loop, LevelData L)
        {
            if (_sharing) return;
            StartCoroutine(ShareCo(loop, L));
        }

        bool _sharing;
        System.Collections.IEnumerator ShareCo(TurnLoop loop, LevelData L)
        {
            _sharing = true;
            Ui.Toast("نجهّز الصورة...");
            var (go, rt, root) = UI.ShareCard.Begin();
            bool built = true;
            try { UI.ShareCard.Build(root, this, loop, L); }
            catch (Exception e) { built = false; Debug.LogException(e); }      // else the share button would stay dead
            // two frames so the off-screen panel lays out and paints into the texture
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            byte[] png = null;
            try { if (built) png = UI.ShareCard.Capture(rt); }
            catch (Exception e) { Debug.LogWarning("share capture: " + e.Message); }
            UI.ShareCard.End(go, rt);
            if (png != null && png.Length > 0) Meta.Share.Image(png, UI.ShareCard.Caption(loop, L));
            else Ui.Toast("ما قدرنا نجهّز الصورة");
            _sharing = false;
        }

        /// <summary>«لقطة الأسبوع»: the حارة moment.</summary>
        public void OpenMoment()
        {
            if (!Alhaq.Core.Moments.Open(Profile)) { Ui.Toast("تفتح بعد " + Ar.Level(Alhaq.Core.Moments.OpenAfter)); return; }
            Cards.Moment(this);
        }

        /// <summary>«دوري الحواري»: the alleys' league.</summary>
        public void OpenLeague()
        {
            if (!Alhaq.Core.League.Open(Profile)) { Ui.Toast("الدوري يفتح بعد " + Ar.Level(Alhaq.Core.League.OpenAfter)); return; }
            Cards.League(this);
        }

        /// <summary>Today's missions, drawn on the first look of the day (Missions.Roll keeps them all day).</summary>
        public void RollMissions()
        {
            if (!Missions.Open(Profile)) return;
            string day = Progress.DayKey(DateTime.Now);
            if (Profile.missionDay == day && Profile.missions.Count == Missions.Count) return;
            Missions.Roll(Profile, day);
            Save();
        }

        /// <summary>Missions just finished: a toast, and the badge on the map does the rest.</summary>
        void MissionsDone(List<int> done, float delay)
        {
            if (done.Count == 0) return;
            Ui.Toast("خلّصت مهمة! خذ جائزتها من المهمات", 2.6f);
        }
        public void OfferItem(Item i) => Cards.OfferItem(this, i);
        public void ShowNewGear(Gear g) => Cards.NewGear(this, g);

        public void OpenLevelCard(int id)
        {
            // past the free first chapter: the unlock page instead of the level
            if (!Progress.IsOpen(Profile, id)) { Cards.UnlockAll(this); return; }
            var L = LevelLibrary.Get(id);
            Profile.lastLevel = id;
            Cards.Level(this, L, false);
        }

        public void PlayDaily()
        {
            if (!Progress.DailyOpen(Profile)) { Ui.Toast("تحدي اليوم يفتح بعد " + Ar.Level(Progress.DailyChallengeLevel - 1)); return; }
            if (Progress.DailyDone(Profile, Progress.DayKey(DateTime.Now))) { Ui.Toast("خلّصت تحدي اليوم! ارجع بكرة"); return; }
            Cards.Level(this, LevelLibrary.Daily(DateTime.Now), true);
        }

        /// <summary>«بلا نهاية»: straight into a new run with the plain shot (no level card: there is nothing to choose).</summary>
        public void PlayEndless()
        {
            if (!Endless.IsOpen(Profile)) { Ui.Toast("بلا نهاية يفتح بعد " + Ar.Level(Endless.OpenAfter)); return; }
            Ui.PopAll();
            Play(Endless.Make(UnityEngine.Random.Range(1, int.MaxValue)), new PlayOptions(Gear.Football));
        }

        public void PlayWeekly()
        {
            if (!Progress.WeeklyOpen(Profile)) { Ui.Toast("تحدي الأسبوع يفتح بعد " + Ar.Level(Progress.WeeklyChallengeLevel)); return; }
            Cards.Level(this, LevelLibrary.Weekly(DateTime.Now), true);
        }

        /// <summary>Pay any achievement just reached and show its banner (after a delay, so it follows the moment that earned it).</summary>
        public void CheckAchievements(float delay = 0f)
        {
            var got = Achievements.Check(Profile);
            if (got.Count == 0) return;
            Save();
            Juice.Achieved(Ui, got, delay);
            RefreshMap();
        }

        // ------------------------------------------------------------------ play

        public void Play(LevelData L, PlayOptions opts)
        {
            bool special = LevelLibrary.IsSpecial(L);       // تحدي اليوم or تحدي الأسبوع
            // the level's rules (the نبّاطة in 1–3, a shot that is open); a special shot was already paid for on the level card
            if (!special) opts.gear = GearRules.Resolve(L.id, opts.gear, Progress.HighestBeaten(Profile));
            // new items and boosts arrive with a starter supply when their level is reached
            var given = special ? new List<Reward>() : Progress.Introduce(Profile, L.id);
            if (given.Count > 0) Save();
            // the rare golden goat (never in practice, on harvest days or the challenges)
            opts.goldenGoat = !opts.practice && UnityEngine.Random.value < Progress.GoldenGoatChance(L.id);
            void Go()
            {
                _page = Page.Play;
                _lastPlayedId = special ? 0 : L.id;
                _levelsStarted++;
                _title.Hide(); _map.Hide(); _shop.Hide();
                Session.Dress(Profile);
                bool help = Lend(L, opts);
                Session.Begin(L, opts);
                _hud.Show();
                KeepRun();
                if (help) HelpToast();
            }
            void Started()
            {
                if (L.boss) BossBanner();
                if (given.Count > 0) ShowNew(given, 0);
                else if (!special && L.id == 4 && !Profile.footballScene) FootballScene();
                else if (opts.goldenGoat) Ui.Toast("العنز الذهبية معك! لو وصلها التمر تاكل الصف بدالك", 3f);
            }
            if (_page == Page.Play) { Go(); Started(); return; }
            // the kid gets ready on the way in: the نبّاطة or the bow drawn, or a few keepy-uppies with the football
            Loader.Run(Ui, GearRules.WeaponFor(opts.gear, Profile.weapon) != Weapon.Ball ? LoadKind.Sling : LoadKind.Ball, Profile, opts.gear, Go, Started);
        }

        void ShowNew(List<Reward> given, int i)
        {
            if (i >= given.Count) return;
            Session.Paused = true;
            Cards.NewThing(this, given[i], () => { Session.Paused = false; ShowNew(given, i + 1); });
        }

        /// <summary>Level 4: a football flies over the wall. From now on he plays with it or the نبّاطة, as the player likes.</summary>
        void FootballScene()
        {
            Profile.footballScene = true;
            Save();
            Session.Paused = true;
            VisualElement card = null;
            card = El.Card(Ui, "الكورة وصلت!", 300, 420, null);
            var kid = El.Img("kid/pose_ball_arrives", card, 110);
            Anim.Stamp(kid, 0.1f);
            El.Text("من الحين تلعب بالكورة أو بالنبّاطة، اختر من بطاقة المستوى.", "body", card, 15).style.marginTop = 8;
            El.Button("يلا!", () => { Ui.Pop(card); Session.Paused = false; }, "", card).style.marginTop = 14;
            _sound.Play("unlock");
            Ui.Push(card);
        }

        void BossBanner()
        {
            var banner = El.Img("boss/banner", Ui.Stage, 248, 43);
            El.Rect(banner, 71, 430, 248, 43);
            // the region boss's own move (Bosses): its name on the banner, the harvest day in الأحساء
            var move = Bosses.MoveFor(Session.Loop.Level.id);
            var l = El.Text(move == BossMove.None || move == BossMove.Harvest ? "يوم الصرام!" : Bosses.Name(move) + "!", "white", banner, 22);
            El.Rect(l, 0, 0, 248, 40);
            banner.pickingMode = PickingMode.Ignore;
            _sound.Play("boss_nets", 0.8f);
            Anim.PopIn(banner);
            Anim.Run(0.4f, k => banner.style.opacity = 1f - k, () => banner.RemoveFromHierarchy(), 2.2f);
        }

        public void Pause()
        {
            if (_page != Page.Play || Ui.HasPopup || Session.Loop == null) return;
            // already won or lost, the card is on its way: leaving from here would throw the win away (and the catching round)
            if (Session.Loop.Phase == Phase.Won || Session.Loop.Phase == Phase.Lost) return;
            Session.Paused = true;
            Cards.Pause(this);
        }

        public void Resume() => Session.Paused = false;

        /// <summary>Play the same level again. quick = straight from the lose card, so it never passes the map and its ad.</summary>
        public void Retry(bool quick)
        {
            Ui.PopAll();
            Session.Paused = false;
            var L = Session.Loop.Level;
            if (L.endless) L = Endless.Make(UnityEngine.Random.Range(1, int.MaxValue));   // a new run, new rows
            var old = Session.Loop.Options;
            // the same shot (a special one is used once per level, retries included), practice and time of day again
            // (boosts were used up; the golden goat stays if she came)
            var opts = new PlayOptions(Session.Loop.Gear) { practice = old.practice, sky = old.sky, goldenGoat = old.goldenGoat };
            TakeBack();
            bool help = Lend(L, opts);
            Session.Begin(L, opts);
            _hud.Show();
            KeepRun();
            if (help) HelpToast();
        }

        // two losses in a row: a نعال is lent for the next try, and goes back if it was not used
        bool _lent;

        bool Lend(LevelData L, PlayOptions opts)
        {
            if (_lent || opts.practice || LevelLibrary.IsSpecial(L) || !Progress.LendsHelp(Profile, L.id)) return false;
            _lent = true;
            Profile.items[(int)Item.Slipper]++;
            return true;
        }

        void HelpToast() => Ui.Toast("مستوى صعب! خذ نعال هدية لهالمحاولة", 3f);

        void TakeBack()
        {
            if (!_lent) return;
            _lent = false;
            int i = (int)Item.Slipper;
            if (Profile.items[i] > 0) Profile.items[i]--;
            Save();
        }

        /// <summary>
        /// Straight into the next level from the win card, with the shot last used (the plain one instead of a special) and no boosts.
        /// The win still plays out on the map the next time it shows.
        /// </summary>
        public void PlayNext()
        {
            int next = Mathf.Min(Profile.MaxLevel, _lastPlayedId + 1);
            // with an ad waiting the way goes over the map, where it is shown; a player who bought the game goes straight on
            if (!Progress.IsOpen(Profile, next) || Ads.WouldShow(Profile.allLevels)) { NextLevel(); return; }
            Profile.lastLevel = next;
            Ui.PopAll();
            Session.Paused = false;
            TakeBack();
            var gear = Progress.GearFor(Profile, next);
            Play(LevelLibrary.Get(next), new PlayOptions(Progress.IsSpecial(gear) ? Gear.Football : gear));
        }

        public void NextLevel()
        {
            int next = Mathf.Min(Profile.MaxLevel, _lastPlayedId + 1);
            Ui.PopAll();
            // the kid snacks on the way, the ad (if any) shows on the map, the win plays out, then the next level's card opens
            Loader.Run(Ui, LoadKind.Eat, Profile, Profile.gear, MapPage, () => Ads.OnMap(Profile.allLevels, () => _map.PlayCelebration(() =>
            {
                MaybeChestHint();
                OpenLevelCard(next);
            })));
        }

        public void Revive()
        {
            if (!Session.Revive()) return;
            _hud.Show();
            KeepRun();
        }

        TurnLoop _countedLoop;      // the level whose dates and mission counts were already added, up to these numbers
        int _countedDates, _countedBroken, _countedGold, _countedPickups;

        void OnLevelEnded()
        {
            // a piece on trial goes back after its one level, and is offered once the result card is up
            var tried = Progress.EndTrial(Profile);
            if (tried != null)
            {
                Save();
                Session.Dress(Profile);
                // over the result card only: a quick tap on to the next level must not get it dropped into the play
                var ended = Session.Loop;
                if (!Profile.Owns(tried)) Anim.Run(1.4f, _ => { }, () =>
                {
                    if (_page == Page.Play && Session.Loop == ended && Ui.HasPopup) Cards.TrialOffer(this, tried);
                });
            }
            var loop = Session.Loop;
            var L = loop.Level;
            DropRun();
            if (!loop.Options.practice && !LevelLibrary.IsSpecial(L) && _countedLoop != loop) Progress.NoteResult(Profile, L.id, loop.Phase == Phase.Won);
            else if (loop.Phase == Phase.Won && !LevelLibrary.IsSpecial(L)) Progress.NoteResult(Profile, L.id, true);
            if (loop.Phase == Phase.Won || !loop.CanRevive) TakeBack();
            bool daily = LevelLibrary.IsDaily(L), weekly = LevelLibrary.IsWeekly(L), special = daily || weekly;
            int coinsBefore = Profile.coins;
            // a level that goes on after the paid save ends twice: the second time counts only what was added since
            if (_countedLoop != loop) { _countedLoop = loop; _countedDates = _countedBroken = _countedGold = _countedPickups = 0; }
            int dates = loop.Dates - _countedDates, broken = loop.Broken - _countedBroken;
            int gold = loop.GoldBroken - _countedGold, pickups = loop.Pickups - _countedPickups;
            _countedDates = loop.Dates; _countedBroken = loop.Broken; _countedGold = loop.GoldBroken; _countedPickups = loop.Pickups;
            RollMissions();
            var missionsDone = Missions.Record(Profile, new MissionPlay
            {
                won = loop.Phase == Phase.Won, practice = loop.Options.practice, daily = daily,
                special = Progress.IsSpecial(loop.Gear), stars = loop.Stars, broken = broken,
                gold = gold, pickups = pickups, itemsUsed = Session.ItemsUsed,
            });
            if (missionsDone.Count > 0) MissionsDone(missionsDone, 0f);
            // a win adds points to دوري الحواري (update 1.7)
            var play = new MissionPlay
            {
                won = loop.Phase == Phase.Won, practice = loop.Options.practice, daily = daily,
                stars = loop.Stars,
            };
            if (!L.endless)
            {
                _leaguePoints = League.Score(Profile, DateTime.Now, League.PointsFor(play));
            }
            if (L.endless)
            {
                // «بلا نهاية» ends only when the goat eats: the turns lasted are the score
                int turns = loop.Turn - 1;
                bool best = Endless.Record(Profile, turns, loop.Score);
                int coins = Progress.RecordLoss(Profile, dates);
                Save();
                Cards.EndlessOver(this, loop, turns, best, coins);
                CheckAchievements(1.5f);
                return;
            }
            if (loop.Phase == Phase.Won && loop.Options.practice)
            {
                Progress.RecordPractice(Profile, dates);
                Save();
                Cards.PracticeWin(this, L, loop, coinsBefore, Profile.coins);
                CheckAchievements(2.4f);
                return;
            }
            if (loop.Phase == Phase.Won)
            {
                int before = Progress.HighestBeaten(Profile);
                var r = Progress.RecordWin(Profile, L.id, loop.Stars, loop.FinalScore, dates, DateTime.Now);
                if (Session.ItemsUsed == 0) Profile.cleanWins++;
                List<Reward> extra = daily ? Progress.RecordDailyWin(Profile, DateTime.Now) : null;
                Progress.WeeklyResult? week = null;
                if (weekly)
                {
                    var w = Progress.RecordWeekly(Profile, DateTime.Now, loop.FinalScore);
                    week = w;
                    extra = w.prize;
                }
                Gear? gear = !special && r.firstClear && L.id > before ? Progress.GearUnlockedBy(L.id) : null;
                if (gear == Gear.Football) gear = null;          // the football arrives with its own scene at level 4
                // the map plays this win out next time it shows: new stars fly up, a first clear moves the kid on
                if (!special && (loop.Stars > r.oldStars || r.firstClear))
                {
                    var c = new MapScreen.Celebration { level = L.id, oldStars = r.oldStars, newStars = Mathf.Max(r.oldStars, loop.Stars), advance = r.firstClear && L.id > before };
                    // won again before going back to the map: the first win's stars and the kid's step on are still to be shown
                    if (_celebration != null && _celebration.level == L.id)
                    {
                        c.oldStars = Mathf.Min(c.oldStars, _celebration.oldStars);
                        c.newStars = Mathf.Max(c.newStars, _celebration.newStars);
                        c.advance |= _celebration.advance;
                    }
                    _celebration = c;
                }
                if (Session.CatchRoundCaught > 0)
                {
                    // «جولة اللقط»: every date caught in the rain is a date in the bag
                    Profile.coins += Session.CatchRoundCaught;
                    Profile.dates += Session.CatchRoundCaught;
                }
                Save();
                Cards.Win(this, L, loop, r, extra, gear, special, week, coinsBefore, Profile.coins);
                CheckAchievements(2.6f);
            }
            else
            {
                int coins = Progress.RecordLoss(Profile, dates);
                Save();
                Cards.Lose(this, L, loop, coins, special);
                CheckAchievements(1.5f);
            }
        }

        void MaybeChestHint()
        {
            if (Progress.ChestReady(Profile)) Ui.Toast("سلة النجوم مليانة! افتحها فوق");
        }

        // ------------------------------------------------------------------ settings and saving

        public void ApplySettings()
        {
            _sound.SfxOn = Profile.sfx;
            _sound.HapticsOn = Profile.haptics;
            BoardView.LessMotion = Profile.lessMotion;
            _sound.SetMusic(Profile.music);
            Save();
        }

        public void ToggleAllSound()
        {
            bool on = !(Profile.sfx || Profile.music);
            Profile.sfx = on;
            Profile.music = on;
            ApplySettings();
        }

        /// <summary>True when the save is on the phone.</summary>
        public bool Save()
        {
            if (_cloud == null || _cloud.Settled) Profile.savedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool kept = ProfileStore.Save(Profile);
            _cloud?.Saved();
            return kept;
        }

        /// <summary>
        /// The whole game without ads, for good: bought, brought back on a new phone, or the testers' free unlock. True once
        /// it is in the save. The store can call this at any moment (Purchases), so it only opens; it changes no page.
        /// </summary>
        public bool OpenFullGame()
        {
            bool news = !Profile.allLevels;
            Profile.allLevels = true;
            bool kept = Save();
            if (news)
            {
                RefreshMap();
                Ui.Toast("كل المراحل مفتوحة لك. استمتع!");
            }
            return kept;
        }

        /// <summary>The cloud copy brought progress from another phone: keep it, and show it.</summary>
        void OnCloudMerged()
        {
            ProfileStore.Save(Profile);
            if (_page != Page.Play) Session.Dress(Profile);
            RefreshMap();
        }

        /// <summary>From AlhaqCloud.mm: another device changed the iCloud copy.</summary>
        public void OnCloudChanged(string unused) => _cloud?.ChangedElsewhere();

        /// <summary>Start over with a fresh save (used by the test tools).</summary>
        public void ResetProgress()
        {
            ProfileStore.Wipe();
            Profile = new Profile();
            Save();
            ApplySettings();
            Session.Dress(Profile);
            RefreshMap();
        }

        void OnApplicationPause(bool paused)
        {
            if (Profile == null) return;
            if (!paused)
            {
                Notifications.Clear();                                    // back in front: no reminder waiting
                Purchases.Refresh();                                      // the internet may be back too
                // left open overnight on the map: today's missions, gift and challenge instead of yesterday's
                string today = Progress.DayKey(DateTime.Now);
                if (_day != today && _page == Page.Map && !Ui.HasPopup && !Loader.Busy && !_map.Celebrating) { _day = today; RollMissions(); RefreshMap(); }
                return;
            }
            Save();
            Notifications.Schedule(Profile, DateTime.Now);
            _cloud?.Flush();
#if !UNITY_EDITOR
            // a phone call or the home button pauses the level (the Editor losing focus does not)
            if (_page == Page.Play && Session.Loop != null && Session.Loop.Phase != Phase.Won && Session.Loop.Phase != Phase.Lost && !Ui.HasPopup) Pause();
#endif
        }

        void OnApplicationQuit()
        {
            if (Profile == null) return;
            Save();
            Notifications.Schedule(Profile, DateTime.Now);
        }

        /// <summary>
        /// Once the first levels are behind him, on the map with nothing else open, the game asks (its own card first, then
        /// the system's) whether to remind him of the daily gift. Asked once; the settings can change it later.
        /// </summary>
        void MaybeAskReminders()
        {
            // not under the loading curtain or over the stars flying up: the question waits its turn
            if (_page != Page.Map || Ui.HasPopup || Loader.Busy || _map.Celebrating || Profile.notifyAsked || !Missions.Open(Profile)) return;
            Profile.notifyAsked = true;
            Save();
            Cards.AskReminders(this);
        }

        /// <summary>Where the save lives, for the settings card.</summary>
        public string CloudStatus => _cloud != null && _cloud.Active
            ? (Application.platform == RuntimePlatform.IPhonePlayer ? "تقدمك محفوظ في iCloud" : "تقدمك محفوظ في Google Play Games")
            : "تقدمك محفوظ على هذا الجوال";

        /// <summary>Try a piece from the shop in the next level (Progress.StartTrial), then come back to the map's level card.</summary>
        public void TryInLevel(Look look)
        {
            int beaten = Progress.HighestBeaten(Profile);
            // the first levels are the نبّاطة's own: before level 4 there is no level to try a piece in
            if (beaten < 3) { Ui.Toast("تجرّب القطع بعد " + Ar.Level(3)); return; }
            if (!Progress.StartTrial(Profile, look)) return;
            Save();
            Session.Dress(Profile);
            ShowMap();
            int next = Math.Min(beaten + 1, Profile.MaxLevel);        // 4 or later: a level with the football and the weapons
            if (!Progress.IsOpen(Profile, next) && beaten >= 4) next = beaten;      // the next one is not open: a replay of the last
            OpenLevelCard(next);
            Ui.Toast("تجربة: " + look.name, 2.2f);
        }

        /// <summary>Turn reminders on (asking the system first) or off.</summary>
        public void SetReminders(bool on, Action<bool> done = null)
        {
            if (!on) { Profile.notify = false; Save(); done?.Invoke(false); return; }
            StartCoroutine(Notifications.Ask(ok =>
            {
                Profile.notify = ok;
                Save();
                if (!ok) Ui.Toast("التنبيهات مقفلة من إعدادات الجوال");
                done?.Invoke(ok);
            }));
        }

        // ------------------------------------------------------------------ frame

        void Update()
        {
            if (_sound == null || Session == null) return;      // a script reload in Play mode drops non-serialized state
            float dt = Time.deltaTime;
            Anim.Tick(Time.unscaledDeltaTime);
            _sound.Tick(Time.unscaledDeltaTime);
            HandleBack();
            Session.Tick(dt);
            _hud.Tick();
            _title.Tick(dt);
            _map.Tick();
            _cloud?.Tick(_page != Page.Play);
            Ads.Tick(Profile.allLevels);
            MaybeAskReminders();
#if UNITY_EDITOR
            EditorTick?.Invoke();
#endif
        }

#if UNITY_EDITOR
        public ShopScreen ShopForShots => _shop;
        /// <summary>The picture script (Editor/Shots) runs off the game's own frames: in batch mode the editor's update may not tick.</summary>
        public static System.Action EditorTick;
#endif

        /// <summary>Android back (Escape in the editor): close the top card, pause the level, or step back a page.</summary>
        void HandleBack()
        {
            var k = Keyboard.current;
            if (k == null || !k.escapeKey.wasPressedThisFrame) return;
            if (Loader.Busy || _page == Page.Map && _map.Celebrating) return;       // the page is changing: nothing to step back from yet
            if (Ui.HasPopup)
            {
                var top = Ui.TopPopup;
                // exactly what the card's own X does (resume the level, answer «no», show the next card)
                if (top.userData is Action close) close();
                return;
            }
            switch (_page)
            {
                case Page.Play: Pause(); break;
                case Page.Shop: ShowMap(); break;
                case Page.Map: ShowTitle(); break;
                default:
                    if (Time.unscaledTime - _exitAt < 2.5f) { Application.Quit(); break; }
                    _exitAt = Time.unscaledTime;
                    Ui.Toast("اضغط رجوع مرة ثانية للخروج");
                    break;
            }
        }
    }

    /// <summary>Run at the display's refresh rate (120 Hz where the screen allows it); mobile defaults to 30 otherwise.</summary>
    public static class FrameRate
    {
        public static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            int hz = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            Application.targetFrameRate = hz >= 60 ? hz : 60;
        }
    }
}
