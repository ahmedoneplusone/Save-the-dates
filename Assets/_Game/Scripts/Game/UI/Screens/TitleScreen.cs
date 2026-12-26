using Alhaq.Game.Meta;
using Alhaq.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI.Screens
{
    /// <summary>
    /// The title screen from the title concept: the village under the big palms, the «الحق التمر!» logo with its
    /// ribbon, hanging dates, the kid mid-kick (he says his name, حمودي, in a little speech bubble; رؤيا stands there instead when she is played), the goat peeking in,
    /// العب, settings and sound.
    /// </summary>
    public sealed class TitleScreen
    {
        readonly App _app;
        readonly VisualElement _root, _frame, _logo, _goat, _play, _hangL, _hangR, _hello, _ball;
        readonly KidPortrait _kid;         // whoever is being played, in the clothes the player picked
        readonly Label _helloText;
        readonly Glyph _soundGlyph;
        float _t;

        public TitleScreen(App app)
        {
            _app = app;
            _root = new VisualElement { name = "title" };
            _root.style.position = Position.Absolute;
            _root.style.left = 0; _root.style.top = 0; _root.style.right = 0; _root.style.bottom = 0;
            _root.style.backgroundColor = new Color(0.36f, 0.66f, 0.92f);
            app.Ui.Screens.Add(_root);
            var sand = El.Box(null, _root);
            sand.style.position = Position.Absolute;
            sand.style.left = 0; sand.style.right = 0; sand.style.bottom = 0; sand.style.height = new Length(30, LengthUnit.Percent);
            sand.style.backgroundColor = new Color(0.95f, 0.79f, 0.56f);

            _frame = new VisualElement { pickingMode = PickingMode.Ignore };
            _frame.style.position = Position.Absolute;
            _frame.style.width = UiRoot.W; _frame.style.height = UiRoot.H;
            _frame.style.left = new Length(50, LengthUnit.Percent); _frame.style.top = new Length(50, LengthUnit.Percent);
            _frame.style.marginLeft = -UiRoot.W / 2f; _frame.style.marginTop = -UiRoot.H / 2f;
            _root.Add(_frame);

            var bg = El.Img("title/background", _frame, 390, 844);
            El.Rect(bg, 0, 0, 390, 844);
            _hangL = El.Img("title/hang_left", _frame, 173.5f, 91.75f);
            El.Rect(_hangL, 7.5f, 368.25f, 173.5f, 91.75f);
            _hangR = El.Img("title/hang_right", _frame, 161.75f, 115f);
            El.Rect(_hangR, 220.75f, 392f, 161.75f, 115f);
            // the hanging blocks' numbers, centred on the white plates in the art: each plate's centre and size were
            // measured from hang_left.png and hang_right.png (drawn at a quarter of their pixel size)
            Num(_hangL, "٤٨", 54f, 64.5f, 33f, 20f, 14);
            Num(_hangL, "٢٤", 127.4f, 65.6f, 28f, 17f, 14);
            Num(_hangR, "٣", 87.4f, 73.5f, 39f, 23.8f, 16);
            // the logo in layers, so it can put itself together: the words, the dates that are their dots, and the goat
            _logo = El.Img("title/logo_base", _frame, 331, 242.75f);
            El.Rect(_logo, 24f, 124, 331, 242.75f);
            _goat = El.Img("title/logo_goat", _frame, 331, 242.75f);
            El.Rect(_goat, 24f, 124, 331, 242.75f);
            _goat.style.transformOrigin = new TransformOrigin(new Length(21, LengthUnit.Percent), new Length(50, LengthUnit.Percent));
            _logo.BringToFront();                                       // she comes at the words from behind
            for (int i = 0; i < _dots.Length; i++)
            {
                var (c, x, y, w, _) = Dots[i];
                _dots[i] = El.Img("title/logo_date_" + c, _logo, w, w * 1.5f);
                El.Rect(_dots[i], x - w / 2f, y - w * 0.75f, w, w * 1.5f);
            }
            // the kid being played, in the clothes the player picked, with the ball at the foot
            _kid = new KidPortrait(150f);
            _frame.Add(_kid);
            _kid.Feet(140f, 742f);
            _ball = El.Img("gear/football", _frame, 36, 36);
            El.Rect(_ball, 196, 708, 36, 36);

            // he says who he is: a little speech bubble over his head, bobbing with him
            _hello = El.Box(null, _frame);
            El.Rect(_hello, 84, 480, 128, 42);
            _hello.pickingMode = PickingMode.Ignore;
            var tail = El.Box(null, _hello);
            El.Rect(tail, 52, 25, 14, 14);
            tail.style.backgroundColor = Color.white;
            tail.style.rotate = new Rotate(45f);
            var bubble = El.Box(null, _hello);
            El.Rect(bubble, 0, 0, 128, 36);
            bubble.style.backgroundColor = Color.white;
            bubble.style.borderTopLeftRadius = bubble.style.borderTopRightRadius = bubble.style.borderBottomLeftRadius = bubble.style.borderBottomRightRadius = 18;
            var hello = _helloText = El.Text("أنا حمودي!", "h3", bubble, 18);
            El.Rect(hello, 0, 0, 128, 34);
            hello.style.unityTextAlign = TextAnchor.MiddleCenter;
            hello.style.marginLeft = 0; hello.style.marginRight = 0; hello.style.marginTop = 0; hello.style.marginBottom = 0;
            hello.style.paddingLeft = 0; hello.style.paddingRight = 0; hello.style.paddingTop = 0; hello.style.paddingBottom = 0;
            hello.style.color = new Color(0.24f, 0.24f, 0.33f);

            _play = El.Img("title/play_button_blank", _frame, 204, 74);
            El.Rect(_play, 93, 752, 204, 74);
            var playRow = El.Box(null, _play);
            El.Rect(playRow, 0, 4, 204, 58);
            playRow.style.flexDirection = FlexDirection.RowReverse;
            playRow.style.justifyContent = Justify.Center;
            playRow.style.alignItems = Align.Center;
            playRow.pickingMode = PickingMode.Ignore;
            var tri = new Glyph(Glyph.Kind.Play, Color.white);
            tri.style.width = 26; tri.style.height = 26; tri.style.marginLeft = 10;
            playRow.Add(tri);
            var label = El.Text("العب", "white", playRow, 30);
            El.Tap(_play, () => app.FromTitle());

            var settings = El.Img("title/settings_button", _frame, 58, 63);
            El.Rect(settings, 17, 757, 58, 63);
            El.Tap(settings, () => app.OpenSettings());
            var sound = El.Img("title/sound_button", _frame, 58, 63);
            El.Rect(sound, 315, 757, 58, 63);
            _soundGlyph = new Glyph(Glyph.Kind.SoundOff, new Color(0.94f, 0.24f, 0.33f));
            El.Rect(_soundGlyph, 34, 6, 18, 18);
            sound.Add(_soundGlyph);
            El.Tap(sound, () => { app.ToggleAllSound(); RefreshSound(); });
            Hide();
        }

        /// <summary>A number filling its plate (centre cx, cy and size w x h), centred with no padding or margins.</summary>
        static void Num(VisualElement parent, string text, float cx, float cy, float w, float h, float size)
        {
            var l = El.Text(text, "h3", parent, size);
            // the font's Arabic digits sit about 0.115 x the font size above the middle of the line box (measured on a
            // 1179 x 2556 capture), so the box moves down by that much to centre the digits themselves on the plate
            El.Rect(l, cx - w / 2f, cy - h / 2f + 0.115f * size, w, h);
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.marginLeft = 0; l.style.marginRight = 0; l.style.marginTop = 0; l.style.marginBottom = 0;
            l.style.paddingLeft = 0; l.style.paddingRight = 0; l.style.paddingTop = 0; l.style.paddingBottom = 0;
            l.style.color = new Color(0.24f, 0.24f, 0.33f);
        }

        void RefreshSound()
        {
            var p = _app.Profile;
            _soundGlyph.style.display = p.sfx || p.music ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public void Show()
        {
            _root.style.display = DisplayStyle.Flex;
            RefreshSound();
            // the kid being played says who she or he is
            var p = _app.Profile;
            bool roya = p.IsRoya;
            _kid.Dress(p, true);
            _helloText.text = (roya ? "أنا رؤيا!" : "أنا حمودي!");
            Anim.Pulse(_play, 0.04f, 1.2f);
            _logoT = -0.15f;
            _snapped = false;
            for (int i = 0; i < _landed.Length; i++) _landed[i] = false;
            TickLogo();
            Anim.PopIn(_hello, 0.5f);
        }

        public void Hide() => _root.style.display = DisplayStyle.None;
        public bool Visible => _root.style.display == DisplayStyle.Flex;

        // ------------------------------------------------------------------ the logo's entrance

        /// <summary>The four dates that are the dots of ق and ت: picture, centre and width in the logo's units, and their lean.</summary>
        static readonly (string c, float x, float y, float w, float tilt)[] Dots =
        {
            ("r", 145.1f, 29.8f, 21.5f, -14f), ("y", 161.6f, 29.8f, 21.5f, 14f), ("b", 205.2f, 119.2f, 25.6f, -14f), ("r", 225.6f, 119.2f, 25.6f, 14f),
        };
        readonly VisualElement[] _dots = new VisualElement[4];
        readonly bool[] _landed = new bool[4];
        float _logoT;
        bool _snapped;
        const float DotsAt = 0.45f, DotGap = 0.14f, DotFall = 0.38f, GoatIn = 1.3f, SnapEvery = 6f;

        /// <summary>The words pop in, the dates drop one by one and bounce into place as the dots, then the goat leans in and snaps; every few seconds she tries again.</summary>
        void TickLogo()
        {
            _logoT += Time.unscaledDeltaTime;
            float t = _logoT;
            float pop = Mathf.Clamp01(t / 0.4f);
            Anim.Scale(_logo, pop <= 0f ? 0f : Mathf.LerpUnclamped(0.5f, 1f, Anim.OutBack(pop, 2.2f)));
            for (int i = 0; i < _dots.Length; i++)
            {
                float k = Mathf.Clamp01((t - DotsAt - DotGap * i) / DotFall);
                float e = k * k;                                      // falls faster and faster
                float after = t - DotsAt - DotGap * i - DotFall;       // then two little bounces
                float hop = after > 0f && after < 0.5f ? Mathf.Abs(Mathf.Sin(after / 0.25f * Mathf.PI)) * 9f * (1f - after / 0.5f) : 0f;
                _dots[i].style.opacity = k <= 0f ? 0f : 1f;
                _dots[i].style.translate = new Translate(0, Mathf.Lerp(-190f, 0f, e) - hop);
                _dots[i].style.rotate = new Rotate(Dots[i].tilt + (1f - k) * 200f);
                if (k >= 1f && !_landed[i]) { _landed[i] = true; Sound.I?.Play("pickup_ball", 0.45f, 0.9f + 0.1f * i, 0.02f); }
            }
            // the goat: in from the left, a snap, then she rocks and has another go now and then
            float g = Mathf.Clamp01((t - GoatIn) / 0.45f);
            float x = Mathf.LerpUnclamped(-190f, 0f, Anim.OutBack(g, 1.6f));
            float since = t - GoatIn - 0.55f;
            float bite = since > 0f ? since % SnapEvery : 1f;
            float lunge = bite < 0.32f ? Mathf.Sin(bite / 0.32f * Mathf.PI) : 0f;
            if (since > 0f && !_snapped) { _snapped = true; Sound.I?.Play("goat_eat", 0.5f); }
            _goat.style.opacity = g <= 0f ? 0f : 1f;
            _goat.style.translate = new Translate(x + 22f * lunge, 5f * lunge);
            _goat.style.rotate = new Rotate(Mathf.Sin(_t * 2f) * 3f + 9f * lunge);
            _logo.style.rotate = new Rotate(1.4f * lunge);            // the words shake as she bites
        }

        public void Tick(float dt)
        {
            if (!Visible) return;
            _t += dt;
            // the concept's idle motion: fronds sway, the goat rocks, the kid bobs
            _hangL.style.rotate = new Rotate(Mathf.Sin(_t * 1.3f) * 2f);
            _hangR.style.rotate = new Rotate(Mathf.Sin(_t * 1.1f + 1f) * 2f);
            TickLogo();
            _kid.style.translate = new Translate(0, Mathf.Abs(Mathf.Sin(_t * 2.2f)) * -4f);
            _ball.style.rotate = new Rotate(Mathf.Sin(_t * 2.2f) * 8f);
            _hello.style.translate = _kid.style.translate;
        }
    }
}
