using Alhaq.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Alhaq.Game
{
    /// <summary>
    /// Runs the core prototype: aim by dragging (point at the sky, or pull back below the kid), release to kick,
    /// watch the stream bounce, rows come down, the goat waits at the bottom.
    /// Tap while the balls fly to speed up (x2, x3). Editor keys: R recall, N next level, Space restart.
    /// </summary>
    public sealed class GameRunner : MonoBehaviour
    {
        public enum StartLevel { Concept, Tutorial }

        [SerializeField] StartLevel level = StartLevel.Concept;

        GameRules _rules;
        TurnLoop _loop;
        BoardView _board;
        BallsView _balls;
        KidView _kid;
        GoatView _goat;
        HudView _hud;
        Camera _cam;
        float _speed = 1f;
        bool _aiming;
        Vec2 _aimDir;
        bool _pressStartedInFlight;

        void Start()
        {
            FrameRate.Apply();
            _cam = Camera.main;
            _rules = new GameRules();
            Backdrop.Build(transform, _rules);
            _board = new BoardView(transform);
            _balls = new BallsView(transform);
            _goat = new GoatView(transform);
            _hud = new HudView(transform);
            Load(level == StartLevel.Concept ? SampleLevels.Concept() : SampleLevels.Tutorial());
        }

        void Load(LevelData data)
        {
            _loop = new TurnLoop(_rules, data);
            _loop.RowsMoved += () => _board.OnRowsMoved();
            _loop.TurnEnded += OnTurnEnded;
            _board.Build(_loop.Board);
            _balls.Prepare(_loop.Balls);
            if (_kid == null) _kid = new KidView(transform, _loop.LaunchX);
            _kid.SnapTo(_loop.LaunchX);
            _kid.SetBalls(_loop.Balls);
            _speed = 1f;
            _goat.SetMood(_loop.Board.LowestRow, _rules, false);
        }

        void OnTurnEnded()
        {
            _speed = 1f;
            _balls.Gather(_loop.LaunchX, _loop.Balls);
            _kid.WalkTo(_loop.LaunchX);
            _goat.SetMood(_loop.Board.LowestRow, _rules, _loop.Phase == Phase.Lost);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            HandleInput();
            HandleKeys();

            if (_loop.Phase == Phase.Flying)
            {
                _loop.Tick(dt * _speed);
                // read what happened this frame (contacts are stamped inside the 240 Hz steps)
                foreach (var e in _loop.Sim.Events)
                {
                    switch (e.Type)
                    {
                        case SimEventType.Launch: _balls.OnLaunch(e); break;
                        case SimEventType.Bounce: _balls.OnBounce(e); break;
                        case SimEventType.Hit: _board.OnHit(e.BlockId, e.HpAfter, e.Pos); break;
                        case SimEventType.Break: _board.OnBreak(e.BlockId); break;
                        case SimEventType.Land: _balls.OnLand(e); break;
                    }
                }
                _loop.ClearEvents();
            }

            if (_loop.Phase == Phase.Flying)
            {
                float alpha = (float)(_loop.Accumulator / _rules.Dt);
                _balls.Render(_loop.Sim, alpha, dt * _speed);
            }
            else
            {
                _balls.TickIdle(dt);
            }

            _board.Tick(dt);
            _kid.Tick(dt);
            _goat.Tick(dt);
            _hud.Set(_loop, _speed);
        }

        void HandleInput()
        {
            Pointer p = Pointer.current;
            if (p == null) return;
            bool pressed = p.press.isPressed;
            bool down = p.press.wasPressedThisFrame;
            bool up = p.press.wasReleasedThisFrame;

            switch (_loop.Phase)
            {
                case Phase.Aim:
                    if (down) _pressStartedInFlight = false;
                    if (pressed && !_pressStartedInFlight)
                    {
                        Vec2 finger = BoardSpace.ToBoard(ScreenToWorld(p.position.ReadValue()));
                        Vec2 launch = _loop.LaunchPoint;
                        // point at the sky, or pull back below the kid like the نبّاطة
                        Vec2 dir = finger.Y < launch.Y - 20 ? finger - launch : launch - finger;
                        if (dir.LengthSq > 100)
                        {
                            _aimDir = BallSim.ClampAim(dir, _rules);
                            _aiming = true;
                            _kid.ShowGuide(_loop.Sim, launch, _aimDir);
                        }
                    }
                    if (up)
                    {
                        _kid.HideGuide();
                        if (_aiming && !_pressStartedInFlight)
                        {
                            _balls.Prepare(_loop.Balls);
                            _loop.TryFire(_aimDir);
                        }
                        _aiming = false;
                        _pressStartedInFlight = false;
                    }
                    break;

                case Phase.Flying:
                    if (down)
                    {
                        _pressStartedInFlight = true;            // this press must not aim the next shot
                        _speed = _speed >= 3f ? 1f : _speed + 1f;  // tap to speed up: x2, x3, back to x1
                    }
                    break;

                case Phase.Won:
                case Phase.Lost:
                    if (up)
                    {
                        _pressStartedInFlight = false;
                        Load(_loop.Level);
                    }
                    break;
            }
        }

        void HandleKeys()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.rKey.wasPressedThisFrame && _loop.CanRecall) _loop.Recall();
            if (k.spaceKey.wasPressedThisFrame) Load(_loop.Level);
            if (k.nKey.wasPressedThisFrame) Load(_loop.Level.id == 12 ? SampleLevels.Tutorial() : SampleLevels.Concept());
        }

        Vector3 ScreenToWorld(Vector2 screen)
        {
            var cam = _cam != null ? _cam : Camera.main;
            Vector3 w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            w.z = 0;
            return w;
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

    /// <summary>Keeps the whole 390 x 844 board on screen on any aspect ratio.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFit : MonoBehaviour
    {
        const float BoardW = 390f * BoardSpace.Scale, BoardH = 844f * BoardSpace.Scale;
        Camera _cam;

        void Awake() { _cam = GetComponent<Camera>(); Fit(); }
        void Update() { Fit(); }

        void Fit()
        {
            if (_cam == null) return;
            _cam.orthographic = true;
            float aspect = Mathf.Max(0.1f, _cam.aspect);
            _cam.orthographicSize = Mathf.Max(BoardH / 2f, BoardW / aspect / 2f);
        }
    }
}
