using System;
using Alhaq.Core;
using Alhaq.Game.Meta;
using Alhaq.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Alhaq.Game.Play
{
    /// <summary>
    /// One level in play: the board, balls, kid, goat and scenery in world space, driven by the core TurnLoop.
    /// Touch anywhere and drag down to aim (like pulling back the نبّاطة, the kick goes the opposite way), release to
    /// kick. Items that need a target wait for a tap on the board.
    /// </summary>
    public sealed class PlaySession
    {
        public TurnLoop Loop { get; private set; }
        public LevelData Level => Loop?.Level;
        public float Speed { get; private set; } = 1f;
        public Item? Targeting { get; private set; }
        bool _paused;
        /// <summary>The level stands still. An aim under way is let go: the finger's release would never be seen.</summary>
        public bool Paused
        {
            get => _paused;
            set
            {
                if (value && !_paused) DropAim();
                _paused = value;
            }
        }
        public bool Active => _root.gameObject.activeSelf;
        /// <summary>The تسريع toggle: switched on while the balls fly, it runs this kick at x2 and goes off again when they are all back.</summary>
        public bool FastOn { get; private set; }
        /// <summary>The balls are flying fast right now.</summary>
        public bool Fast => Speed > 1f;
        /// <summary>The lowest dates are one row above the goat: the next drop can lose the level.</summary>
        public bool Danger { get; private set; }
        public event Action<bool> DangerChanged;

        public event Action Ended;              // won or lost (after the little celebration or the goat's chomp)
        public event Action TurnEnded;
        public event Action<Praise> Praised;
        public event Action<Item> ItemUsed;
        public event Action<int, string> ComboReached;   // tier 1–3 and the kid's line, while the balls still fly
        public event Action<string> KidSaid;             // win and lose lines
        /// <summary>This level's wind (Weather): +1 to the right, -1 to the left, 0 calm.</summary>
        public float Wind => _scenery.Wind;
        public event Action<string, float> GoatSaid;     // the goat's teasing (update 1.7): her line and where she is (board x)

        // the goat's rivalry (update 1.7): she laughs at a turn that dropped nothing, jumps when the row nearest her is
        // cleared, and smacks her lips when the dates come close. Not every time, so she stays funny.
        static readonly string[] GoatLaughs = { "ماااع! فاتتك", "ههههه ماع", "ولا وحدة؟ ماع!" };
        static readonly string[] GoatStartled = { "ماع؟! وين راح؟", "يا ويلي! ماع", "ماااع!!" };
        static readonly string[] GoatHungry = { "يمّي… قرّب التمر", "ماع ماع! جوعانة", "شوي بس وأوصله" };
        readonly System.Collections.Generic.HashSet<int> _nearRow = new System.Collections.Generic.HashSet<int>();
        int _goatQuiet;                                   // turns before she may tease again
        static readonly System.Random GoatRng = new System.Random();

        void GoatLine(string[] set, string sound, float pitch)
        {
            GoatSaid?.Invoke(set[GoatRng.Next(set.Length)], _goat.X);
            Sound.I?.Play(sound, 0.8f, pitch, 0.2f);
            _goatQuiet = 2;
        }
        public event Action GoldenSaved;                 // the golden goat ate the row that reached her
        public event Action<float, int> CatchRound;      // «جولة اللقط» (update 1.7): seconds left (-1 when it is over) and dates caught
        /// <summary>Items used in this level so far (a level won with none counts for «على الطبيعة»).</summary>
        public int ItemsUsed { get; private set; }

        readonly Combo _combo = new Combo();
        float _hitStop;                                  // seconds of freeze left after the kick's biggest combo
        public Combo CurrentCombo => _combo;
        public float KidX => _kid.X;
        /// <summary>Where the goat stands along the bottom (board units), for the tip that points at her.</summary>
        public float GoatX => _goat.X;
        /// <summary>The goal box in the top bar (board units), where the sparks of broken bunches fly; and one arriving.</summary>
        public Vector2 GoalAt = new Vector2(195f, 40f);
        public event Action SparkLanded;
        /// <summary>A finger is down for an aim: no tip pops up under it.</summary>
        public bool Pulling => _pulling;

        readonly Transform _root;
        readonly GameRules _rules;
        readonly UiRoot _ui;
        readonly Scenery _scenery;
        readonly BoardView _board;
        readonly BallsView _balls;
        readonly KidView _kid;
        readonly GoatView _goat;
        readonly Fx _fx;
        Camera _cam;
        bool _aiming, _pressBlocked;
        Vec2 _aimDir;
        Vec2? _lastDir;              // the previous kick's direction, drawn faintly while aiming the next one
        float _endDelay = -1f;
        int _lastTick;
        // aiming: touch anywhere and drag down to pull back like the نبّاطة; the kick goes the opposite way
        Vec2 _pullStart;             // where the finger came down (board units)
        bool _pulling;               // the finger is down for an aim
        const float PullDeadZone = 22f;   // a shorter pull (or one bringing the finger back to where it started) is no kick
        const float FullPull = 150f;      // this much past the dead zone is a fully stretched band (the kid's quiver, the band's colour)
        // Aim feel: a finger's angle jitters a little (a pixel of touch noise is most of a degree on a short pull), and the
        // finger rolls as it lifts. A One Euro filter (Casiez, Roussel & Vogel, CHI 2012) steadies the aim while the
        // finger rests and lets it follow at once when it sweeps; the kick takes the aim from just before the finger lifted.
        double _aimAng, _aimVel;
        float _aimAt;
        readonly Vec2[] _aimHist = new Vec2[8];
        readonly float[] _aimHistT = new float[8];
        int _aimHistN, _aimHistI;
        float _gruntAt = -10f;            // the kid's ready grunt: at most once every few seconds

        public PlaySession(Transform parent, GameRules rules, UiRoot ui)
        {
            _rules = rules;
            _ui = ui;
            _root = new GameObject("Play").transform;
            _root.SetParent(parent, false);
            _scenery = new Scenery(_root, rules);
            _board = new BoardView(_root);
            _balls = new BallsView(_root);
            _goat = new GoatView(_root);
            _kid = new KidView(_root, rules);
            _balls.Pocketed += _kid.BagBump;
            _fx = new Fx(_root);
            _fx.DateCaught += gold =>
            {
                _kid.Caught();
                Sound.I?.Play("date_catch", gold ? 0.8f : 0.55f, UnityEngine.Random.Range(0.95f, 1.12f), 0.03f);
                if (InCatchRound) { _roundCaught += gold ? 3 : 1; CatchRound?.Invoke(Mathf.Max(0f, CatchRoundTime - _roundT), _roundCaught); }
            };
            _cam = Camera.main;
        }

        // ------------------------------------------------------------------ the kid catching dates

        const float KidRun = 330f, KidWalk = 220f, KidDash = 760f;
        bool _rushHome;              // the player wants to aim: dates fly in and the kid dashes back to the ball
        int _datesAtKick;            // the level's date count when the kick started (for the «+N» over his head)

        /// <summary>Every ball of this kick has left his foot (until then he stays and kicks).</summary>
        bool AllKicked => Loop.Sim.Time >= (Loop.Sim.Count - 1) * _rules.StreamGap + 0.12;

        /// <summary>
        /// Port Plan "Catching dates": dates fall from broken bunches; once every ball is kicked the kid runs under them
        /// holding his thobe up, picks up what landed, and walks back to where the first ball came down.
        /// </summary>
        void DriveKid()
        {
            if (InCatchRound) { DriveRound(); return; }
            var phase = Loop.Phase;
            bool flying = phase == Phase.Flying, aim = phase == Phase.Aim;
            bool canCatch = (flying && AllKicked) || aim;
            _fx.PouchX = canCatch ? _kid.PouchX : float.NaN;
            _fx.HomeX = _kid.PouchX;
            if (!canCatch)
            {
                if (phase == Phase.Won || phase == Phase.Lost) { _kid.SetCatching(false); _kid.StopChase(); }
                return;
            }
            float home = (float)Loop.LaunchX;
            float offset = _kid.PouchX - _kid.X;
            if (aim && _rushHome)
            {
                _fx.CollectAll();
                _kid.SetCatching(_fx.AnyDates || _kid.Catching && Mathf.Abs(_kid.X - home) > 1f);
                if (Mathf.Abs(_kid.X - home) > 0.5f) _kid.Chase(home, KidDash);
                else if (!_fx.AnyDates) FinishCatch();
                return;
            }
            if (_fx.NextDate(_kid.PouchX, KidRun, out float tx))
            {
                _kid.SetCatching(true);
                _kid.Chase(tx - offset, KidRun);
                return;
            }
            if (aim)
            {
                if (Mathf.Abs(_kid.X - home) > 0.5f) _kid.Chase(home, KidWalk);
                else if (_kid.Catching) FinishCatch();
            }
            else
            {
                // balls still in the air: drift over to where the first one came down
                double first = Loop.Sim.FirstLandX;
                if (!double.IsNaN(first) && Mathf.Abs(_kid.X - (float)first) > 0.5f) _kid.Chase((float)first, KidWalk * 0.6f);
            }
        }

        // ------------------------------------------------------------------ «جولة اللقط» (update 1.7)

        /// <summary>
        /// The catching round after a boss is beaten: for 15 seconds dates rain from the palms and the player drags the
        /// kid left and right to catch them in his thobe (a golden one counts 3). The dates caught are paid as coins.
        /// </summary>
        public const float CatchRoundTime = 15f;
        float _roundT = -1f, _roundSpawn, _roundTargetX = float.NaN;
        int _roundCaught;
        bool _roundDone;
        public bool InCatchRound => _roundT >= 0f;
        public int CatchRoundCaught => _roundCaught;

        bool WantsCatchRound => Loop.Phase == Phase.Won && Loop.Level.boss && !Loop.Options.practice && !_roundDone;

        void StartCatchRound()
        {
            HideFriend();
            _roundT = 0f;
            _roundSpawn = 0.6f;
            _roundCaught = 0;
            _roundTargetX = float.NaN;
            _fx.Clear();
            _fx.LoseLanded = true;
            _kid.SetCatching(true);
            Sound.I?.Play("unlock");
            CatchRound?.Invoke(CatchRoundTime, 0);
        }

        void TickCatchRound(float dt)
        {
            _roundT += dt;
            float left = CatchRoundTime - _roundT;
            if (left > 0f)
            {
                // the rain gets heavier as the time runs out
                _roundSpawn -= dt;
                if (_roundSpawn <= 0f)
                {
                    _roundSpawn = Mathf.Lerp(0.42f, 0.22f, _roundT / CatchRoundTime);
                    float x = UnityEngine.Random.Range(40f, 350f);
                    _fx.Dates(new Vec2(x, UnityEngine.Random.Range(30f, 90f)), 1, UnityEngine.Random.value < 0.1f);
                }
                CatchRound?.Invoke(left, _roundCaught);
            }
            else if (!_fx.AnyDates || left < -3f)
            {
                // over (the last dates have landed or been caught), then the win card
                _fx.LoseLanded = false;
                _roundT = -1f;
                _roundDone = true;
                _kid.SetCatching(false);
                _kid.StopChase();
                _kid.Cheer();
                CatchRound?.Invoke(-1f, _roundCaught);
                _endDelay = 1.9f;
                CallFriend();
            }
        }

        void DriveRound()
        {
            _fx.PouchX = _kid.PouchX;
            _fx.HomeX = _kid.PouchX;
            _kid.SetCatching(true);
            if (float.IsNaN(_roundTargetX)) return;
            float offset = _kid.PouchX - _kid.X;
            float x = Mathf.Clamp(_roundTargetX - offset, 30f, 360f);
            if (Mathf.Abs(_kid.X - x) > 0.5f) _kid.Chase(x, KidDash * 0.75f);
        }

        /// <summary>Back at the ball with a full thobe: «+N» over his head.</summary>
        void FinishCatch()
        {
            _kid.SetCatching(false);
            int n = Loop.Dates - _datesAtKick;
            _datesAtKick = Loop.Dates;
            _kid.EmptyPouch();
            if (n <= 0) return;
            _fx.Float(new Vector2(_kid.BodyX, 584f), "+" + Ar.Digits(n), new Color(1f, 0.83f, 0.25f));   // over his head
            Sound.I?.Play("coin", 0.5f, 1.1f);
        }

        public void SetVisible(bool on)
        {
            if (!on) EndFinale();
            _root.gameObject.SetActive(on);
        }

        /// <summary>The kid's look from the profile (thobe, headwear, glasses, haircut).</summary>
        public void Dress(Profile p)
        {
            _kid.Dress(p);
            _dressed = p;
            KidLines.Roya = p.IsRoya;
            Sound.VoicePitch = p.IsRoya ? Sound.RoyaVoice : Sound.KidVoice;
            BallsView.FootballSkin = BallsView.SkinSprite(p.ball);
            BallsView.FootballLook = p.ball;
            _chosenWeapon = p.weapon == Weapon.Bow && !p.HasBow ? Weapon.Sling : p.weapon;
            _chosenSling = p.WeaponLook(Weapon.Sling);
            _chosenBow = p.WeaponLook(Weapon.Bow);
            _chosenAmmo = p.ammo;
        }

        Weapon _chosenWeapon = Weapon.Sling;
        string _chosenSling = Looks.DefaultWeapon, _chosenBow = Looks.DefaultWeapon, _chosenAmmo = Looks.DefaultAmmo;   // the نبّاطة, the bow and the حصى style (looks only)
        /// <summary>What this level is shot with: the نبّاطة in levels 1–3, the player's choice after (looks only).</summary>
        public Weapon Weapon { get; private set; } = Weapon.Sling;
        /// <summary>The نبّاطة or the bow: the shots leave his hands (حصى or arrows), not his foot.</summary>
        bool Sling => Weapon != Weapon.Ball;
        string WeaponLook => Weapon == Weapon.Bow ? _chosenBow : _chosenSling;

        /// <summary>Show the world without a level, behind the title screen.</summary>
        public void ShowScenery(int world)
        {
            SetVisible(true);
            _scenery.Build(new LevelData { id = 1, world = world });
            _board.Build(new Board(_rules), Gear.Football);
            _balls.Prepare(0);
            HideFriend();
            _kid.Hide();
            _goat.Hide();
            _fx.Clear();
            Loop = null;
        }

        public void Begin(LevelData level, PlayOptions options)
        {
            Begin(new TurnLoop(_rules, level, options));
        }

        /// <summary>Start a level, or go on with one that was kept in the middle (SavedRun).</summary>
        public void Begin(TurnLoop loop, int itemsUsed = 0)
        {
            SetVisible(true);
            HideFriend();
            var level = loop.Level;
            var options = loop.Options;
            Loop = loop;
            Loop.RowsMoved += OnRowsMoved;
            Loop.TurnEnded += OnTurnEnded;
            _scenery.Build(level, options.sky > 0 ? (Theme)(options.sky - 1) : (Theme?)null);
            Weapon = GearRules.WeaponFor(Loop.Gear, _chosenWeapon);
            _board.Build(Loop.Board, Sling ? Gear.Pebbles : Loop.Gear, level.world);      // the +1 pickups show what he shoots
            _board.ShowNets(Loop.Netted);
            _scenery.OnRowsMoved(Loop.Board, true);
            _balls.SetGear(Loop.Gear, Weapon, WeaponLook, _chosenAmmo);
            _balls.Prepare(Loop.Balls);
            _balls.Ready(Loop.LaunchX);
            _kid.Begin(Loop.LaunchX, Weapon, WeaponLook, _chosenAmmo, Loop.Gear);
            _kid.SetBalls(Loop.Balls);
            _goat.Begin(Loop.Board, _rules, Loop.LaunchX);
            _goat.SetGolden(loop.GoldenGoat, true);
            _fx.Clear();
            ItemsUsed = itemsUsed;
            _bites.Clear();
            EndFinale();
            _finaleDone = false;
            _hitStop = 0f;
            _itemLock = 0f;
            _goatQuiet = 0;
            _nearRow.Clear();
            Targeting = null;
            Paused = false;
            _aiming = false;
            _pulling = false;
            _kid.HidePull();
            _pressBlocked = true;          // the tap that pressed العب must not aim
            _endDelay = -1f;
            _roundT = -1f;
            _roundDone = false;
            _roundCaught = 0;
            _fx.LoseLanded = false;
            _lastDir = null;
            _kid.HideGhost();
            _rushHome = false;
            _datesAtKick = Loop.Dates;
            SetDanger(false, true);
            RecheckDanger();
            Sound.I?.Music(level.boss ? "boss" : "play", level.id);   // a new level picks a new track
            Sound.I?.Ambience(_scenery.AmbienceClip);
        }

        void DropAim()
        {
            if (_aiming || _pulling) { _kid.HidePull(); _kid.HideGuide(); }
            _aiming = false;
            _pulling = false;
            _pressBlocked = true;          // until the next touch: the tap that closes the pause card must not aim or use an item
        }

        void SetDanger(bool on, bool quiet = false)
        {
            if (on == Danger) return;
            Danger = on;
            if (on && !quiet)
            {
                Sound.I?.PlayLater("voice_nv_gasp", 0.35f, 1f);
                Sound.I?.Buzz(25);
            }
            DangerChanged?.Invoke(on);
        }

#if UNITY_EDITOR
        /// <summary>The picture script (Editor/Shots) moved the rows by hand: draw them and let the goat see them.</summary>
        public void Debugged()
        {
            _board.OnRowsMoved(Loop);
            _goat.Update(Loop.Board, Loop.LaunchX, false);
            RecheckDanger();
        }
#endif

        public void Restart() => Begin(Loop.Level, Loop.Options);

        void OnRowsMoved()
        {
            _board.OnRowsMoved(Loop);
            foreach (var b in Loop.GoldenEaten) _board.Hold(b.Id);       // they go when the golden goat's bite reaches them
            _scenery.OnRowsMoved(Loop.Board, false);
            if (Loop.Netted.Count > 0)
            {
                _scenery.ThrowNets(Loop.Netted, _board.NetLands);
                Sound.I?.Play("boss_nets");
            }
            else Sound.I?.Play("rows_down", 0.6f);
            if (Loop.BossActed)
            {
                // the region boss's move (Bosses): a sound of its own and a little shake
                switch (Loop.Boss)
                {
                    case BossMove.Cart: Sound.I?.Play("bike_bell"); _board.Shake(0.5f); break;
                    case BossMove.Rocks: Sound.I?.Play("bounce_block"); _board.Shake(0.9f); break;
                    case BossMove.Towers: Sound.I?.Play("lizard_shield", 0.7f); break;
                    case BossMove.Spring: Sound.I?.Play("bird_chirp"); break;
                }
            }
        }

        void OnTurnEnded()
        {
            _rushHome = false;
            _balls.Gather(Loop.LaunchX, Loop.Balls);
            _kid.SetBalls(Loop.Balls);                       // DriveKid walks him back once the dates are caught
            _goat.Update(Loop.Board, Loop.LaunchX, Loop.Phase == Phase.Lost);
            if (Loop.Phase == Phase.Aim) GoatReacts();
            SetDanger(Loop.Phase == Phase.Aim && Loop.Board.LowestRow >= _rules.GoatRow - 1);
            if (Loop.LastPraise != Praise.None) Praised?.Invoke(Loop.LastPraise);
            if (Loop.Phase == Phase.Won)
            {
                _kid.Cheer();
                _fx.Confetti();
                _endDelay = WantsCatchRound ? 1.3f : 2.1f;                            // time for the other kid to run in and jump along
                CallFriend();
                Sound.I?.Play("win");
                Say(KidLines.Pick(KidLines.Win), 0.25f);
            }
            else if (Loop.Phase == Phase.Lost)
            {
                _kid.Shock();
                _endDelay = 2.8f;                            // the goat reaches, bites and chews before the card
                Sound.I?.Buzz(60);
                Say(KidLines.Pick(KidLines.Lose), 0.1f);
                var bunch = BunchAtGoat();
                if (bunch != null)
                {
                    int id = bunch.Id;
                    Vec2 at = bunch.Centre;
                    _goat.Eat(at, () => { _board.Bite(id); _fx.Sparkle(at, 6); });
                }
                else Sound.I?.Play("goat_eat");
            }
            if (Loop.GoldenEaten.Count > 0) GoldenFeast();
            TurnEnded?.Invoke();
        }

        void GoatReacts()
        {
            bool cleared = _nearRow.Count > 0;
            foreach (int id in _nearRow) { var b = Loop.Board.Find(id); if (b != null && b.Alive) { cleared = false; break; } }
            _nearRow.Clear();
            if (cleared) { _goat.Startle(); GoatLine(GoatStartled, "goat_bleat_excited", 1.25f); return; }   // always: it is the player's win
            if (_goatQuiet > 0) { _goatQuiet--; return; }
            if (Loop.Sim.Breaks == 0 && GoatRng.NextDouble() < 0.7) { _goat.Gloat(); GoatLine(GoatLaughs, "goat_bleat_calm", 1.1f); return; }
            if (!Danger && Loop.Board.LowestRow >= _rules.GoatRow - 1) GoatLine(GoatHungry, "goat_bleat_excited", 0.95f);
        }

        // ------------------------------------------------------------------ the golden goat

        readonly System.Collections.Generic.List<(float wait, int id, Vec2 at)> _bites = new System.Collections.Generic.List<(float, int, Vec2)>();

        /// <summary>The golden goat saves the level: she stretches to the row that reached her and eats it, one bunch after another.</summary>
        void GoldenFeast()
        {
            var eaten = new System.Collections.Generic.List<Block>(Loop.GoldenEaten);
            eaten.Sort((a, b) => Math.Abs(a.Centre.X - _goat.X).CompareTo(Math.Abs(b.Centre.X - _goat.X)));
            Vec2 at = eaten[0].Centre;
            _goat.Feast(at, () =>
            {
                for (int i = 0; i < eaten.Count; i++) _bites.Add((0.07f * i, eaten[i].Id, eaten[i].Centre));
            }, null);
            _kid.Cheer();
            Say(KidLines.Golden, 0.5f);
            Sound.I?.Buzz(30);
            _ui.Toast("العنز الذهبية أكلت الصف وأنقذتك!", 2.6f);
            GoldenSaved?.Invoke();
        }

        void TickBites(float dt)
        {
            for (int i = _bites.Count - 1; i >= 0; i--)
            {
                var b = _bites[i];
                b.wait -= dt;
                if (b.wait > 0f) { _bites[i] = b; continue; }
                _bites.RemoveAt(i);
                _board.Bite(b.id);
                _fx.Sparkle(b.at, 7);
                Sound.I?.Play("break_gold", 0.5f, UnityEngine.Random.Range(1f, 1.15f), 0.02f);
            }
        }

        // ------------------------------------------------------------------ the last block: slow motion and a camera push-in

        float _finaleT = -1f;
        bool _finaleDone;
        Vector2 _finaleAt;
        const float FinaleIn = 0.07f, FinaleHold = 0.6f, FinaleOut = 0.45f;

        void StartFinale(Vec2 at)
        {
            _finaleT = 0f;
            _finaleDone = true;
            _finaleAt = new Vector2((float)at.X, (float)at.Y);
            Sound.I?.Play("slowmo", 0.9f);
            Sound.I?.PlayLater("crowd_ooh", 0.15f, 0.7f);
            Sound.I?.Buzz(35);
        }

        // ------------------------------------------------------------------ the win: the other kid runs in and they jump together

        // (drawn by the HUD as a KidPortrait, FriendX and FriendJump: a second KidView lost its head and hair in the pictures
        // taken on GitHub)
        Profile _dressed;
        float _friendFrom, _friendTo, _friendT = -1f;
        const float FriendRun = 0.75f;

        /// <summary>The middle of the kid who ran in to cheer (board units), or NaN while there is none.</summary>
        public float FriendX => _friendT < 0f ? float.NaN : Mathf.Lerp(_friendFrom, _friendTo, Ease.OutQuad(Mathf.Clamp01(_friendT / FriendRun)));
        /// <summary>How high that kid is off the ground: little hops on the run, then jumping.</summary>
        public float FriendJump => _friendT < 0f ? 0f : _friendT < FriendRun ? Mathf.Abs(Mathf.Sin(_friendT * 14f)) * 5f : Mathf.Abs(Mathf.Sin((_friendT - FriendRun) * 7f)) * 14f;

        void CallFriend()
        {
            if (_dressed == null || WantsCatchRound) return;
            float me = _kid.BodyX;
            float side = _goat.X > 195f ? -1f : 1f;          // away from the goat, if there is room
            if (me + side * 84f < 34f || me + side * 84f > 356f) side = -side;
            _friendTo = me + side * 84f;
            _friendFrom = side < 0f ? -60f : 450f;
            _friendT = 0f;
        }

        void HideFriend() => _friendT = -1f;

        void TickFriend(float dt) { if (_friendT >= 0f) _friendT += dt; }

        void EndFinale()
        {
            _finaleT = -1f;
            CameraFit.Zoom = 1f;
            CameraFit.Lean = Vector2.zero;
        }

        /// <summary>How fast the world runs during the finale: down to a fifth, held, then back to full speed.</summary>
        float FinaleWarp()
        {
            if (_finaleT < 0f) return 1f;
            float t = _finaleT;
            if (t < FinaleIn) return Mathf.Lerp(1f, 0.2f, t / FinaleIn);
            if (t < FinaleIn + FinaleHold) return 0.2f;
            if (t < FinaleIn + FinaleHold + FinaleOut) return Mathf.Lerp(0.2f, 1f, Ease.InOutQuad((t - FinaleIn - FinaleHold) / FinaleOut));
            return 1f;
        }

        void TickFinale(float dt)
        {
            if (_finaleT < 0f) return;
            _finaleT += dt;
            float t = _finaleT, end = FinaleIn + FinaleHold + FinaleOut + 0.1f;
            float push = t < 0.16f ? Ease.OutCubic(t / 0.16f) : t < FinaleIn + FinaleHold ? 1f : 1f - Ease.InOutQuad(Mathf.Clamp01((t - FinaleIn - FinaleHold) / (FinaleOut + 0.1f)));
            CameraFit.Zoom = 1f + (BoardView.LessMotion ? 0.04f : 0.14f) * push;
            Vector3 w = BoardSpace.ToWorld(_finaleAt.x, _finaleAt.y, 0f);
            CameraFit.Lean = new Vector2(w.x, w.y) * ((BoardView.LessMotion ? 0.08f : 0.14f) * push);
            if (t >= end) EndFinale();
        }

        /// <summary>Where the kid looks: the balls in the air, along the aim, into his thobe, up when he wins, at the goat when he loses.</summary>
        Vector2? LookTarget()
        {
            // catching: his eyes are on the date he is waiting for
            if (_kid.Catching && (Loop.Phase == Phase.Flying || Loop.Phase == Phase.Aim) && !_aiming && _fx.LowestFalling(out Vector2 date)) return date;
            switch (Loop.Phase)
            {
                case Phase.Flying:
                {
                    Vector2 sum = Vector2.zero;
                    int n = 0;
                    for (int i = 0; i < Loop.Sim.Count; i++)
                    {
                        var b = Loop.Sim.Ball(i);
                        if (!b.Launched || b.Landed) continue;
                        sum += new Vector2((float)b.Pos.X, (float)b.Pos.Y);
                        n++;
                    }
                    if (n > 0) return sum / n;
                    return _kid.Catching ? new Vector2(_kid.PouchX, 760f) : (Vector2?)null;
                }
                case Phase.Aim:
                    if (_aiming) return new Vector2((float)(Loop.LaunchX + _aimDir.X * 220), (float)(_rules.LaunchY + _aimDir.Y * 220));
                    if (_kid.Catching) return new Vector2(_kid.PouchX, 760f);
                    return null;
                case Phase.Won: return new Vector2(_kid.X, 300f);
                default: return new Vector2(_goat.X, 640f);
            }
        }

        /// <summary>The date bunch that reached the goat's row, the one nearest to her.</summary>
        Block BunchAtGoat()
        {
            Block best = null;
            double bestD = double.MaxValue;
            foreach (var b in Loop.Board.Blocks)
            {
                if (!b.Alive || !b.Solid || b.Row < _rules.GoatRow) continue;
                double d = Math.Abs(b.Centre.X - _goat.X);
                if (d < bestD) { bestD = d; best = b; }
            }
            return best;
        }

        void Say(KidLines.Line line, float delay)
        {
            KidSaid?.Invoke(KidLines.TextOf(line));
            Sound.I?.PlayLater(line.clip, delay, 1f);
        }

        /// <summary>The kick so far crossed a combo tier: the kid gets more excited with each one.</summary>
        void OnCombo(int tier)
        {
            var line = KidLines.Pick(KidLines.ByTier[tier - 1]);
            Sound.I?.Play("combo_" + tier, 0.9f);
            Sound.I?.PlayLater(line.clip, 0.08f, 1f);
            // the crowd stays under the kid's line (it lands at the same moment), so his words come through
            if (tier >= 3) Sound.I?.PlayLater("crowd_cheer", 0.15f, 0.55f);
            else if (tier == 2) Sound.I?.PlayLater("crowd_ooh", 0.1f, 0.45f);
            _kid.Excite(tier);
            _fx.KidStars(_kid.X, tier);
            if (tier >= 2) _board.Shake(0.25f * tier);
            if (tier >= 3) _fx.Confetti(40);
            // the biggest moment of a kick lands heavy: the world holds still for a few frames
            if (tier >= 3 && !BoardView.LessMotion) _hitStop = 0.07f;
            if (tier >= 2) _goat.Sulk();
            Sound.I?.Buzz(10 * tier);
            ComboReached?.Invoke(tier, KidLines.TextOf(line));
        }

        /// <summary>Kick the stream in a direction (used by the finger and by the test tools).</summary>
        public bool Fire(Vec2 dir)
        {
            if (Loop == null || Loop.Phase != Phase.Aim || _itemLock > 0f) return false;
            // the kid kicks from the ball: anything still falling goes into his thobe on the way
            if (_kid.Catching) FinishCatch();
            _fx.CollectAll();
            _kid.SnapTo(Loop.LaunchX);
            _kid.SetCatching(false);
            _kid.EmptyPouch();
            _rushHome = false;
            _datesAtKick = Loop.Dates;
            _balls.Prepare(Loop.Balls);
            _combo.Reset();
            _kid.AimAt(Loop.LaunchPoint, BallSim.ClampAim(dir, _rules));      // the weapon points the way the shots go
            // the row nearest the goat now: if all of it goes this turn, she is startled
            _nearRow.Clear();
            int low = Loop.Board.LowestRow;
            if (low >= _rules.GoatRow - 2)
                foreach (var b in Loop.Board.Blocks) if (b.Alive && b.Solid && b.Row == low) _nearRow.Add(b.Id);
            if (!Loop.TryFire(dir)) return false;
            _lastDir = BallSim.ClampAim(dir, _rules);
            _kid.HideGhost();
            SetDanger(false, true);
            return true;
        }

        // ------------------------------------------------------------------ HUD actions

        public bool CanRecall => Loop != null && Loop.CanRecall;

        public void Recall()
        {
            if (!CanRecall) return;
            Loop.Recall();
            Sound.I?.Play("recall");
        }

        /// <summary>
        /// تسريع, an on/off toggle (x2 or normal): it stays the way the player leaves it, from kick to kick and level to
        /// level (Profile.fast), until it is tapped again.
        /// </summary>
        public void ToggleSpeed()
        {
            if (Loop == null || Loop.Phase != Phase.Flying && Loop.Phase != Phase.Aim) return;
            SetFast(!FastOn);
            FastChanged?.Invoke(FastOn);
            Sound.I?.Play("fast_forward", FastOn ? 0.9f : 0.5f, FastOn ? 1f : 0.85f);
        }

        public event Action<bool> FastChanged;
        public void SetFast(bool on) { FastOn = on; Speed = on ? 2f : 1f; }

        public static bool NeedsTarget(Item i) => i == Item.Slipper || i == Item.Watermelon;

        /// <summary>Start using an item: فزعة and the shake happen at once; the slipper and watermelon wait for a tap.</summary>
        public bool StartItem(Item i)
        {
            if (Loop == null || Loop.Phase != Phase.Aim || _itemLock > 0f) return false;
            if (NeedsTarget(i))
            {
                Targeting = Targeting == i ? (Item?)null : i;
                _board.ShowTargeting(Targeting);
                return true;
            }
            bool ok = i == Item.Faz3a ? Loop.UseFaz3a() : Loop.UseShake();
            if (!ok) return false;
            if (i == Item.Faz3a)
            {
                _scenery.Faz3a();
                Sound.I?.Play("item_faz3a");
            }
            else
            {
                _kid.ShakePalm();
                _scenery.ShakePalms();
                _board.OnShuffled(Loop.ItemTargets);
                _scenery.OnRowsMoved(Loop.Board, false);           // the dates went up a row
                _goat.Update(Loop.Board, Loop.LaunchX, false);
                RecheckDanger();
                Sound.I?.Play("item_shake");
            }
            ItemsUsed++;
            ItemUsed?.Invoke(i);
            return true;
        }

        public void CancelTargeting()
        {
            Targeting = null;
            _board.ShowTargeting(null);
        }

        // A thrown slipper or watermelon is still in the air: no kick and no other item until it lands, or it would land in
        // the middle of the kick and be used up for nothing. Counts down by itself, so it can never hold the level.
        float _itemLock;
        /// <summary>A thrown item is on its way (the item buttons wait).</summary>
        public bool ItemInAir => _itemLock > 0f;
        const float ItemFlight = 3f;

        void UseTargetAt(Vec2 p)
        {
            var thrownIn = Loop;
            var item = Targeting.Value;
            int col = (int)Math.Floor((p.X - _rules.BoardLeft) / _rules.CellPitch);
            int row = (int)Math.Floor((p.Y - _rules.BoardTop) / _rules.CellPitch);
            if (item == Item.Slipper)
            {
                Block hit = null;
                foreach (var b in Loop.Board.Blocks)
                    if (Loop.Board.IsActive(b) && b.Solid && b.ContainsInflated(p, 6)) { hit = b; break; }
                if (hit == null) { _ui.Toast("اختر تمرة"); return; }
                Vec2 target = hit.Centre;
                int id = hit.Id;
                Targeting = null;
                _board.ShowTargeting(null);
                _pressBlocked = true;
                Sound.I?.Play("item_slipper");
                _itemLock = ItemFlight;
                _fx.Slipper(target, () =>
                {
                    if (Loop != thrownIn) return;                 // restarted while it flew
                    _itemLock = 0f;
                    Loop.UseSlipper(id);
                    RouteEvents();
                    _board.Shake(0.4f);
                    Sound.I?.Buzz(25);
                    AfterItem(Item.Slipper);
                });
            }
            else
            {
                if (row < 0 || row >= _rules.GoatRow || col < 0 || col >= _rules.Columns) return;
                Targeting = null;
                _board.ShowTargeting(null);
                _pressBlocked = true;
                Sound.I?.Play("item_watermelon");
                var centre = new Vec2(_rules.ColX(col) + _rules.CellSize / 2, _rules.RowY(row) + _rules.CellSize / 2);
                _itemLock = ItemFlight;
                _fx.Watermelon(centre, () =>
                {
                    if (Loop != thrownIn) return;
                    _itemLock = 0f;
                    Loop.UseWatermelon(row, col);
                    RouteEvents();
                    _board.Shake(0.9f);
                    Sound.I?.Buzz(40);
                    AfterItem(Item.Watermelon);
                });
            }
        }

        void AfterItem(Item i)
        {
            ItemsUsed++;
            ItemUsed?.Invoke(i);
            if (Loop.Phase != Phase.Won) RecheckDanger();      // a win was already announced by the loop's own TurnEnded
        }

        /// <summary>Items and the revive can lift the danger without a turn ending.</summary>
        void RecheckDanger() => SetDanger(Loop.Phase == Phase.Aim && Loop.Board.LowestRow >= _rules.GoatRow - 1, true);

        public bool Revive()
        {
            if (Loop == null || !Loop.Revive()) return false;
            _endDelay = -1f;
            _board.Unbite();
            _goat.Update(Loop.Board, Loop.LaunchX, false);
            RecheckDanger();
            _kid.Idle();
            _pressBlocked = true;
            Sound.I?.Play("revive");
            Sound.I?.Music(Loop.Level.boss ? "boss" : "play", Loop.Level.id);
            return true;
        }

        // ------------------------------------------------------------------ frame

        public void Tick(float dt)
        {
            if (!Active) return;
            if (Loop == null)
            {
                _scenery.Tick(dt);
                return;
            }
            float warp = 1f;                                 // below 1 while the last block's slow motion runs
            if (!Paused)
            {
                TickFinale(dt);
                warp = FinaleWarp();
                if (_hitStop > 0f) { _hitStop -= dt; warp = 0f; }
                HandleInput();
                if (Loop.Phase == Phase.Flying)
                {
                    Loop.Tick(dt * Speed * warp);
                    RouteEvents();
                    int tier = _combo.Check();
                    if (tier > 0) OnCombo(tier);
                }
            }
            if (!Paused) DriveKid();
            float vdt = Paused ? 0f : dt * warp;
            if (_itemLock > 0f) _itemLock -= vdt;
            if (Loop.Phase == Phase.Flying)
            {
                float alpha = (float)(Loop.Accumulator / _rules.Dt);
                _balls.Render(Loop.Sim, alpha, vdt * Speed);
            }
            else _balls.TickIdle(vdt);
            _board.Tick(vdt);
            if (!Paused) TickBites(vdt);
            _kid.LookAt(LookTarget());
            _kid.GoatX = _goat.X;
            _goat.KidX = _kid.BodyX;
            TickFriend(vdt);
            _kid.Tick(vdt, Loop.Phase == Phase.Aim && !_aiming && Targeting == null);
            // the حصى hop into his مخباة and the arrows fly back to his جعبة: where he is and where his bag is
            _balls.KidX = _kid.BodyX;
            _balls.PouchWorld = _balls.QuiverWorld = _kid.BagWorld;
            if (Loop != null) _balls.LaunchOffset = _kid.ShotOffset(Loop.LaunchPoint);
            if (Loop.Phase == Phase.Aim && _lastDir.HasValue && Targeting == null) _kid.ShowGhost(Loop.Sim, Loop.LaunchPoint, _lastDir.Value);
            else _kid.HideGhost();
            _goat.Tick(vdt);
            _scenery.Tick(vdt);
            _fx.Tick(vdt, (float)Loop.LaunchX);
            if (InCatchRound && !Paused) TickCatchRound(dt);
            if (_endDelay > 0 && !Paused)
            {
                _endDelay -= dt;
                if (_endDelay <= 0)
                {
                    if (WantsCatchRound) StartCatchRound();
                    else Ended?.Invoke();
                }
            }
        }

        void RouteEvents()
        {
            foreach (var e in Loop.Sim.Events) Route(e);
            Loop.ClearEvents();
        }

        void Route(in SimEvent e)
        {
            switch (e.Type)
            {
                case SimEventType.Launch:
                    _balls.OnLaunch(e);
                    _kid.SetKicking(_balls.Launching);
                    if (e.Ball == 0)
                    {
                        _kid.Kick();
                        if (UnityEngine.Random.value < 0.12f) Sound.I?.Play(KidLines.Pick(KidLines.Kick).clip, 0.95f);
                    }
                    if (e.Ball % 2 == 0) Sound.I?.Play(Sling ? WeaponLooks.Get(WeaponLook).sound : "kick", 0.55f, UnityEngine.Random.Range(0.95f, 1.05f), 0.05f);
                    break;
                case SimEventType.Bounce:
                    _balls.OnBounce(e);
                    if (e.Kind == ContactKind.Block) Sound.I?.Play("bounce_block", 0.5f, UnityEngine.Random.Range(0.92f, 1.1f), 0.035f);
                    else if (e.Kind != ContactKind.Ground) Sound.I?.Play("bounce_wall", 0.35f, UnityEngine.Random.Range(0.95f, 1.08f), 0.05f);
                    break;
                case SimEventType.Hit:
                    _board.OnHit(e.BlockId, e.HpAfter, e.Pos);
                    if (e.Ball >= 0) _combo.Hit(e.BlockId);
                    break;
                case SimEventType.Burn:
                    _board.OnHit(e.BlockId, e.HpAfter, e.Pos);
                    _fx.Ember(e.Pos);
                    break;
                case SimEventType.Pierce:
                    _fx.Pierce(e.Pos, e.Dir);
                    break;
                case SimEventType.Split:
                    _balls.OnSplit(e);
                    break;
                // الدوّامة (update 1.7)
                case SimEventType.TopSpin:
                    _fx.Sparkle(e.Pos, 8);
                    _board.Shake(0.3f);
                    Sound.I?.Play("top_spin", 0.8f, UnityEngine.Random.Range(0.95f, 1.05f), 0.06f);
                    Sound.I?.Buzz(12);
                    break;
                case SimEventType.Break:
                {
                    var b = Loop.Board.Find(e.BlockId);
                    _board.OnBreak(e.BlockId);
                    if (Loop.Phase == Phase.Flying) _combo.Break();
                    if (b != null)
                    {
                        _fx.Dates(b.Centre, Scoring.DatesFor(b), b.Gold);
                        // what counts toward the goal flies up to its box: every bunch, or only the golden ones
                        var goal = Loop.Level.goal;
                        if (!Loop.Level.endless && (goal == GoalType.CollectGold ? b.Gold : goal != GoalType.SurviveTurns))
                            _fx.Spark(b.Centre, GoalAt, b.Gold, () => SparkLanded?.Invoke());
                    }
                    Sound.I?.Play(b != null && b.Gold ? "break_gold" : "break", 0.75f, UnityEngine.Random.Range(0.94f, 1.08f), 0.03f);
                    Sound.I?.Buzz(8);
                    // the bunch that wins the level: the world slows right down and the camera leans in
                    if (b != null && !_finaleDone && Loop.Phase == Phase.Flying && Loop.GoalReachedNow) StartFinale(b.Centre);
                    break;
                }
                case SimEventType.Land: _balls.OnLand(e); break;
                case SimEventType.Collect:
                {
                    var b = Loop.Board.Find(e.BlockId);
                    _board.OnCollect(e.BlockId);
                    Sound.I?.Play(b != null && b.Kind == PieceKind.Coffee ? "pickup_coffee" : "pickup_ball", 0.8f);
                    break;
                }
                case SimEventType.Teleport: _balls.OnTeleport(e); _board.OnTeleport(e.BlockId, e.HpAfter); Sound.I?.Play("door_teleport", 0.6f, 1f, 0.08f); break;
                case SimEventType.Spin: _board.OnSpin(e.BlockId); Sound.I?.Play("pinwheel", 0.6f, 1f, 0.08f); break;
                case SimEventType.Explode: _board.OnExplode(e.BlockId, e.Pos); _board.Shake(0.6f); Sound.I?.Play("firecracker", 0.9f); Sound.I?.Buzz(30); break;
                case SimEventType.Shield: _board.OnShield(e.BlockId, e.Pos); Sound.I?.Play("lizard_shield", 0.7f); break;
                case SimEventType.Stick: _board.OnStick(e.BlockId, e.Pos); Sound.I?.Play("honey_stick", 0.6f, 1f, 0.06f); break;
                case SimEventType.Release: Sound.I?.Play("honey_release", 0.5f, 1f, 0.06f); break;
                case SimEventType.NetHit:
                    _board.OnNetHit(e.BlockId, e.HpAfter, e.Pos);
                    if (e.Ball >= 0) _combo.Hit(e.BlockId);
                    Sound.I?.Play("hit_net", 0.5f, 1f, 0.05f);
                    break;
                case SimEventType.NetTorn: _board.OnNetTorn(e.BlockId); Sound.I?.Play("net_tear", 0.8f); break;
            }
        }

        // ------------------------------------------------------------------ input

        void HandleInput()
        {
            Pointer p = Pointer.current;
            if (p == null) return;
            bool pressed = p.press.isPressed;
            bool down = p.press.wasPressedThisFrame;
            bool up = p.press.wasReleasedThisFrame;
            Vector2 screen = p.position.ReadValue();

            if (down) _pressBlocked = _ui.IsOverUi(screen) || _ui.HasPopup;
            if (_pressBlocked)
            {
                if (up) _pressBlocked = false;
                return;
            }
            Vec2 finger = BoardSpace.ToBoard(ScreenToWorld(screen));
            if (InCatchRound)
            {
                // drag (or tap) where the kid should run
                if (pressed) _roundTargetX = (float)finger.X;
                return;
            }

            switch (Loop.Phase)
            {
                case Phase.Aim:
                    if (_itemLock > 0f) { _pressBlocked = pressed; return; }
                    if (Targeting != null)
                    {
                        if (up) UseTargetAt(finger);
                        return;
                    }
                    // the kid kicks from where the first ball landed; he cannot be walked anywhere else
                    if (down && (_kid.Running || _kid.Catching || _fx.AnyDates)) _rushHome = true;
                    // touch anywhere and drag down, like pulling back the نبّاطة: the kick goes the opposite way
                    if (down)
                    {
                        _pullStart = finger;
                        _pulling = true;
                    }
                    if (pressed && _pulling)
                    {
                        Vec2 pull = finger - _pullStart;
                        if (pull.LengthSq < PullDeadZone * PullDeadZone || pull.Y < 4)
                        {
                            if (_aiming)
                            {
                                // back where it started (or pushed upwards): no kick on release, pull down again to aim
                                _aiming = false;
                                _kid.HideGuide();
                                Sound.I?.Play("aim_tick", 0.3f, 0.7f);
                            }
                            _kid.ShowPull(_pullStart, finger, false, 0f);
                        }
                        else
                        {
                            bool fresh = !_aiming;
                            _aimDir = SteadyAim(BallSim.ClampAim(_pullStart - finger, _rules), fresh);
                            _aiming = true;
                            float tension = Mathf.Clamp01(((float)pull.Length - PullDeadZone) / FullPull);
                            _kid.ShowGuide(Loop.Sim, Loop.LaunchPoint, _aimDir, Loop.GuideBounces);
                            _kid.ShowPull(_pullStart, finger, true, tension);
                            // he gets ready over the ball with a short grunt (not on every aim: at most once every 2.5 s);
                            // about 4 dB under his lines in game, so it adds life without nagging
                            if (fresh && Time.unscaledTime - _gruntAt > 2.5f)
                            {
                                _gruntAt = Time.unscaledTime;
                                Sound.I?.Play("voice_ready", 0.55f, UnityEngine.Random.Range(0.96f, 1.05f), 0f);
                            }
                            int tick = (int)(Math.Atan2(_aimDir.Y, _aimDir.X) * 180 / Math.PI / 4);
                            if (tick != _lastTick) { _lastTick = tick; Sound.I?.Play("aim_tick", 0.15f, 1.1f, 0.06f); }
                        }
                    }
                    if (up)
                    {
                        _kid.HidePull();
                        if (_aiming)
                        {
                            // the aim from just before the finger lifted; the ribbon zips off along it with the balls
                            Vec2 dir = ReleaseAim();
                            _kid.ShowGuide(Loop.Sim, Loop.LaunchPoint, dir, Loop.GuideBounces);
                            if (Fire(dir)) _kid.FireGuide(); else _kid.HideGuide();
                        }
                        else _kid.HideGuide();
                        _aiming = false;
                        _pulling = false;
                    }
                    break;

                case Phase.Flying:
                    if (down) ToggleSpeed();                             // tap the board to speed up, like the تسريع button
                    break;

                case Phase.Lost:
                    // the goat has had her bite: a tap goes straight to the card
                    if (down && _endDelay < (Loop.Phase == Phase.Won ? 1.8f : 1.3f) && _endDelay > 0.15f) _endDelay = 0.15f;
                    break;
            }
        }

        static double EuroAlpha(double cutoffHz, double dt)
        {
            double tau = 1.0 / (2.0 * Math.PI * cutoffHz);
            return 1.0 / (1.0 + tau / dt);
        }

        /// <summary>
        /// The aim, steadied by the One Euro filter (see the fields): about 2 Hz while the finger rests, so the line holds
        /// still, rising with the sweep speed (11 Hz at 180° a second), so it never trails behind. Fresh starts over.
        /// </summary>
        Vec2 SteadyAim(Vec2 raw, bool fresh)
        {
            float now = Time.unscaledTime;
            double ang = Math.Atan2(raw.Y, raw.X) * 180.0 / Math.PI;   // always upward, inside (-180, 0): no wrapping
            if (fresh) { _aimAng = ang; _aimVel = 0; _aimHistN = 0; }
            else
            {
                double dt = Math.Max(1e-3, now - _aimAt);
                double diff = ang - _aimAng;
                _aimVel += EuroAlpha(1.0, dt) * (diff / dt - _aimVel);
                _aimAng += EuroAlpha(2.0 + 0.05 * Math.Abs(_aimVel), dt) * diff;
            }
            _aimAt = now;
            Vec2 d = Vec2.FromAngleDeg(_aimAng);
            _aimHist[_aimHistI] = d;
            _aimHistT[_aimHistI] = now;
            _aimHistI = (_aimHistI + 1) % _aimHist.Length;
            _aimHistN = Math.Min(_aimHistN + 1, _aimHist.Length);
            return d;
        }

        /// <summary>The aim to kick with: as it was ~45 ms before the finger lifted, unless the finger was still sweeping.</summary>
        Vec2 ReleaseAim()
        {
            if (Math.Abs(_aimVel) > 90) return _aimDir;
            float target = Time.unscaledTime - 0.045f;
            Vec2 best = _aimDir;
            for (int k = 0; k < _aimHistN; k++)
            {
                int i = (_aimHistI - 1 - k + _aimHist.Length) % _aimHist.Length;
                best = _aimHist[i];
                if (_aimHistT[i] <= target) break;
            }
            return best;
        }

        Vector3 ScreenToWorld(Vector2 screen)
        {
            if (_cam == null) _cam = Camera.main;
            Vector3 w = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_cam.transform.position.z));
            w.z = 0;
            return w;
        }
    }
}
