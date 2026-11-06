using System.Collections.Generic;
using Alhaq.Core;
using UnityEngine;

namespace Alhaq.Game
{
    /// <summary>Sky, sand, palm-trunk walls and the top bar, as flat placeholder shapes.</summary>
    public static class Backdrop
    {
        public static void Build(Transform parent, GameRules r)
        {
            var root = new GameObject("Backdrop").transform;
            root.SetParent(parent, false);
            Box(root, "Sky", 0, 0, 390, 844, Art.Hex("#86CDF2"), -100);
            Box(root, "Sky glow", 0, 470, 390, 236, Art.Hex("#FFE7C6"), -99);
            Box(root, "Sand", 0, (float)r.Ground - 2, 390, 844 - (float)r.Ground + 2, Art.Hex("#F3CB91"), -90);
            Box(root, "Sand edge", 0, (float)r.Ground - 2, 390, 4, Art.Hex("#E5B677"), -89);
            Box(root, "Trunk L", -6, 0, (float)r.WallLeft + 6, (float)r.Ground, Art.Hex("#C98A52"), -80);
            Box(root, "Trunk R", (float)r.WallRight, 0, 390 - (float)r.WallRight + 6, (float)r.Ground, Art.Hex("#C98A52"), -80);
            Box(root, "Top bar", 0, 0, 390, (float)r.Ceiling, Art.Hex("#FFF6E6"), -70);
            Box(root, "Top bar edge", 0, (float)r.Ceiling - 4, 390, 4, Art.Hex("#F1DFC0"), -69);
        }

        /// <summary>An axis-aligned box given in board units (x, y = top-left).</summary>
        public static SpriteRenderer Box(Transform parent, string name, float x, float y, float w, float h, Color c, int order)
        {
            var sr = Art.SpriteObj(name, parent, Art.Rect(), c, order);
            sr.transform.localPosition = BoardSpace.ToWorld(x + w / 2, y + h / 2, 0.5f);
            // the rect sprite is 8 x 8 board units
            sr.transform.localScale = new Vector3(w / 8f, h / 8f, 1);
            return sr;
        }
    }

    /// <summary>The kid at the launch spot (placeholder figure), his ball count and the dotted aim guide.</summary>
    public sealed class KidView
    {
        readonly Transform _kid;
        readonly TextMesh _count;
        readonly List<SpriteRenderer> _dots = new List<SpriteRenderer>();
        readonly Transform _root;
        float _x, _fromX, _toX, _walkT = 1f;
        readonly List<Vec2> _path = new List<Vec2>();

        public KidView(Transform parent, double launchX)
        {
            _root = new GameObject("Kid and aim").transform;
            _root.SetParent(parent, false);
            _kid = new GameObject("Kid").transform;
            _kid.SetParent(_root, false);
            var body = Art.SpriteObj("Thobe", _kid, Art.Pill(26, 40), Art.Hex("#F9FAFE"), 40);
            body.transform.localPosition = new Vector3(0, 20 * BoardSpace.Scale, 0);
            var sash = Art.SpriteObj("Sash", _kid, Art.Pill(28, 6), Art.Hex("#E8384F"), 41);
            sash.transform.localPosition = new Vector3(0, 14 * BoardSpace.Scale, 0);
            var head = Art.SpriteObj("Head", _kid, Art.Disc(), Art.Hex("#E9AC82"), 42);
            head.transform.localPosition = new Vector3(0, 52 * BoardSpace.Scale, 0);
            head.transform.localScale = new Vector3(0.95f, 0.9f, 1);
            var hair = Art.SpriteObj("Hair", _kid, Art.Pill(30, 16), Art.Hex("#1E1A22"), 43);
            hair.transform.localPosition = new Vector3(0, 62 * BoardSpace.Scale, 0);
            _count = Art.Label("Ball count", _root, "x9", 12 * BoardSpace.Scale, Art.Hex("#3C3D55"), 44);
            for (int i = 0; i < 40; i++)
            {
                var d = Art.SpriteObj("Dot " + i, _root, Art.Disc(), new Color(1, 1, 1, 0.9f), 35);
                d.transform.localScale = new Vector3(0.11f, 0.11f, 1);
                d.gameObject.SetActive(false);
                _dots.Add(d);
            }
            _x = _fromX = _toX = (float)launchX;
            Place();
        }

        public void SetBalls(int n) => _count.text = "x" + n;

        public void WalkTo(double x)
        {
            _fromX = _x;
            _toX = (float)x;
            _walkT = 0f;
        }

        public void SnapTo(double x)
        {
            _x = _fromX = _toX = (float)x;
            _walkT = 1f;
            Place();
        }

        public void Tick(float dt)
        {
            if (_walkT < 1f)
            {
                _walkT = Mathf.Min(1f, _walkT + dt / 0.45f);
                _x = Mathf.Lerp(_fromX, _toX, Ease.InOutQuad(_walkT));
                Place();
            }
        }

        void Place()
        {
            _kid.localPosition = BoardSpace.ToWorld(_x, 716, -0.2f);
            _count.transform.localPosition = BoardSpace.ToWorld(_x + 30, 690, -0.3f);
        }

        /// <summary>Dotted line to the first contact, dots 9 units apart.</summary>
        public void ShowGuide(BallSim sim, Vec2 start, Vec2 dir)
        {
            sim.TraceGuide(start, dir, 0, _path);
            int k = 0;
            const float gap = 9f;
            for (int seg = 0; seg + 1 < _path.Count && k < _dots.Count; seg++)
            {
                Vec2 a = _path[seg], b = _path[seg + 1];
                double len = (b - a).Length;
                Vec2 u = (b - a).Normalized;
                for (double s = gap; s < len && k < _dots.Count; s += gap)
                {
                    var d = _dots[k++];
                    d.gameObject.SetActive(true);
                    d.transform.localPosition = BoardSpace.ToWorld(a + u * s, -0.3f);
                    float fade = 1f - (float)k / _dots.Count;
                    d.color = new Color(1, 1, 1, 0.35f + 0.6f * fade);
                }
            }
            for (; k < _dots.Count; k++) _dots[k].gameObject.SetActive(false);
        }

        public void HideGuide()
        {
            foreach (var d in _dots) d.gameObject.SetActive(false);
        }
    }

    /// <summary>The goat peeking in at the bottom-left; it gets excited as the dates come down and eats them on a loss.</summary>
    public sealed class GoatView
    {
        readonly Transform _goat;
        float _t;
        int _mood;    // 0 calm, 1 excited, 2 eating

        public GoatView(Transform parent)
        {
            _goat = new GameObject("Goat").transform;
            _goat.SetParent(parent, false);
            var head = Art.SpriteObj("Head", _goat, Art.Disc(), Art.Hex("#FFF7EC"), 50);
            head.transform.localScale = new Vector3(1.4f, 1.3f, 1);
            var muzzle = Art.SpriteObj("Muzzle", _goat, Art.Pill(30, 20), Art.Hex("#FFE6DC"), 51);
            muzzle.transform.localPosition = new Vector3(0, -10 * BoardSpace.Scale, 0);
            var nose = Art.SpriteObj("Nose", _goat, Art.Pill(9, 6), Art.Hex("#F07C8F"), 52);
            nose.transform.localPosition = new Vector3(0, -6 * BoardSpace.Scale, 0);
            foreach (float sx in new[] { -1f, 1f })
            {
                var ear = Art.SpriteObj("Ear", _goat, Art.Pill(24, 12), Art.Hex("#FFF7EC"), 49);
                ear.transform.localPosition = new Vector3(sx * 24 * BoardSpace.Scale, 10 * BoardSpace.Scale, 0);
                ear.transform.localRotation = Quaternion.Euler(0, 0, sx * -18f);
                var eye = Art.SpriteObj("Eye", _goat, Art.Disc(), Art.Hex("#241A20"), 53);
                eye.transform.localPosition = new Vector3(sx * 9 * BoardSpace.Scale, 6 * BoardSpace.Scale, 0);
                eye.transform.localScale = new Vector3(0.16f, 0.2f, 1);
            }
            _goat.localPosition = BoardSpace.ToWorld(30, 660, -0.4f);
        }

        public void SetMood(int lowestRow, GameRules r, bool lost)
        {
            _mood = lost ? 2 : (lowestRow >= r.GoatRow - 2 ? 1 : 0);
        }

        public void Tick(float dt)
        {
            _t += dt;
            float bob = _mood == 0 ? Mathf.Sin(_t * 2f) * 1.5f : _mood == 1 ? Mathf.Sin(_t * 9f) * 3f : Mathf.Abs(Mathf.Sin(_t * 12f)) * 5f;
            _goat.localPosition = BoardSpace.ToWorld(30, 660 - bob - (_mood > 0 ? 8 : 0), -0.4f);
        }
    }

    /// <summary>Top bar text and the end-of-level message (placeholder English until the Arabic text setup lands).</summary>
    public sealed class HudView
    {
        readonly TextMesh _level, _info, _message;

        public HudView(Transform parent)
        {
            var root = new GameObject("HUD").transform;
            root.SetParent(parent, false);
            _level = Art.Label("Level", root, "", 16 * BoardSpace.Scale, Art.Hex("#3C3D55"), 80);
            _level.transform.localPosition = BoardSpace.ToWorld(195, 58, -1f);
            _info = Art.Label("Info", root, "", 11 * BoardSpace.Scale, Art.Hex("#8A7C70"), 80);
            _info.transform.localPosition = BoardSpace.ToWorld(195, 88, -1f);
            _message = Art.Label("Message", root, "", 20 * BoardSpace.Scale, Art.Hex("#3C3D55"), 90);
            _message.transform.localPosition = BoardSpace.ToWorld(195, 430, -1f);
        }

        public void Set(TurnLoop loop, float speed)
        {
            _level.text = "Level " + loop.Level.id;
            string sp = speed > 1f ? "   speed x" + speed : "";
            _info.text = "Turn " + loop.Turn + "   dates left " + loop.Board.AliveCount + sp;
            switch (loop.Phase)
            {
                case Phase.Won: _message.text = "All dates saved!\ntap to play again"; break;
                case Phase.Lost: _message.text = "The goat ate the dates\ntap to try again"; break;
                default: _message.text = ""; break;
            }
        }
    }
}
