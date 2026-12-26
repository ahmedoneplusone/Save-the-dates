using System;
using Alhaq.Core;
using Alhaq.Game.Meta;
using Alhaq.Game.UI;
using UnityEngine;

namespace Alhaq.Game.Play
{
    /// <summary>
    /// The goat peeking in at the bottom on the side of the lowest dates (Port Plan "Core rules"), with the concept's
    /// five moods: رايقة (calm), تشمّ (sniffing, second-to-last row), متحمسة (excited, last row), قرمش! and تمضغ (eating).
    /// She keeps clear of the kid, ducks and trots across when the lowest dates change sides.
    /// When the dates reach her she stretches her neck out to them, bites them off and chews.
    /// </summary>
    public sealed class GoatView
    {
        const float LeftX = 26f, RightX = 364f, BaseY = 668f, Scale = 0.82f;
        // points on the 428 x 423 goat canvas (pixels, y down): the pivot, where the neck leaves the chest, the mouth
        static readonly Vector2 Pivot = new Vector2(214f, 195f), NeckRoot = new Vector2(213f, 292f), Chin = new Vector2(213f, 252f), Mouth = new Vector2(213f, 270f);
        const float StretchT = 0.42f, BiteT = 0.36f, BackT = 0.4f;

        readonly Transform _goat, _flip, _rig;
        readonly SpriteRenderer _sr, _body, _neck, _head;
        float _t, _x = LeftX, _fromX = LeftX, _toX = LeftX, _moveT = 1f, _eatT = -1f;
        int _mood;          // 0 calm, 1 sniff, 2 excited, 3 eating
        bool _right, _hidden, _bitten, _chewSecond;
        GameRules _r;
        Board _board;
        Vector3 _biteLocal;            // where the head goes, in the flip's space
        Action _onBite, _onFeastDone;
        bool _feast;                   // the golden goat's bite: eat the row, chew a moment, then back to peeking
        // the golden goat: gold fur, a warm glow and twinkles; she fades back to white once she has saved the level
        static readonly Color Gold = new Color(1f, 0.83f, 0.34f);
        readonly SpriteRenderer _glow;
        readonly SpriteRenderer[] _twinkles = new SpriteRenderer[4];
        bool _golden;
        float _goldK;

        public GoatView(Transform parent)
        {
            _goat = new GameObject("Goat").transform;
            _goat.SetParent(parent, false);
            _flip = new GameObject("Flip").transform;
            _flip.SetParent(_goat, false);
            _sr = Art.SpriteObj("Head", _flip, Sprites.Get("goat/calm"), Color.white, 50);
            _sr.transform.localScale = new Vector3(Scale, Scale, 1);
            // the bite rig: the chest stays put, the neck stretches, the head travels to the dates
            // (in front of the dates, behind the kid, so a long neck passes behind him)
            _rig = new GameObject("Bite").transform;
            _rig.SetParent(_flip, false);
            _body = Art.SpriteObj("Chest", _rig, Sprites.Get("goat/body_base"), Color.white, 31);
            _body.transform.localScale = new Vector3(Scale, Scale, 1);
            _neck = Art.SpriteObj("Neck", _rig, Sprites.Get("goat/neck"), Color.white, 32);
            _head = Art.SpriteObj("Head", _rig, Sprites.Get("goat/head_excited"), Color.white, 33);
            _head.transform.localScale = new Vector3(Scale, Scale, 1);
            _rig.gameObject.SetActive(false);
            foreach (var sr in new[] { _sr, _body, _neck, _head }) sr.sharedMaterial = Lit.Edge;
            _glow = Art.SpriteObj("Golden glow", _goat, Art.SoftDisc(), new Color(1f, 0.85f, 0.3f, 0f), 30);
            _glow.transform.localScale = new Vector3(4.2f, 4.2f, 1);
            _glow.transform.localPosition = new Vector3(0, 0.08f, 0);
            for (int i = 0; i < _twinkles.Length; i++)
            {
                _twinkles[i] = Art.SpriteObj("Twinkle " + i, _goat, Sprites.Get("town/star"), new Color(1f, 0.96f, 0.7f, 0f), 56);
                _twinkles[i].enabled = false;
            }
            _glow.enabled = false;
        }

        /// <summary>The rare golden goat for this level (instant at the start; fading out after her bite).</summary>
        public void SetGolden(bool on, bool instant = false)
        {
            _golden = on;
            if (instant) _goldK = on ? 1f : 0f;
            ApplyGold();
        }

        public bool Golden => _golden;

        void ApplyGold()
        {
            Color c = Color.Lerp(Color.white, Gold, _goldK);
            _sr.color = c;
            _body.color = c;
            _neck.color = c;
            _head.color = c;
            bool show = _goldK > 0.001f;
            _glow.enabled = show;
            if (show)
            {
                float pulse = 0.8f + 0.2f * Mathf.Sin(_t * 3.2f);
                _glow.color = new Color(1f, 0.85f, 0.3f, 0.5f * _goldK * pulse);
            }
            for (int i = 0; i < _twinkles.Length; i++)
            {
                var tw = _twinkles[i];
                tw.enabled = show;
                if (!show) continue;
                float ph = _t * (1.3f + 0.25f * i) + i * 1.7f;
                float k = 0.5f + 0.5f * Mathf.Sin(ph * 2.1f);
                tw.color = new Color(1f, 0.96f, 0.7f, _goldK * (0.25f + 0.75f * k));
                float r = 0.32f + 0.06f * Mathf.Sin(ph);
                tw.transform.localPosition = new Vector3(Mathf.Cos(ph * 0.6f + i * 1.57f) * r, 0.12f + Mathf.Sin(ph * 0.6f + i * 1.57f) * r * 0.7f, 0);
                float baseW = Mathf.Max(0.01f, Sprites.Size(tw.sprite).x);
                float s = (7f + 7f * k) / baseW;                      // 7–14 board units wide
                tw.transform.localScale = new Vector3(s, s, 1);
            }
        }

        /// <summary>Local units per pixel of the goat canvas (scale included).</summary>
        float U => _sr.sprite != null ? _sr.sprite.bounds.size.x / _sr.sprite.rect.width * Scale : 0.01f;

        Vector3 Local(Vector2 canvasPx) { float u = U; return new Vector3((canvasPx.x - Pivot.x) * u, -(canvasPx.y - Pivot.y) * u, 0); }

        public void Hide() { _hidden = true; _goat.gameObject.SetActive(false); }

        /// <summary>Where she is (board x), her steps toward the dates counted.</summary>
        public float X => _x + (_right ? -_creep : _creep);

        // with every row the dates come down she takes another step in (and grows a touch, nearer to us), as far as the kid
        // leaves her room; her face goes with it: calm, sniffing, excited, then excited and hopping on the last row
        static readonly float[] Steps = { 0f, 12f, 26f, 42f };
        const float KidRoom = 66f;
        int _near;                     // 0 far, 1 sniffing distance ... 3 the next row reaches her
        float _creep, _grow = 1f, _kidX = 195f;
        public float KidX { set => _kidX = value; }

        void TickCreep(float dt)
        {
            float room = Mathf.Max(0f, Mathf.Abs(_kidX - _x) - KidRoom);
            float want = _mood == 3 ? _creep : Mathf.Min(Steps[_near], room);
            _creep = Mathf.MoveTowards(_creep, want, dt * (want < _creep ? 160f : 34f));
            _grow = Mathf.MoveTowards(_grow, 1f + 0.05f * _near, dt * 0.15f);
        }

        public void Begin(Board board, GameRules r, double kidX)
        {
            _r = r;
            _board = board;
            _hidden = false;
            _goat.gameObject.SetActive(true);
            _eatT = -1f;
            _onBite = null;
            _feast = false;
            _onFeastDone = null;
            _head.transform.localRotation = Quaternion.identity;
            ShowRig(false);
            Choose(board, kidX, true);
            SetMood(board, false);
            _kidX = (float)kidX;
            _creep = 0f;
            _grow = 1f;
        }

        public void Update(Board board, double kidX, bool lost)
        {
            if (_r == null) return;
            _board = board;
            if (_feast) FinishFeast();                               // the next turn ended before she finished chewing
            if (!lost)
            {
                if (_mood == 3) { _eatT = -1f; ShowRig(false); }      // the revive: back to peeking
                Choose(board, kidX, false);
            }
            SetMood(board, lost);
        }

        /// <summary>The golden goat saves the level: she reaches the dates that came down to her, eats them, chews, and goes back.</summary>
        public void Feast(Vec2 dates, Action onBite, Action done)
        {
            Eat(dates, onBite);
            _feast = true;
            _onFeastDone = done;
            Sound.I?.Play("golden_goat", 0.9f);
        }

        void FinishFeast()
        {
            _feast = false;
            _eatT = -1f;
            ShowRig(false);
            _head.transform.localRotation = Quaternion.identity;
            _head.transform.localPosition = Vector3.zero;
            _mood = -1;
            if (_board != null) SetMood(_board, false);
            SetGolden(false);                                        // the gold fades in Tick
            var done = _onFeastDone;
            _onFeastDone = null;
            done?.Invoke();
        }

        /// <summary>The level is lost: stretch to the dates at this board point, bite (onBite), pull back and chew.</summary>
        public void Eat(Vec2 dates, Action onBite)
        {
            _onBite = onBite;
            _mood = 3;
            _eatT = 0f;
            _bitten = false;
            _chewSecond = false;
            _moveT = 1f;
            _x = _toX;
            // hold still while reaching: fixed lean, no bob
            _flip.localScale = new Vector3(_right ? -_grow : _grow, _grow, 1);
            _goat.localRotation = Quaternion.Euler(0, 0, _right ? -6f : 6f);
            _goat.localPosition = BoardSpace.ToWorld(X, BaseY - 4f, -0.4f);
            Vector3 world = _goat.parent.TransformPoint(BoardSpace.ToWorld(dates, 0f));
            Vector3 local = _flip.InverseTransformPoint(world);
            local.z = 0;
            _biteLocal = local - Local(Mouth);
            ShowRig(true);
            _head.sprite = Sprites.Get("goat/head_excited");
            Place(0f);
            Sound.I?.Play("goat_stretch", 0.8f);
        }

        void ShowRig(bool on)
        {
            _rig.gameObject.SetActive(on);
            _sr.enabled = !on;
        }

        /// <summary>Head at a fraction k of the way out; the neck spans from the chest to under the chin.</summary>
        void Place(float k)
        {
            Vector3 head = Vector3.LerpUnclamped(Vector3.zero, _biteLocal, k);
            _head.transform.localPosition = head;
            Vector3 from = Local(NeckRoot), to = head + Local(Chin);
            Vector3 d = to - from;
            float len = d.magnitude;
            bool show = len > 0.02f;
            _neck.enabled = show;
            if (!show) return;
            float spriteW = _neck.sprite.bounds.size.x;              // at scale 1
            _neck.transform.localPosition = (from + to) * 0.5f;
            _neck.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            _neck.transform.localScale = new Vector3((len + U * 40f) / spriteW, Scale, 1);
        }

        void SetMood(Board board, bool lost)
        {
            int low = board.LowestRow;
            _near = lost ? _near : Mathf.Clamp(low - (_r.GoatRow - 4), 0, 3);
            int mood = lost ? 3 : _near >= 2 ? 2 : _near;
            if (mood == 3 && _mood != 3) { _eatT = 0f; ShowRig(true); _biteLocal = Vector3.zero; }   // lost without a target: chew in place
            _mood = mood;
            if (mood != 3) _sr.sprite = Sprites.Get(mood == 0 ? "goat/calm" : mood == 1 ? "goat/sniff" : "goat/excited");
        }

        /// <summary>Come in on the side of the lowest dates, unless the kid is standing there.</summary>
        void Choose(Board board, double kidX, bool snap)
        {
            int lowRow = -1, lowCol = 0;
            foreach (var b in board.Blocks)
            {
                if (!b.Alive || !b.Solid || b.Row < lowRow) continue;
                if (b.Row > lowRow || System.Math.Abs(b.Col - 3) > System.Math.Abs(lowCol - 3)) { lowRow = b.Row; lowCol = b.Col; }
            }
            float side = lowCol <= 3 ? LeftX : RightX;
            float other = side == LeftX ? RightX : LeftX;
            if (System.Math.Abs(kidX - side) < 80) side = other;
            if (snap) { _x = _fromX = _toX = side; _moveT = 1f; _right = side > 195; return; }
            if (Mathf.Approximately(side, _toX)) return;
            _fromX = _x;
            _toX = side;
            _moveT = 0f;
        }

        /// <summary>A turn that dropped nothing: she throws her head back and laughs, bouncing (update 1.7).</summary>
        public void Gloat() { if (!_hidden && _mood != 3) _gloatT = 0f; }
        float _gloatT = 1f;
        const float GloatTime = 1.1f;

        /// <summary>The row nearest her was cleared from under her nose: she jumps back, startled (update 1.7).</summary>
        public void Startle() { if (!_hidden && _mood != 3) _startleT = 0f; }
        float _startleT = 1f;
        const float StartleTime = 0.8f;

        /// <summary>Where her head is (board units), for the bubble over it.</summary>
        public float HeadY => BaseY - 70f;

        /// <summary>The kid just pulled off a combo: she ducks and shakes her head, jealous, for a moment.</summary>
        public void Sulk() { if (!_hidden && _mood != 3) _sulkT = 0f; }
        float _sulkT = 1f;
        const float SulkTime = 0.9f;

        public void Tick(float dt)
        {
            if (_hidden) return;
            _t += dt;
            float goldTo = _golden ? 1f : 0f;
            if (_goldK != goldTo || _goldK > 0f)
            {
                _goldK = Mathf.MoveTowards(_goldK, goldTo, dt * 0.8f);
                ApplyGold();
            }
            if (_mood == 3 && _eatT >= 0f)
            {
                TickEat(dt);
                return;
            }
            TickCreep(dt);
            float duck = 0f;
            if (_moveT < 1f)
            {
                // ducks down, trots across behind the sand, pops up on the other side
                _moveT = Mathf.Min(1f, _moveT + dt / 0.7f);
                _x = Mathf.Lerp(_fromX, _toX, Ease.InOutQuad(_moveT));
                duck = Mathf.Sin(_moveT * Mathf.PI) * 70f;
                if (_moveT > 0.5f && _right != _toX > 195) { _right = _toX > 195; _creep = 0f; }     // she starts again from the edge
            }
            float bob, tilt;
            switch (_mood)
            {
                case 0: bob = Mathf.Sin(_t * 1.8f) * 2f; tilt = Mathf.Sin(_t * 0.9f) * 3f; break;
                case 1: bob = Mathf.Sin(_t * 4f) * 2.5f - 6f; tilt = Mathf.Sin(_t * 2.5f) * 6f; break;
                default:
                {
                    // one row away she cannot stand still; before that she only fidgets
                    float pace = _near >= 3 ? 9f : 5.5f, high = _near >= 3 ? 8f : 4f;
                    bob = Mathf.Abs(Mathf.Sin(_t * pace)) * high - 10f;
                    tilt = Mathf.Sin(_t * pace) * 4f;
                    break;
                }
            }
            if (_sulkT < 1f)
            {
                // jealous: down behind the sand a little and a quick shake of the head, then back up
                _sulkT = Mathf.Min(1f, _sulkT + dt / SulkTime);
                float k = Mathf.Sin(_sulkT * Mathf.PI);
                duck += k * 16f;
                tilt += Mathf.Sin(_sulkT * Mathf.PI * 8f) * 9f * k;
            }
            if (_gloatT < 1f)
            {
                // laughing: head back, three quick bounces
                _gloatT = Mathf.Min(1f, _gloatT + dt / GloatTime);
                float k = Mathf.Sin(_gloatT * Mathf.PI);
                bob += Mathf.Abs(Mathf.Sin(_gloatT * Mathf.PI * 6f)) * 9f * k;
                tilt -= 14f * k;
            }
            if (_startleT < 1f)
            {
                // startled: a jump up and back, a shiver, then down again
                _startleT = Mathf.Min(1f, _startleT + dt / StartleTime);
                float k = _startleT < 0.25f ? Ease.OutCubic(_startleT / 0.25f) : 1f - Ease.InOutQuad((_startleT - 0.25f) / 0.75f);
                bob += 22f * k;
                tilt += 10f * k + Mathf.Sin(_startleT * 60f) * 3f * k;
            }
            _flip.localScale = new Vector3(_right ? -_grow : _grow, _grow, 1);
            _goat.localRotation = Quaternion.Euler(0, 0, (_right ? -1f : 1f) * (12f + tilt));
            _goat.localPosition = BoardSpace.ToWorld(X, BaseY - bob + duck, -0.4f);
        }

        /// <summary>Reach out (ease out with a little overshoot), bite with a shake, pull back, then chew and chew.</summary>
        void TickEat(float dt)
        {
            _eatT += dt;
            float t = _eatT;
            float back = StretchT + BiteT;
            if (t < StretchT)
            {
                float k = t / StretchT;
                Place(Ease.OutBack(k, 1.3f));
                _head.sprite = Sprites.Get(k > 0.75f ? "goat/head_chomp" : "goat/head_excited");
                _head.transform.localRotation = Quaternion.identity;
            }
            else if (t < back)
            {
                if (!_bitten)
                {
                    _bitten = true;
                    _onBite?.Invoke();
                    Sound.I?.Play("goat_eat", 1f);
                    Sound.I?.Buzz(30);
                }
                float k = (t - StretchT) / BiteT;
                Place(1f);
                // three quick chomps, the head shaking the bunch off its string
                bool open = Mathf.FloorToInt(k * 6f) % 2 == 0;
                _head.sprite = Sprites.Get(open ? "goat/head_chomp" : "goat/head_chew");
                _head.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI * 6f) * 9f);
            }
            else if (t < back + BackT)
            {
                float k = (t - back) / BackT;
                if (k < 0.05f) Sound.I?.Play("goat_snap", 0.7f, 1f, 0.3f);
                Place(1f - Ease.InOutQuad(k));
                _head.sprite = Sprites.Get("goat/head_chew");
                _head.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(k * Mathf.PI) * -6f);
            }
            else
            {
                // تمضغ: chewing, cheeks working, a happy wobble
                float c = t - back - BackT;
                if (_feast && c > 0.95f) { FinishFeast(); return; }
                if (c < dt * 1.5f) Sound.I?.Play("goat_chew", 0.9f, 1f, 0.2f);
                if (!_chewSecond && c > 1.05f) { _chewSecond = true; Sound.I?.Play("goat_chew", 0.75f, 0.94f, 0.2f); }
                Place(0f);
                bool shut = Mathf.FloorToInt(c * 5.5f) % 2 == 0;
                _head.sprite = Sprites.Get(shut ? "goat/head_chew" : "goat/head_chomp");
                float jaw = Mathf.Abs(Mathf.Sin(c * Mathf.PI * 5.5f));
                _head.transform.localPosition = new Vector3(0, -jaw * U * 6f, 0);
                _head.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(c * 5f) * 4f);
                _goat.localPosition = BoardSpace.ToWorld(X, BaseY - 4f - Mathf.Abs(Mathf.Sin(c * 11f)) * 2f, -0.4f);
            }
        }
    }
}
