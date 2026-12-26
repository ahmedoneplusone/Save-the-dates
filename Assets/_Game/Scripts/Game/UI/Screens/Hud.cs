using System;
using Alhaq.Core;
using Alhaq.Game.Meta;
using Alhaq.Game.Play;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI.Screens
{
    /// <summary>
    /// The in-play bars from the gameplay concept, laid out on the 390 x 844 stage: coins, the level pill with the
    /// goal, the star bar and pause on top; the four items and تسريع on the bottom bar.
    /// </summary>
    public sealed class Hud
    {
        readonly App _app;
        readonly VisualElement _root;
        readonly Label _coins, _level, _goal, _praise, _hint;
        readonly VisualElement _fill, _hintBox, _speed, _speedRing;
        bool _speedShown;
        readonly VisualElement[] _stars = new VisualElement[3];

        /// <summary>Where the three star markers sit along the bar.</summary>
        static readonly float[] StarAt = { 0.3f, 0.63f, 0.95f };

        /// <summary>How far along the star bar a score is: straight lines from nothing to the first marker, from marker to
        /// marker, and on to the bar's end at 4% past three stars.</summary>
        static float StarFill(float score, float[] marks)
        {
            float fromScore = 0f, fromAt = 0f;
            for (int i = 0; i < 3; i++)
            {
                if (score < marks[i]) return fromAt + (StarAt[i] - fromAt) * Mathf.Clamp01((score - fromScore) / Mathf.Max(1f, marks[i] - fromScore));
                fromScore = marks[i]; fromAt = StarAt[i];
            }
            float end = marks[2] * 1.04f;
            return Mathf.Clamp01(fromAt + (1f - fromAt) * (score - fromScore) / Mathf.Max(1f, end - fromScore));
        }
        readonly VisualElement[] _items = new VisualElement[4];
        readonly Label[] _counts = new Label[4];
        readonly VisualElement[] _locks = new VisualElement[4];
        const float BoxX = 126f, BoxW = 194f;           // the goal box, between the dates and the pause button
        const float BarX = 138f, BarW = 170f;            // the star bar, in the lower half of the goal box
        readonly VisualElement _goalBox, _goalRow, _goalIcon;
        int _shownLeft = -1;
        TurnLoop _shownLeftOf;
        readonly Label _goatSign;
        int _shownTurns = -1;
        readonly float TopY, MidY, BarY;                 // where the side buttons, the middle card and its star bar start
        int _shownCoins = -1;
        readonly EdgeGlow _danger;
        readonly Label _dangerChip;
        readonly KidPortrait _friend;
        bool _friendShown;

        void TickFriend(Alhaq.Game.Play.PlaySession s)
        {
            float x = s.FriendX;
            bool on = !float.IsNaN(x);
            if (on != _friendShown)
            {
                _friendShown = on;
                _friend.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                if (on)
                {
                    var w = _app.Profile.Wearing(_app.Profile.IsRoya ? Hero.Hamoudi : Hero.Roya);
                    _friend.Dress(w.thobe, w.head, w.glasses, w.hair);
                    _friend.Tint(Alhaq.Game.Play.Lit.Now);
                }
            }
            if (!on) return;
            _friend.style.left = x - _friend.Width * 0.5000f;
            _friend.style.top = 722f - s.FriendJump - _friend.Height * 0.9406f;          // the feet on the ground line
        }
        float _dangerK;
        readonly VisualElement _track;
        readonly Label _practice;
        bool _practicing;
        readonly TipBubble _tips;
        TurnLoop _tipLoop;                               // the level the turn counts below belong to
        int _tipTurn = -1, _flyTurn = -1;                // the turn a tip was last decided for, aiming and flying: one each at most
        int _phaseTurn = -1;                             // the turn and phase the wait counts from
        bool _phaseFlying;
        float _phaseSince;

        /// <summary>
        /// Where the top bar starts, in UI units: the concept's 40, or lower on a phone whose Dynamic Island would hide the
        /// level pill (the developer's iPhone, 14 November 2026). The island's lower edge is about 11 points above the top of
        /// the safe area (iPhone 15 Pro: inset 59, island 11 to 48 points; 16 Pro: inset 62), so the bar starts 4 units below
        /// that. A notch (iPhone X to 14, inset 44 to 50) or a camera hole is shorter and leaves the bar where it was. Capped at
        /// 54 so the star bar under it stays clear of the balls bouncing off the ceiling.
        /// </summary>
        static float TopBarY() => Mathf.Clamp(Inset() - 7f, 40f, 54f);

        /// <summary>
        /// Where the middle card starts: under the notch or island, not beside it. The island ends about 11 points above the
        /// end of the safe area, so starting there leaves 11 to 13 units of air under it. Capped at 61: the card is 56 high
        /// and the balls bounce off the ceiling at 124.
        /// </summary>
        static float MidBarY() => Mathf.Clamp(Inset() + 1.5f, 40f, 61f);

        /// <summary>The top of the safe area in UI units, from the top of the 390 x 844 frame.</summary>
        static float Inset()
        {
#if UNITY_EDITOR
            if (InsetForShots > 0f) return InsetForShots;
#endif
            if (Screen.width <= 0 || Screen.height <= 0) return 0f;
            float scale = Mathf.Min(Screen.width / UiRoot.W, Screen.height / UiRoot.H);   // pixels per UI unit: the whole frame fits
            float inset = (Screen.height - Screen.safeArea.yMax) / scale;
            float stageTop = (Screen.height / scale - UiRoot.H) / 2f;                    // the frame is centred, so a tall phone has some above it
            return inset - stageTop;
        }

#if UNITY_EDITOR
        /// <summary>The picture script (Editor/Shots) plays as an iPhone with a Dynamic Island.</summary>
        public static float InsetForShots;
#endif

        public Hud(App app)
        {
            _app = app;
            _root = new VisualElement { name = "hud", pickingMode = PickingMode.Ignore };
            _root.style.position = Position.Absolute;
            _root.style.left = 0; _root.style.top = 0; _root.style.width = UiRoot.W; _root.style.height = UiRoot.H;
            app.Ui.Stage.Add(_root);
            // the other kid, who runs in to cheer at a win: the size of the one who is playing, under everything else here
            _friend = new KidPortrait(192f * Alhaq.Game.Play.KidView.KidScale);
            _friend.style.position = Position.Absolute;
            _friend.style.display = DisplayStyle.None;
            _root.Add(_friend);

            // ---- top bar
            TopY = TopBarY();
            MidY = MidBarY();
            BarY = MidY + 27f;
            var (pill, amount) = El.CoinsPill(_root, true);
            El.Rect(pill, 14, TopY, 108, 42);
            _coins = amount;
            El.Tap(pill, () => app.OpenShop(1));

            // the middle card: what the goal still needs, big, counting down, with its picture; under it the way to the stars.
            // It hangs below the notch or the Dynamic Island with clear air between them (Ahmed's iPhone, 26 December 2026:
            // the box used to start right at the island's lower edge); the dates and the pause button stay beside the island
            _goalBox = El.Box(null, _root);
            El.Rect(_goalBox, BoxX, MidY, BoxW, 56);
            _goalBox.style.backgroundColor = Color.white;
            _goalBox.style.borderBottomWidth = 4;
            _goalBox.style.borderBottomColor = new Color(0.86f, 0.81f, 0.74f);
            _goalBox.style.borderTopLeftRadius = _goalBox.style.borderTopRightRadius = _goalBox.style.borderBottomLeftRadius = _goalBox.style.borderBottomRightRadius = 18;
            _goalBox.pickingMode = PickingMode.Ignore;
            _goalRow = El.Box(null, _goalBox);
            El.Rect(_goalRow, 6, 2, BoxW - 12, 27);
            _goalRow.style.flexDirection = FlexDirection.RowReverse;
            _goalRow.style.alignItems = Align.Center;
            _goalRow.style.justifyContent = Justify.Center;
            _goalRow.pickingMode = PickingMode.Ignore;
            _goalIcon = El.Img("blocks/full/ruby_square", _goalRow, 27, 27);
            _goalIcon.style.marginLeft = 5;
            _goal = El.Text("", "h1", _goalRow, 19);
            _goal.style.color = new Color(0.76f, 0.18f, 0.27f);
            _goal.style.whiteSpace = WhiteSpace.NoWrap;
            _goal.style.marginTop = _goal.style.marginBottom = 0;
            // the level's name on a small dark chip under the dates; a windy level shows its wind there instead
            _level = El.Text("", "body", _root, 14);
            El.Rect(_level, 18, TopY + 46, 100, 20);
            _level.style.color = Color.white;
            _level.style.backgroundColor = new Color(0.17f, 0.11f, 0.22f, 0.72f);
            _level.style.borderTopLeftRadius = _level.style.borderTopRightRadius = _level.style.borderBottomLeftRadius = _level.style.borderBottomRightRadius = 10;
            _level.style.unityTextAlign = TextAnchor.MiddleCenter;
            _level.style.whiteSpace = WhiteSpace.NoWrap;
            _level.pickingMode = PickingMode.Ignore;

            // the star bar inside the card: a dark track, the gold fill and the stars in it
            var track = El.Box(null, _root);
            El.Rect(track, BarX - 4, BarY + 2, BarW + 8, 20);
            track.style.backgroundColor = new Color(0.24f, 0.18f, 0.31f);
            track.style.borderTopLeftRadius = track.style.borderTopRightRadius = track.style.borderBottomLeftRadius = track.style.borderBottomRightRadius = 10;
            track.pickingMode = PickingMode.Ignore;
            _track = track;
            // practice replays hide the score: a small «تمرين» chip sits where the star bar was
            _practice = El.Text("تمرين", "chip", _root, 14);
            El.Rect(_practice, BoxX + BoxW / 2f - 40, BarY + 1, 80, 22);
            _practice.style.borderTopLeftRadius = _practice.style.borderTopRightRadius = _practice.style.borderBottomLeftRadius = _practice.style.borderBottomRightRadius = 11;
            _practice.style.backgroundColor = new Color(0.18f, 0.72f, 0.6f, 0.95f);
            _practice.pickingMode = PickingMode.Ignore;
            _practice.style.display = DisplayStyle.None;
            _fill = El.Box(null, _root);
            El.Rect(_fill, BarX - 1, BarY + 5, 0, 14);
            _fill.style.backgroundColor = new Color(1f, 0.76f, 0.2f);
            _fill.style.borderTopLeftRadius = _fill.style.borderTopRightRadius = _fill.style.borderBottomLeftRadius = _fill.style.borderBottomRightRadius = 7;
            _fill.style.borderTopWidth = 4;
            _fill.style.borderTopColor = new Color(1f, 0.88f, 0.5f);
            _fill.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < 3; i++)
            {
                _stars[i] = El.Img("play/star_off", _root, 22, 21);
                El.Rect(_stars[i], BarX + BarW * StarAt[i] - 11, BarY + 1.5f, 22, 21);
            }

            var pause = El.Img("play/pause_button", _root, 52, 56);
            El.Rect(pause, 324, TopY, 52, 56);
            El.Tap(pause, () => app.Pause());

            // ---- danger: a red glow over the bottom rows when the dates are one row above the goat
            _danger = new EdgeGlow(new Color(0.95f, 0.13f, 0.13f, 0.3f));
            El.Rect(_danger, 0, 500, UiRoot.W, 230);
            _root.Add(_danger);
            _danger.style.display = DisplayStyle.None;
            // a windy level (Weather): a sandy chip under the coins, its arrow pointing the way the wind blows
            _windChip = El.Box(null, _root);
            El.Rect(_windChip, 18, TopY + 45, 100, 24);
            _windChip.style.flexDirection = FlexDirection.Row;
            _windChip.style.alignItems = Align.Center;
            _windChip.style.justifyContent = Justify.Center;
            _windChip.style.backgroundColor = new Color(0.93f, 0.8f, 0.55f, 0.92f);
            _windChip.style.borderTopLeftRadius = _windChip.style.borderTopRightRadius = _windChip.style.borderBottomLeftRadius = _windChip.style.borderBottomRightRadius = 14;
            _windChip.pickingMode = PickingMode.Ignore;
            _windArrow = new Glyph(Glyph.Kind.Play, new Color(0.45f, 0.28f, 0.12f));
            _windArrow.style.width = 16; _windArrow.style.height = 16;
            var wl = El.Text("عجاج", "h3", null, 14);
            wl.style.color = new Color(0.45f, 0.28f, 0.12f);
            wl.style.marginLeft = 4; wl.style.marginRight = 4;
            _windChip.Add(wl);
            _windChip.Add(_windArrow);
            _windChip.style.display = DisplayStyle.None;
            _dangerChip = El.Text("انتبه! العنز قرّبت", "chip", _root, 15);
            El.Rect(_dangerChip, 110, 470, 170, 30);
            _dangerChip.style.borderTopLeftRadius = _dangerChip.style.borderTopRightRadius = _dangerChip.style.borderBottomLeftRadius = _dangerChip.style.borderBottomRightRadius = 15;
            _dangerChip.style.backgroundColor = new Color(0.86f, 0.18f, 0.2f, 0.95f);
            _dangerChip.style.opacity = 0;
            _dangerChip.pickingMode = PickingMode.Ignore;

            _goatSign = El.Text("", "h3", _root, 14);
            El.Rect(_goatSign, 0, 697, 92, 25);
            _goatSign.style.unityTextAlign = TextAnchor.MiddleCenter;
            _goatSign.style.whiteSpace = WhiteSpace.NoWrap;
            _goatSign.style.borderTopLeftRadius = _goatSign.style.borderTopRightRadius = _goatSign.style.borderBottomLeftRadius = _goatSign.style.borderBottomRightRadius = 12;
            _goatSign.style.borderTopWidth = _goatSign.style.borderBottomWidth = _goatSign.style.borderLeftWidth = _goatSign.style.borderRightWidth = 2;
            _goatSign.style.borderTopColor = _goatSign.style.borderBottomColor = _goatSign.style.borderLeftColor = _goatSign.style.borderRightColor = new Color(0.45f, 0.28f, 0.12f);
            _goatSign.pickingMode = PickingMode.Ignore;
            _goatSign.style.display = DisplayStyle.None;

            // ---- bottom bar
            var bar = El.Img("play/bottombar_bg", _root, 394, 120);
            El.Rect(bar, -2, 726, 394, 120);
            bar.pickingMode = PickingMode.Position;
            float[] xs = { 22, 95, 169, 243 };   // four items and تسريع, evenly spread (the recall button is gone)
            for (int i = 0; i < 4; i++)
            {
                var item = (Item)i;
                var b = El.Img(El.ItemSprite(item), _root, 52, 56);
                El.Rect(b, xs[i], 745, 52, 56);
                El.Tap(b, () => OnItem(item));
                _items[i] = b;
                var badge = El.Img("play/badge", b, 23, 23);
                El.Rect(badge, 34, -8, 26, 26);
                _counts[i] = El.Text("", "white", badge, 14);
                El.Rect(_counts[i], 0, 0, 26, 25);
                var lockBg = El.Box(null, b);
                El.Rect(lockBg, 14, 12, 24, 24);
                lockBg.style.borderTopLeftRadius = lockBg.style.borderTopRightRadius = lockBg.style.borderBottomLeftRadius = lockBg.style.borderBottomRightRadius = 12;
                lockBg.style.backgroundColor = new Color(0.24f, 0.24f, 0.33f, 0.75f);
                var lockGlyph = new Glyph(Glyph.Kind.Lock, Color.white);
                El.Rect(lockGlyph, 4, 4, 16, 16);
                lockBg.Add(lockGlyph);
                _locks[i] = lockBg;
                var label = El.Text(Progress.ItemNames[i], "body", _root, 14);
                El.Rect(label, xs[i] - 10, 803, 72, 18);
            }
            // تسريع is a plain on/off toggle: when it is on, a glowing ring sits round the button and it stands a bit taller
            _speedRing = El.Box(null, _root);
            El.Rect(_speedRing, 311, 740, 62, 62);
            _speedRing.style.borderTopLeftRadius = _speedRing.style.borderTopRightRadius = _speedRing.style.borderBottomLeftRadius = _speedRing.style.borderBottomRightRadius = 31;
            _speedRing.style.borderTopWidth = _speedRing.style.borderBottomWidth = _speedRing.style.borderLeftWidth = _speedRing.style.borderRightWidth = 3;
            var ringInk = new Color(0.94f, 0.52f, 0.1f);          // deep orange: reads on the cream bar
            _speedRing.style.borderTopColor = _speedRing.style.borderBottomColor = _speedRing.style.borderLeftColor = _speedRing.style.borderRightColor = ringInk;
            _speedRing.style.backgroundColor = new Color(1f, 0.79f, 0.24f, 0.4f);
            _speedRing.pickingMode = PickingMode.Ignore;
            _speedRing.style.display = DisplayStyle.None;
            _speed = El.Img("play/btn_fast_forward", _root, 52, 56);
            El.Rect(_speed, 316, 745, 52, 56);
            El.Tap(_speed, () => app.Session.ToggleSpeed(), null);
            var sl = El.Text("تسريع", "body", _root, 14);
            El.Rect(sl, 306, 803, 72, 18);

            // ---- item hint and praise
            _hintBox = El.Box("chip", _root);
            El.Rect(_hintBox, 70, 690, 250, 30);
            _hintBox.style.flexDirection = FlexDirection.RowReverse;
            _hintBox.style.alignItems = Align.Center;
            _hintBox.style.justifyContent = Justify.Center;
            _hintBox.style.borderTopLeftRadius = _hintBox.style.borderTopRightRadius = _hintBox.style.borderBottomLeftRadius = _hintBox.style.borderBottomRightRadius = 15;
            _hint = El.Text("", "white", _hintBox, 14);
            var cancel = new Glyph(Glyph.Kind.Close, Color.white);
            cancel.style.width = 14; cancel.style.height = 14; cancel.style.marginRight = 10;
            _hintBox.Add(cancel);
            El.Tap(_hintBox, () => app.Session.CancelTargeting());
            _hintBox.style.display = DisplayStyle.None;

            // the kid's speech bubble and the live combo counter
            _bubble = El.Box(null, _root);
            _bubble.style.position = Position.Absolute;
            _bubble.style.backgroundColor = Color.white;
            _bubble.style.paddingLeft = 14; _bubble.style.paddingRight = 14;
            _bubble.style.height = 40;
            _bubble.style.justifyContent = Justify.Center;
            _bubble.style.borderTopLeftRadius = _bubble.style.borderTopRightRadius = _bubble.style.borderBottomLeftRadius = _bubble.style.borderBottomRightRadius = 20;
            _bubble.style.borderBottomWidth = 3;
            _bubble.style.borderBottomColor = new Color(0.85f, 0.87f, 0.92f);
            var tail = El.Box(null, _bubble);
            El.Rect(tail, 18, 28, 16, 16);
            tail.style.backgroundColor = Color.white;
            tail.style.rotate = new Rotate(45);
            _bubbleText = El.Text("", "h3", _bubble, 20);
            _bubbleText.style.color = new Color(0.24f, 0.24f, 0.33f);
            _bubble.style.opacity = 0;
            _bubble.pickingMode = PickingMode.Ignore;
            // the goat's bubble (update 1.7): cream with a brown edge, over her head, so it never reads as the kid's
            _goatBubble = El.Box(null, _root);
            _goatBubble.style.position = Position.Absolute;
            _goatBubble.style.backgroundColor = new Color(1f, 0.97f, 0.88f);
            _goatBubble.style.paddingLeft = 12; _goatBubble.style.paddingRight = 12;
            _goatBubble.style.height = 34;
            _goatBubble.style.justifyContent = Justify.Center;
            _goatBubble.style.borderTopLeftRadius = _goatBubble.style.borderTopRightRadius = _goatBubble.style.borderBottomLeftRadius = _goatBubble.style.borderBottomRightRadius = 17;
            _goatBubble.style.borderBottomWidth = _goatBubble.style.borderTopWidth = _goatBubble.style.borderLeftWidth = _goatBubble.style.borderRightWidth = 2;
            _goatBubble.style.borderBottomColor = _goatBubble.style.borderTopColor = _goatBubble.style.borderLeftColor = _goatBubble.style.borderRightColor = new Color(0.66f, 0.45f, 0.25f);
            _goatBubbleText = El.Text("", "h3", _goatBubble, 16);
            _goatBubbleText.style.color = new Color(0.45f, 0.28f, 0.12f);
            _goatBubble.style.opacity = 0;
            _goatBubble.pickingMode = PickingMode.Ignore;
            // «جولة اللقط» (update 1.7): the time left and the dates caught, over the board
            _roundBox = El.Box(null, _root);
            El.Rect(_roundBox, 75, 150, 240, 74);
            _roundBox.style.backgroundColor = new Color(1f, 0.97f, 0.88f, 0.95f);
            _roundBox.style.borderTopLeftRadius = _roundBox.style.borderTopRightRadius = _roundBox.style.borderBottomLeftRadius = _roundBox.style.borderBottomRightRadius = 20;
            _roundBox.style.borderBottomWidth = 4;
            _roundBox.style.borderBottomColor = new Color(0.93f, 0.74f, 0.33f);
            _roundBox.style.alignItems = Align.Center;
            _roundBox.style.justifyContent = Justify.Center;
            _roundBox.pickingMode = PickingMode.Ignore;
            var rt = El.Text("جولة اللقط! اسحب لقّط التمر", "h3", _roundBox, 16);
            rt.pickingMode = PickingMode.Ignore;
            var rrow = El.Box(null, _roundBox);
            rrow.style.flexDirection = FlexDirection.RowReverse;
            rrow.style.alignItems = Align.Center;
            rrow.pickingMode = PickingMode.Ignore;
            _roundText = El.Text("", "num", rrow, 22);           // the seconds left
            _roundText.pickingMode = PickingMode.Ignore;
            _roundText.style.marginLeft = 18;
            var rdate = El.Img("play/coin", rrow, 13, 18);
            rdate.pickingMode = PickingMode.Ignore;
            _roundCount = El.Text("", "num", rrow, 22);          // the dates caught
            _roundCount.pickingMode = PickingMode.Ignore;
            _roundCount.style.marginRight = 4;
            _roundBox.style.display = DisplayStyle.None;
            var comboRow = El.Box(null, _root);              // a full-width row that centres the pill, however wide it gets
            El.Rect(comboRow, 0, MidY + 60, 390, 34);
            comboRow.style.flexDirection = FlexDirection.Row;
            comboRow.style.justifyContent = Justify.Center;
            comboRow.style.alignItems = Align.FlexStart;
            comboRow.pickingMode = PickingMode.Ignore;
            _comboChip = El.Text("", "chip", comboRow, 15);
            _comboChip.style.minWidth = 100;
            _comboChip.style.height = StyleKeyword.Auto;
            _comboChip.style.minHeight = 26;
            _comboChip.style.paddingLeft = _comboChip.style.paddingRight = 12;
            _comboChip.style.whiteSpace = WhiteSpace.NoWrap;
            _comboChip.style.unityTextAlign = TextAnchor.MiddleCenter;
            _comboChip.style.borderTopLeftRadius = _comboChip.style.borderTopRightRadius = _comboChip.style.borderBottomLeftRadius = _comboChip.style.borderBottomRightRadius = 13;
            _comboChip.style.display = DisplayStyle.None;

            _praise = El.Text("", "h1", _root, 46);
            El.Rect(_praise, 0, 360, 390, 70);
            _praise.style.color = Color.white;
            _praise.style.textShadow = new TextShadow { offset = new Vector2(0, 3), blurRadius = 0, color = new Color(0.24f, 0.18f, 0.32f, 0.9f) };
            _praise.style.opacity = 0;

            // ---- tips (Tips): over the bars and the board, under the cards
            _tips = new TipBubble(_root, (tip, read) =>
            {
                if (!read) return;
                Tips.MarkRead(_app.Profile, tip);
                _app.Save();
            });
            Hide();
        }

        // ------------------------------------------------------------------ first-time hints

        VisualElement _hintFinger;
        Label _hintText;

        /// <summary>Level 1, first shot: a finger presses on the board and pulls down, with the words to go with it.</summary>
        public void ShowAimHint(bool on)
        {
            if (_hintFinger == null)
            {
                _hintFinger = El.Box(null, _root);
                El.Rect(_hintFinger, 0, 0, 34, 34);
                _hintFinger.style.backgroundColor = new Color(1, 1, 1, 0.85f);
                _hintFinger.style.borderTopLeftRadius = _hintFinger.style.borderTopRightRadius = _hintFinger.style.borderBottomLeftRadius = _hintFinger.style.borderBottomRightRadius = 17;
                _hintFinger.style.borderTopWidth = _hintFinger.style.borderBottomWidth = _hintFinger.style.borderLeftWidth = _hintFinger.style.borderRightWidth = 3;
                _hintFinger.style.borderTopColor = _hintFinger.style.borderBottomColor = _hintFinger.style.borderLeftColor = _hintFinger.style.borderRightColor = new Color(0.24f, 0.24f, 0.33f, 0.5f);
                _hintFinger.pickingMode = PickingMode.Ignore;
                _hintText = El.Text("اسحب لتحت وصوّب، واترك عشان تشوت", "chip", _root, 15);
                El.Rect(_hintText, 45, 470, 300, 32);
                _hintText.style.borderTopLeftRadius = _hintText.style.borderTopRightRadius = _hintText.style.borderBottomLeftRadius = _hintText.style.borderBottomRightRadius = 16;
            }
            _hintFinger.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            _hintText.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (!on) { Anim.Stop(_hintFinger); return; }
            void Loop()
            {
                if (_hintFinger.style.display == DisplayStyle.None) return;
                // press anywhere (here in the open sky, clear of the kid and the words), then pull down and a bit aside
                float x0 = Mathf.Clamp(_app.Session.KidX + 30, 80, 300), y0 = 320;
                Anim.Run(1.7f, k =>
                {
                    float press = Mathf.Clamp01(k / 0.15f);
                    float t = Mathf.Clamp01((k - 0.2f) / 0.6f);
                    _hintFinger.style.left = x0 - 17 + Mathf.Lerp(0, 34, Anim.InOut(t));
                    _hintFinger.style.top = y0 - 17 + Mathf.Lerp(0, 120, Anim.InOut(t));
                    Anim.Scale(_hintFinger, Mathf.Lerp(1.25f, 1f, press));
                    _hintFinger.style.opacity = k < 0.1f ? k / 0.1f : k > 0.85f ? (1f - k) / 0.15f : 1f;
                }, Loop, 0f, _hintFinger);
            }
            Loop();
        }

        // ------------------------------------------------------------------ tips

        /// <summary>
        /// One tip a turn at most while aiming (Tips.Next), a moment after the aim starts and only once the screen is clear:
        /// no card, no loading curtain, no item being placed, no finger down for an aim; it goes when the shot goes. The تسريع
        /// tip comes instead while a kick has been in the air a few seconds, when the button works, and goes with the turn.
        /// </summary>
        void TickTips(Profile p, PlaySession s, TurnLoop loop)
        {
            if (loop != _tipLoop) { _tipLoop = loop; _tipTurn = _flyTurn = _phaseTurn = -1; _tips.Clear(); }
            bool flying = loop.Phase == Phase.Flying;
            if (_tips.Showing)
            {
                var cur = _tips.Current;
                if (cur.whileFlying ? !flying || s.FastOn : loop.Phase != Phase.Aim || s.Targeting != null)
                    _tips.Hide(cur.whileFlying && flying && s.FastOn);       // pressing تسريع reads it
                return;
            }
            if (loop.Phase != Phase.Aim && !flying) return;
            int turn = loop.Turn;
            if (turn == (flying ? _flyTurn : _tipTurn)) return;
            if (_phaseTurn != turn || _phaseFlying != flying) { _phaseTurn = turn; _phaseFlying = flying; _phaseSince = Time.unscaledTime; }
            if (!p.tutorialDone || _app.Ui.HasPopup || s.Paused || Loader.Busy || s.Targeting != null || s.Pulling)
            {
                _phaseSince = Time.unscaledTime;                // the wait starts again once the screen is clear
                return;
            }
            var tip = Tips.Next(p, loop.Level, loop.Board, turn, flying, out Block at);
            if (tip == null || (flying && s.FastOn))
            {
                if (flying) _flyTurn = turn; else _tipTurn = turn;
                if (tip != null) { Tips.MarkRead(p, tip); _app.Save(); }   // found تسريع on his own
                return;
            }
            // the rows settle first; on harvest day the banner goes first, and the nets land before the tip about them
            float wait = flying ? 2.5f : tip.net ? 3.5f : loop.Level.boss && turn == 1 ? 2.8f : 0.7f;
            if (Time.unscaledTime - _phaseSince < wait) return;
            if (flying) _flyTurn = turn; else _tipTurn = turn;
            _tips.Show(tip, TargetRect(tip, at), tip.target != TipTarget.LevelPill && tip.target != TipTarget.StarBar);
        }

        /// <summary>What a tip points at, in stage units (the same as board units).</summary>
        Rect? TargetRect(Tip tip, Block at)
        {
            switch (tip.target)
            {
                case TipTarget.Block:
                    if (at == null) return null;
                    return new Rect((float)at.Centre.X - 31f, (float)at.Centre.Y - 31f, 62f, 62f);
                case TipTarget.Goat: return new Rect(_app.Session.GoatX - 45f, 623f, 90f, 90f);     // she stands at y 668
                case TipTarget.LevelPill: return new Rect(BoxX - 4f, MidY - 4f, BoxW + 8f, 64f);
                case TipTarget.StarBar: return new Rect(BarX - 8f, BarY - 2f, BarW + 16f, 28f);
                case TipTarget.SpeedButton: return new Rect(306f, 737f, 72f, 72f);
                default: return null;
            }
        }

        readonly bool[] _lit = new bool[3];
        readonly bool[] _sel = new bool[4];
        readonly VisualElement _bubble;
        readonly Label _bubbleText, _comboChip;
        int _shownHits = -1;

        /// <summary>The kid says something: a speech bubble pops out above his head.</summary>
        public void ShowBubble(string text, int tier)
        {
            _bubbleText.text = text;
            int size = 18 + 3 * tier;
            _bubbleText.style.fontSize = size;
            float width = 28 + text.Length * size * 0.5f;            // rough Arabic width, so long lines stay on screen
            float x = Mathf.Clamp(_app.Session.KidX - 40, 8, Mathf.Max(8, UiRoot.W - 8 - width));
            _bubble.style.left = x;
            _bubble.style.top = 545 - 6 * tier;                      // just above the teen's hair
            Anim.Run(1.5f, k =>
            {
                _bubble.style.opacity = k < 0.1f ? k / 0.1f : k > 0.8f ? (1f - k) / 0.2f : 1f;
                float s = k < 0.15f ? Mathf.LerpUnclamped(0.5f, 1f, Anim.OutBack(k / 0.15f, 3f)) : 1f;
                Anim.Scale(_bubble, s);
                _bubble.style.translate = new Translate(0, -k * 10f);
            }, () => _bubble.style.opacity = 0, 0f, _bubble);
        }

        VisualElement _windChip;
        Glyph _windArrow;
        VisualElement _goatBubble;
        Label _goatBubbleText;

        VisualElement _roundBox;
        Label _roundText, _roundCount;
        int _roundShownSec = -1;

        /// <summary>«جولة اللقط» (PlaySession.CatchRound): seconds left and dates caught; a negative time hides it.</summary>
        public void ShowCatchRound(float secondsLeft, int caught)
        {
            if (secondsLeft < 0f) { Anim.PopOut(_roundBox, () => _roundBox.style.display = DisplayStyle.None); _roundShownSec = -1; return; }
            if (_roundBox.style.display == DisplayStyle.None) { _roundBox.style.display = DisplayStyle.Flex; Anim.PopIn(_roundBox); }
            int sec = Mathf.CeilToInt(secondsLeft);
            _roundText.text = Ar.Digits(sec) + " ث";
            _roundCount.text = Ar.Digits(caught);
            _roundText.style.color = sec <= 3 ? new Color(0.94f, 0.24f, 0.33f) : new Color(0.45f, 0.28f, 0.12f);
            if (sec != _roundShownSec && sec <= 3) Anim.Stamp(_roundText, 0f);
            _roundShownSec = sec;
        }

        /// <summary>The goat teases (PlaySession.GoatSaid): her bubble over her head for a moment.</summary>
        public void ShowGoatBubble(string text, float goatX)
        {
            _goatBubbleText.text = text;
            float width = 24 + text.Length * 8f;
            _goatBubble.style.left = Mathf.Clamp(goatX - width / 2f, 8, Mathf.Max(8, UiRoot.W - 8 - width));
            _goatBubble.style.top = 588;
            Anim.Run(1.7f, k =>
            {
                _goatBubble.style.opacity = k < 0.1f ? k / 0.1f : k > 0.8f ? (1f - k) / 0.2f : 1f;
                Anim.Scale(_goatBubble, k < 0.15f ? Mathf.LerpUnclamped(0.5f, 1f, Anim.OutBack(k / 0.15f, 3f)) : 1f);
                _goatBubble.style.translate = new Translate(0, -k * 8f);
            }, () => _goatBubble.style.opacity = 0, 0f, _goatBubble);
        }

        /// <summary>A combo tier was crossed: bubble, a pump of the counter, and the big word for tier 3.</summary>
        public void OnCombo(int tier, string line)
        {
            ShowBubble(line, tier);
            Anim.Stamp(_comboChip, 0f);
            if (tier >= 3)
            {
                _praise.text = "كومبو أسطوري!";
                Anim.Run(1.3f, k =>
                {
                    _praise.style.opacity = k < 0.12f ? k / 0.12f : k > 0.75f ? (1f - k) / 0.25f : 1f;
                    Anim.Scale(_praise, k < 0.2f ? Mathf.LerpUnclamped(0.3f, 1.1f, Anim.OutBack(k / 0.2f, 3f)) : 1.1f);
                }, () => _praise.style.opacity = 0, 0f, _praise);
            }
        }

        /// <summary>The dates just came within one row of the goat: say so once, the glow keeps pulsing in Tick.</summary>
        public void OnDanger(bool on)
        {
            if (!on || !Visible) return;
            Anim.Run(2.2f, k =>
            {
                _dangerChip.style.opacity = k < 0.1f ? k / 0.1f : k > 0.8f ? (1f - k) / 0.2f : 1f;
                Anim.Scale(_dangerChip, k < 0.15f ? Mathf.LerpUnclamped(0.5f, 1f, Anim.OutBack(k / 0.15f, 3f)) : 1f);
            }, () => _dangerChip.style.opacity = 0, 0.2f, _dangerChip);
        }

        /// <summary>Another one toward the goal: the box jumps and flashes gold.</summary>
        public void Bump()
        {
            Anim.Run(0.28f, k =>
            {
                Anim.Scale(_goalRow, 1f + 0.13f * Mathf.Sin(k * Mathf.PI));
                _goalBox.style.backgroundColor = Color.Lerp(new Color(1f, 0.87f, 0.45f), Color.white, k);
            }, () => { Anim.Scale(_goalRow, 1f); _goalBox.style.backgroundColor = Color.white; }, 0f, _goalBox);
        }

        /// <summary>The middle of the goal box in board units: where the sparks of a broken bunch fly to.</summary>
        public Vector2 GoalAt => new Vector2(BoxX + BoxW / 2f + 48f, MidY + 16f);

        public void Show()
        {
            _shownLeftOf = null;
            _root.style.display = DisplayStyle.Flex;
            _shownCoins = -1;
            _dangerK = 0f;
            _danger.style.display = DisplayStyle.None;
            _dangerChip.style.opacity = 0;
            Anim.Stop(_roundBox);                              // a level left in the middle of «جولة اللقط»
            _roundBox.style.display = DisplayStyle.None;
            _roundShownSec = -1;
            _speedShown = false;
            _speedRing.style.display = DisplayStyle.None;
            Anim.Scale(_speed, 1f);
            for (int i = 0; i < 3; i++) { _lit[i] = false; El.SetImg(_stars[i], "play/star_off", 22, 21); }
            var loop = _app.Session.Loop;
            _practicing = loop != null && loop.Options.practice;
            bool endless = loop != null && loop.Level.endless;       // «بلا نهاية» has no stars: the turn is the score
            var bar = _practicing || endless ? DisplayStyle.None : DisplayStyle.Flex;
            _track.style.display = bar;
            _fill.style.display = bar;
            for (int i = 0; i < 3; i++) _stars[i].style.display = bar;
            _practice.style.display = _practicing ? DisplayStyle.Flex : DisplayStyle.None;
        }
        public void Hide() { _root.style.display = DisplayStyle.None; _tips?.Clear(); }
        public bool Visible => _root.style.display == DisplayStyle.Flex;

        void OnItem(Item item)
        {
            var p = _app.Profile;
            var s = _app.Session;
            if (s.Loop == null || s.Loop.Phase != Phase.Aim || s.ItemInAir) return;
            if (!Progress.ItemOpen(p, item))
            {
                _app.Ui.Toast(Progress.ItemNames[(int)item] + " يفتح في " + Ar.Level(Progress.IntroLevel(item)));
                return;
            }
            if (p.items[(int)item] <= 0)
            {
                _app.OfferItem(item);
                return;
            }
            if (PlaySession.NeedsTarget(item))
            {
                s.StartItem(item);
                return;
            }
            if (s.StartItem(item))
            {
                Progress.UseItem(p, item);
                _app.Save();
            }
            else if (item == Item.Faz3a) _app.Ui.Toast("الجيران ماسكين السعف هالدور");
        }

        /// <summary>The session finished using a targeted item: take it from the bag.</summary>
        public void OnItemUsed(Item item)
        {
            if (PlaySession.NeedsTarget(item))
            {
                Progress.UseItem(_app.Profile, item);
                _app.Save();
            }
        }

        public void ShowPraise(Praise p)
        {
            string text = Scoring.PraiseText(p);
            if (string.IsNullOrEmpty(text)) return;
            _praise.text = text;
            Sound.I?.Play("praise", 0.8f);
            Anim.Run(1.2f, k =>
            {
                _praise.style.opacity = k < 0.15f ? k / 0.15f : k > 0.75f ? (1f - k) / 0.25f : 1f;
                float s = k < 0.2f ? Mathf.LerpUnclamped(0.4f, 1f, Anim.OutBack(k / 0.2f, 3f)) : 1f + (k - 0.2f) * 0.08f;
                Anim.Scale(_praise, s);
                _praise.style.translate = new Translate(0, -k * 20f);
            }, () => _praise.style.opacity = 0, 0f, _praise);
        }

        public void Tick()
        {
            if (!Visible) return;
            var p = _app.Profile;
            var s = _app.Session;
            var loop = s.Loop;
            if (loop == null) return;
            float wind = s.Wind;
            _windChip.style.display = wind != 0f ? DisplayStyle.Flex : DisplayStyle.None;
            _level.style.display = wind != 0f ? DisplayStyle.None : DisplayStyle.Flex;
            if (wind != 0f) _windArrow.style.rotate = new Rotate(wind > 0f ? 180f : 0f);     // the Play triangle points left
            int coins = Juice.HeldCoins ?? p.coins;                  // held back while coins fly into the counter
            if (_shownCoins != coins) { El.SetCoins(_coins, coins); _shownCoins = coins; }
            // the very first aim: show the drag hint until the first kick
            bool wantHint = !p.tutorialDone && loop.Level.id == 1 && loop.Phase == Phase.Aim && loop.Turn == 1;
            if (wantHint != (_hintFinger != null && _hintFinger.style.display == DisplayStyle.Flex)) ShowAimHint(wantHint);
            if (!p.tutorialDone && loop.Phase == Phase.Flying) { p.tutorialDone = true; _app.Save(); }
            TickTips(p, s, loop);
            TickFriend(s);
            var L = loop.Level;
            _level.text = LevelLibraryName(L);
            var (done, needed) = loop.GoalProgress;
            _goal.text = L.endless ? "الدور " + Ar.Digits(loop.Turn) : Ar.GoalLeft(L, done, needed);
            int left = needed - done;
            if (_shownLeftOf != loop)
            {
                _shownLeftOf = loop; _shownLeft = left;
                El.SetImg(_goalIcon, L.goal == GoalType.CollectGold ? "blocks/full/gold_circle" : L.goal == GoalType.SurviveTurns || L.endless ? "goat/calm" : "blocks/full/ruby_square", 27, 27);
            }
            else if (left != _shownLeft)
            {
                bool fewer = left < _shownLeft;
                _shownLeft = left;
                // bunches send a spark that makes the box jump when it lands (App); a turn survived has none
                if (fewer && L.goal == GoalType.SurviveTurns && !L.endless) Bump();
            }
            // how many turns until the dates reach her, on a sign she wears
            int turns = loop.Phase == Phase.Aim ? loop.Board.TurnsToGoat() + (loop.HoldingRows ? 1 : 0) : 0;
            if (turns > 9) turns = 0;
            _goatSign.style.display = turns > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (turns > 0)
            {
                _goatSign.style.left = Mathf.Clamp(s.GoatX - 46f, 6f, UiRoot.W - 98f);
                if (turns != _shownTurns)
                {
                    _goatSign.text = turns == 1 ? "الدور الجاي!" : "بعد " + Ar.Turns(turns);
                    _goatSign.style.backgroundColor = turns == 1 ? new Color(0.88f, 0.2f, 0.24f) : turns <= 3 ? new Color(1f, 0.86f, 0.5f) : Color.white;
                    _goatSign.style.color = turns == 1 ? Color.white : new Color(0.24f, 0.24f, 0.33f);
                    Anim.Stamp(_goatSign, 0f);
                }
            }
            _shownTurns = turns;

            // score toward the stars (not in a practice replay): the stars come at half of two stars, two stars and three
            // stars. Their markers sit evenly along the bar and the fill runs piecewise between them, so it reaches each
            // marker as its score is passed. Spaced by score, close lines put two stars on top of each other (the weekly
            // challenge on the developer's phone, 1.4.0).
            int score = _practicing ? 0 : loop.Phase == Phase.Won ? loop.FinalScore : loop.Score;
            float[] marks = { Mathf.Max(1, L.twoStars) * 0.5f, Mathf.Max(1, L.twoStars), Mathf.Max(1, L.threeStars) };
            _fill.style.width = BarW * StarFill(score, marks);
            for (int i = 0; i < 3; i++)
            {
                float x = BarX + BarW * StarAt[i] - 11;
                _stars[i].style.left = x;
                bool lit = score >= marks[i];
                if (lit != _lit[i])
                {
                    _lit[i] = lit;
                    El.SetImg(_stars[i], lit ? "play/star_on" : "play/star_off", 22, 21);
                    if (lit) { Anim.Stamp(_stars[i], 0f); Sound.I?.Play("star_" + (i + 1), 0.6f); }
                }
            }

            for (int i = 0; i < 4; i++)
            {
                var item = (Item)i;
                bool open = Progress.ItemOpen(p, item);
                int n = p.items[i];
                _locks[i].style.display = open ? DisplayStyle.None : DisplayStyle.Flex;
                _counts[i].parent.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
                _counts[i].text = n > 0 ? Ar.Digits(n) : "+";
                bool usable = open && loop.Phase == Phase.Aim;
                _items[i].style.opacity = !open ? 0.45f : usable ? 1f : 0.6f;
                bool selected = s.Targeting == item;
                if (selected != _sel[i]) { _sel[i] = selected; Anim.Scale(_items[i], selected ? 1.12f : 1f); }
            }
            bool flying = loop.Phase == Phase.Flying;
            var combo = s.CurrentCombo;
            bool showCombo = flying && combo.Tier >= 1;
            _comboChip.style.display = showCombo ? DisplayStyle.Flex : DisplayStyle.None;
            if (showCombo && combo.Hits != _shownHits)
            {
                _shownHits = combo.Hits;
                _comboChip.text = Ar.Digits(combo.Hits) + " ضربة!";
                _comboChip.style.fontSize = 14 + 2 * combo.Tier;
            }
            float dangerTarget = s.Danger && loop.Phase == Phase.Aim ? 1f : 0f;
            _dangerK = Mathf.MoveTowards(_dangerK, dangerTarget, Time.unscaledDeltaTime * (dangerTarget > 0 ? 2.5f : 4f));
            if (_dangerK > 0.001f)
            {
                _danger.style.display = DisplayStyle.Flex;
                _danger.style.opacity = _dangerK * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 5.5f));
            }
            else if (_danger.style.display != DisplayStyle.None) _danger.style.display = DisplayStyle.None;
            bool fast = s.FastOn;                                  // for this shot, until every ball is back
            if (fast != _speedShown)
            {
                _speedShown = fast;
                _speedRing.style.display = fast ? DisplayStyle.Flex : DisplayStyle.None;
                if (fast) Anim.Stamp(_speedRing, 0f);
                Anim.Scale(_speed, fast ? 1.08f : 1f);
            }
            if (fast) _speedRing.style.opacity = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f);
            _speed.style.opacity = flying || fast ? 1f : 0.7f;
            if (s.Targeting != null)
            {
                _hintBox.style.display = DisplayStyle.Flex;
                _hint.text = s.Targeting == Item.Slipper ? "اختر تمرة والنعال يكسرها" : "اختر مكان الحبحبة";
            }
            else _hintBox.style.display = DisplayStyle.None;
        }

        static string LevelLibraryName(LevelData L) => L.endless ? "بلا نهاية" : Meta.LevelLibrary.IsWeekly(L) ? "تحدي الأسبوع" : Meta.LevelLibrary.IsDaily(L) ? "تحدي اليوم" : Ar.Level(L.id);
    }
}
