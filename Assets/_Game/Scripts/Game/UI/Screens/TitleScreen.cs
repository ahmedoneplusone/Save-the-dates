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
        readonly VisualElement _root, _frame, _logo, _kid, _goat, _play, _hangL, _hangR, _hello, _royaBall;
        readonly KidPortrait _roya;        // رؤيا, dressed as the player dressed her, when she is the kid being played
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
            Num(_hangL, Loc.T("٤٨"), 54f, 64.5f, 33f, 20f, 14);
            Num(_hangL, Loc.T("٢٤"), 127.4f, 65.6f, 28f, 17f, 14);
            Num(_hangR, Loc.T("٣"), 87.4f, 73.5f, 39f, 23.8f, 16);
            _logo = El.Img("title/logo", _frame, 331, 226);
            El.Rect(_logo, 32.75f, 142, 331, 226);
            if (Loc.En)
            {
                // the game's name in English over the Arabic logo: white on a dark copy of itself, so it reads on the sky
                for (int i = 0; i < 2; i++)
                {
                    var en = El.Text("Save the Dates!", "white", _frame, 31);
                    El.Rect(en, 20, i == 0 ? 99.5f : 96, 350, 44);
                    en.style.unityTextAlign = TextAnchor.MiddleCenter;
                    en.style.unityFontDefinition = FontDefinition.FromFont(UiRoot.Extra);
                    if (i == 0) en.style.color = new Color(0.33f, 0.16f, 0.07f);
                }
            }
            _goat = El.Img("title/goat", _frame, 125.75f, 124.25f);
            El.Rect(_goat, 286.25f, 569.75f, 125.75f, 124.25f);
            _kid = El.Img("title/kid", _frame, 161.25f, 225.75f);
            El.Rect(_kid, 63, 528.5f, 161.25f, 225.75f);
            // رؤيا has no title painting: her dress-up portrait stands where he kicks, with the ball at her foot
            _roya = new KidPortrait(150f);
            _frame.Add(_roya);
            _roya.Feet(140f, 742f);
            _royaBall = El.Img("gear/football", _frame, 36, 36);
            El.Rect(_royaBall, 196, 708, 36, 36);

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
            var hello = _helloText = El.Text(Loc.T("أنا حمودي!"), "h3", bubble, 18);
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
            if (Loc.En) tri.style.scale = new Scale(new Vector3(-1f, 1f, 1f));      // the arrow points the way the language reads
            playRow.Add(tri);
            var label = El.Text(Loc.T("العب"), "white", playRow, 30);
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
            _kid.style.display = roya ? DisplayStyle.None : DisplayStyle.Flex;
            _roya.style.display = _royaBall.style.display = roya ? DisplayStyle.Flex : DisplayStyle.None;
            if (roya) _roya.Dress(p, true);
            _helloText.text = Loc.T(roya ? "أنا رؤيا!" : "أنا حمودي!");
            Anim.Pulse(_play, 0.04f, 1.2f);
            Anim.PopIn(_logo, 0.1f);
            Anim.PopIn(_hello, 0.5f);
        }

        public void Hide() => _root.style.display = DisplayStyle.None;
        public bool Visible => _root.style.display == DisplayStyle.Flex;

        public void Tick(float dt)
        {
            if (!Visible) return;
            _t += dt;
            // the concept's idle motion: fronds sway, the goat rocks, the kid bobs
            _hangL.style.rotate = new Rotate(Mathf.Sin(_t * 1.3f) * 2f);
            _hangR.style.rotate = new Rotate(Mathf.Sin(_t * 1.1f + 1f) * 2f);
            _goat.style.rotate = new Rotate(Mathf.Sin(_t * 2f) * 6f);
            _kid.style.translate = new Translate(0, Mathf.Abs(Mathf.Sin(_t * 2.2f)) * -4f);
            _roya.style.translate = _kid.style.translate;
            _royaBall.style.rotate = new Rotate(Mathf.Sin(_t * 2.2f) * 8f);
            _hello.style.translate = _kid.style.translate;
        }
    }
}
