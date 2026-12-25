using System;
using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.Meta;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI.Screens
{
    /// <summary>
    /// The farm map from the map concept: a tall scrolling date farm, one band per world, a winding sandy path with a
    /// round date tray per level, the kid on the current level, and fixed bars: coins, the star basket and settings on
    /// top; تحدي اليوم on the side; المتجر, الخريطة and الهدية at the bottom. Stars never block progress.
    /// </summary>
    public sealed class MapScreen
    {
        const float Step = 78f;            // vertical distance between trays
        const float TopPad = 420f, BottomPad = 330f;
        static readonly Color[] WorldSand =
        {
            new Color32(0xF3, 0xCB, 0x91, 0xFF), new Color32(0xCF, 0xE6, 0xA2, 0xFF), new Color32(0xF1, 0xC3, 0x84, 0xFF),
            new Color32(0xC8, 0xE4, 0xB4, 0xFF), new Color32(0xEC, 0xB0, 0x7E, 0xFF),
        };
        /// <summary>A region's ground colour, from the art set it is drawn with (Regions.Look).</summary>
        public static Color GroundOf(int world) => WorldSand[Regions.Look(world) - 1];

        readonly App _app;
        readonly VisualElement _root, _content, _top, _bottom;
        readonly ScrollView _scroll;
        readonly Label _coins, _starText, _dailyDay;
        readonly VisualElement _starFill, _basket, _basketBadge, _daily, _dailyLock, _giftDot;
        readonly List<VisualElement> _trays = new List<VisualElement>();
        readonly KidPortrait _kid;
        float _contentH;
        int _builtFor = -1;

        public MapScreen(App app)
        {
            _app = app;
            _root = new VisualElement { name = "map" };
            _root.style.position = Position.Absolute;
            _root.style.left = 0; _root.style.top = 0; _root.style.right = 0; _root.style.bottom = 0;
            _root.style.backgroundColor = WorldSand[0];
            app.Ui.Screens.Add(_root);

            _scroll = new ScrollView(ScrollViewMode.Vertical);
            _scroll.style.position = Position.Absolute;
            _scroll.style.left = 0; _scroll.style.top = 0; _scroll.style.right = 0; _scroll.style.bottom = 0;
            _scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            _scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
            _scroll.elasticity = 0.12f;
            _scroll.scrollDecelerationRate = 0.135f;
            _root.Add(_scroll);
            // the concept's soft light and vignette over the farm, under the bars
            var light = El.Img("map/overlay_light", _root, 390, 844);
            light.pickingMode = PickingMode.Ignore;
            light.style.position = Position.Absolute;
            light.style.left = 0; light.style.top = 0; light.style.right = 0; light.style.bottom = 0;
            light.style.width = StyleKeyword.Auto; light.style.height = StyleKeyword.Auto;
            light.style.backgroundSize = new BackgroundSize(new Length(100, LengthUnit.Percent), new Length(100, LengthUnit.Percent));
            light.style.opacity = 0.55f;   // the project blends in linear space, which makes the same alpha look stronger than on the web

            _contentH = TopPad + BottomPad + Step * (Profile.MaxLevel - 1) + BorderGap * (Chapters.Count - 1);
            _content = new VisualElement { name = "farm" };
            _content.style.width = new Length(100, LengthUnit.Percent);
            _content.style.height = _contentH;
            _scroll.Add(_content);
            var column = new VisualElement { name = "column", pickingMode = PickingMode.Ignore };
            column.style.position = Position.Absolute;
            column.style.top = 0; column.style.height = _contentH; column.style.width = UiRoot.W;
            column.style.left = new Length(50, LengthUnit.Percent);
            column.style.marginLeft = -UiRoot.W / 2f;
            _content.Add(column);
            BuildFarm(column);
            _kid = new KidPortrait(54f);
            column.Add(_kid);

            // ---- the goals banner (update 1.7): under the top bar, one goal at a time with its little bar; a tap opens its level
            _goal = El.Box(null, _root);
            _goal.style.position = Position.Absolute;
            _goal.style.left = new Length(50, LengthUnit.Percent);
            _goal.style.marginLeft = -150;
            _goal.style.top = 104; _goal.style.width = 300; _goal.style.height = 38;
            _goal.style.backgroundColor = new Color(1f, 0.98f, 0.92f, 0.94f);
            _goal.style.borderTopLeftRadius = _goal.style.borderTopRightRadius = _goal.style.borderBottomLeftRadius = _goal.style.borderBottomRightRadius = 19;
            _goal.style.borderBottomWidth = 3;
            _goal.style.borderBottomColor = new Color(0.92f, 0.82f, 0.62f);
            _goalText = El.Text("", "body", _goal, 13);
            El.Rect(_goalText, 10, 3, 280, 22);
            _goalText.style.unityTextAlign = TextAnchor.MiddleCenter;
            var gtrack = El.Box(null, _goal);
            El.Rect(gtrack, 60, 26, 180, 5);
            gtrack.style.backgroundColor = new Color(0.94f, 0.89f, 0.8f);
            gtrack.style.borderTopLeftRadius = gtrack.style.borderTopRightRadius = gtrack.style.borderBottomLeftRadius = gtrack.style.borderBottomRightRadius = 2.5f;
            _goalFill = El.Box(null, gtrack);
            El.Rect(_goalFill, 0, 0, 0, 5);
            _goalFill.style.backgroundColor = new Color(0.24f, 0.72f, 0.45f);
            _goalFill.style.borderTopLeftRadius = _goalFill.style.borderTopRightRadius = _goalFill.style.borderBottomLeftRadius = _goalFill.style.borderBottomRightRadius = 2.5f;
            El.Tap(_goal, () =>
            {
                if (_goals.Count == 0) return;
                var g = _goals[_goalIndex % _goals.Count];
                if (g.level > 0) app.OpenLevelCard(g.level);
            });

            // ---- fixed top bar
            _top = new VisualElement { pickingMode = PickingMode.Ignore };
            _top.style.position = Position.Absolute;
            // 12 units lower than the concept: on an iPhone the star meter sat under the Dynamic Island
            _top.style.top = 12; _top.style.height = 100; _top.style.width = UiRoot.W;
            _top.style.left = new Length(50, LengthUnit.Percent);
            _top.style.marginLeft = -UiRoot.W / 2f;
            _root.Add(_top);
            var (pill, amount) = El.CoinsPill(_top, false);
            El.Rect(pill, 14, 40, 108, 42);
            _coins = amount;
            El.Tap(pill, () => app.OpenShop(1));
            // The star meter. The concept's pill sprite (map/star_progress) has a meter painted into it, half full, so a
            // second meter drawn over it never lined up. The pill here is that sprite with the painted meter removed
            // (star_progress_plain), and the one meter is drawn exactly where the concept has it: a track with the fill
            // over it, both starting under the star.
            var prog = El.Img("map/star_progress_plain", _top, 144, 42);
            El.Rect(prog, 130, 40, 144, 42);
            var track = El.Box(null, prog);
            El.Rect(track, MeterX, MeterY, MeterW, MeterH);
            track.style.backgroundColor = (Color)new Color32(0xEF, 0xE6, 0xD6, 0xFF);
            track.style.borderTopLeftRadius = track.style.borderTopRightRadius = track.style.borderBottomLeftRadius = track.style.borderBottomRightRadius = MeterH / 2f;
            _starFill = El.Box(null, prog);
            El.Rect(_starFill, MeterX, MeterY, 0, MeterH);
            _starFill.style.backgroundColor = (Color)new Color32(0xFF, 0xC9, 0x3C, 0xFF);
            _starFill.style.borderTopLeftRadius = _starFill.style.borderTopRightRadius = _starFill.style.borderBottomLeftRadius = _starFill.style.borderBottomRightRadius = MeterH / 2f;
            El.Img("map/star_icon", prog, 25, 24).style.position = Position.Absolute;
            var icon = prog.ElementAt(prog.childCount - 1);
            El.Rect(icon, 3.5f, 6, 25, 24);
            _prog = prog;
            _starIcon = icon;
            _starText = El.Text("", "muted", prog, 12);
            El.Rect(_starText, 103, 0.5f, 40, 38);
            _basket = El.Img("map/date_basket", _top, 36, 32.5f);
            El.Rect(_basket, 272, 41.5f, 36, 32.5f);
            El.Tap(_basket, () => app.OpenChest());
            _basketBadge = El.Img("play/badge", _basket, 18, 18);
            El.Rect(_basketBadge, 24, -6, 18, 18);
            var bang = El.Text("!", "white", _basketBadge, 12);
            El.Rect(bang, 0, -1, 18, 18);
            var settings = El.Img("map/settings_button", _top, 48, 52);
            El.Rect(settings, 326, 36, 48, 52);
            El.Tap(settings, () => app.OpenSettings());

            // ---- تحدي اليوم
            _daily = El.Img("map/daily_challenge", _root, 72, 64);
            _daily.style.position = Position.Absolute;
            _daily.style.left = new Length(50, LengthUnit.Percent);
            _daily.style.marginLeft = -UiRoot.W / 2f + 18;
            _daily.style.bottom = 844 - 638;
            El.Tap(_daily, () => app.PlayDaily());
            _dailyDay = El.Text("", "h3", _daily, 17);
            El.Rect(_dailyDay, 14, 22, 44, 26);
            _dailyDay.style.color = new Color(0.24f, 0.24f, 0.33f);
            var plate = El.Img("map/daily_label_plate", _daily, 80, 26);
            El.Rect(plate, -4, 62, 80, 26);
            var pl = El.Text(Loc.Pick("تحدي اليوم", "Daily"), "white", plate, 13);       // the plate is small: one word in English
            El.Rect(pl, 0, 0, 80, 25);
            _dailyLock = El.Box(null, _daily);
            El.Rect(_dailyLock, 24, 18, 24, 24);
            _dailyLock.style.backgroundColor = new Color(0.24f, 0.24f, 0.33f, 0.8f);
            _dailyLock.style.borderTopLeftRadius = _dailyLock.style.borderTopRightRadius = _dailyLock.style.borderBottomLeftRadius = _dailyLock.style.borderBottomRightRadius = 12;
            var lg = new Glyph(Glyph.Kind.Lock, Color.white);
            El.Rect(lg, 4, 4, 16, 16);
            _dailyLock.Add(lg);

            // ---- مهمات اليوم, above تحدي اليوم
            _missions = El.Img("map/missions_button", _root, 72, 64);
            _missions.style.position = Position.Absolute;
            _missions.style.left = new Length(50, LengthUnit.Percent);
            _missions.style.marginLeft = -UiRoot.W / 2f + 18;
            _missions.style.bottom = 844 - 638 + 100;
            El.Tap(_missions, () => app.OpenMissions());
            var mplate = El.Img("map/daily_label_plate", _missions, 80, 26);
            El.Rect(mplate, -4, 62, 80, 26);
            var mpl = El.Text(Loc.Pick("المهمات", "Missions"), "white", mplate, 13);
            El.Rect(mpl, 0, 0, 80, 25);
            _missionsBadge = El.Img("play/badge", _missions, 20, 20);
            El.Rect(_missionsBadge, 54, -4, 20, 20);
            _missionsBadgeText = El.Text("", "white", _missionsBadge, 12);
            El.Rect(_missionsBadgeText, 0, -1, 20, 20);

            // ---- bottom navigation
            _bottom = new VisualElement();
            _bottom.style.position = Position.Absolute;
            _bottom.style.bottom = 0; _bottom.style.height = 78; _bottom.style.width = new Length(100, LengthUnit.Percent);
            _root.Add(_bottom);
            // the bar's picture has soft see-through edges, so the map showed in a thin gap beside and under it: a plain
            // strip in the bar's own colour lies behind it, edge to edge and down to the bottom of the screen
            var navFill = El.Box(null, _bottom);
            navFill.style.position = Position.Absolute;
            navFill.style.left = 0; navFill.style.right = 0; navFill.style.bottom = 0; navFill.style.height = 70;
            navFill.style.backgroundColor = (Color)new Color32(0xFF, 0xFA, 0xEE, 0xFF);     // measured from the bar on a phone
            navFill.pickingMode = PickingMode.Position;
            var nav = El.Img("map/nav_bar_bg", _bottom, 394, 78);
            nav.style.position = Position.Absolute;
            nav.style.left = 0; nav.style.right = 0; nav.style.bottom = 0; nav.style.width = new Length(100, LengthUnit.Percent);
            nav.pickingMode = PickingMode.Position;
            var navCol = new VisualElement { pickingMode = PickingMode.Ignore };
            navCol.style.position = Position.Absolute;
            navCol.style.bottom = 0; navCol.style.height = 78; navCol.style.width = UiRoot.W;
            navCol.style.left = new Length(50, LengthUnit.Percent);
            navCol.style.marginLeft = -UiRoot.W / 2f;
            _bottom.Add(navCol);
            // four buttons: المتجر, الإنجازات, الخريطة (lit: the page you are on), الهدية
            var hl = El.Img("map/nav_highlight", navCol, 96, 62);
            El.Rect(hl, 244 - 48, 8, 96, 62);
            NavButton(navCol, "map/nav_icon_shop", Loc.T("المتجر"), 49, () => app.OpenShop(0), 30.5f, 35.25f);
            _trophy = NavButton(navCol, "map/nav_icon_trophy", Loc.T("الإنجازات"), 146, () => app.OpenAchievements(), 36, 37);
            NavButton(navCol, "map/nav_icon_map", Loc.T("الخريطة"), 244, () => ScrollToCurrent(true), 26, 34);
            var gift = NavButton(navCol, "map/nav_icon_gift", Loc.T("الهدية"), 341, () => app.OpenGift(), 34, 35);
            _giftDot = gift;

            // ---- تحدي الأسبوع, on the right like تحدي اليوم on the left
            _weekly = El.Img("map/weekly_challenge", _root, 72, 64);
            _weekly.style.position = Position.Absolute;
            _weekly.style.left = new Length(50, LengthUnit.Percent);
            _weekly.style.marginLeft = UiRoot.W / 2f - 18 - 72;
            _weekly.style.bottom = 844 - 638;
            El.Tap(_weekly, () => app.PlayWeekly());
            var wplate = El.Img("map/daily_label_plate", _weekly, 88, 26);
            El.Rect(wplate, -8, 62, 88, 26);
            var wpl = El.Text(Loc.Pick("تحدي الأسبوع", "Weekly"), "white", wplate, 13);
            El.Rect(wpl, 0, 0, 88, 25);
            _weeklyLock = El.Box(null, _weekly);
            El.Rect(_weeklyLock, 24, 18, 24, 24);
            _weeklyLock.style.backgroundColor = new Color(0.24f, 0.24f, 0.33f, 0.8f);
            _weeklyLock.style.borderTopLeftRadius = _weeklyLock.style.borderTopRightRadius = _weeklyLock.style.borderBottomLeftRadius = _weeklyLock.style.borderBottomRightRadius = 12;
            var wlg = new Glyph(Glyph.Kind.Lock, Color.white);
            El.Rect(wlg, 4, 4, 16, 16);
            _weeklyLock.Add(wlg);
            // ---- «بلا نهاية», above تحدي الأسبوع (update 1.7)
            _endless = El.Img("map/endless_button", _root, 72, 64);
            _endless.style.position = Position.Absolute;
            _endless.style.left = new Length(50, LengthUnit.Percent);
            _endless.style.marginLeft = UiRoot.W / 2f - 18 - 72;
            _endless.style.bottom = 844 - 638 + 100;
            El.Tap(_endless, () => app.PlayEndless());
            var eplate = El.Img("map/daily_label_plate", _endless, 88, 26);
            El.Rect(eplate, -8, 62, 88, 26);
            var epl = El.Text(Loc.Pick("بلا نهاية", "Endless"), "white", eplate, 13);
            El.Rect(epl, 0, 0, 88, 25);
            _endlessLock = El.Box(null, _endless);
            El.Rect(_endlessLock, 24, 18, 24, 24);
            _endlessLock.style.backgroundColor = new Color(0.24f, 0.24f, 0.33f, 0.8f);
            _endlessLock.style.borderTopLeftRadius = _endlessLock.style.borderTopRightRadius = _endlessLock.style.borderBottomLeftRadius = _endlessLock.style.borderBottomRightRadius = 12;
            var elg = new Glyph(Glyph.Kind.Lock, Color.white);
            El.Rect(elg, 4, 4, 16, 16);
            _endlessLock.Add(elg);

            // ---- «دوري الحواري», under the missions button on the left (update 1.7)
            _league = El.Img("map/league_button", _root, 72, 64);
            _league.style.position = Position.Absolute;
            _league.style.left = new Length(50, LengthUnit.Percent);
            _league.style.marginLeft = -UiRoot.W / 2f + 18;
            _league.style.bottom = 844 - 638 + 200;
            El.Tap(_league, () => app.OpenLeague());
            var lgplate = El.Img("map/daily_label_plate", _league, 88, 26);
            El.Rect(lgplate, -8, 62, 88, 26);
            var lgpl = El.Text(Loc.Pick("الدوري", "League"), "white", lgplate, 13);
            El.Rect(lgpl, 0, 0, 88, 25);
            _leagueBadge = El.Img("play/badge", _league, 20, 20);
            El.Rect(_leagueBadge, 54, -4, 20, 20);
            var lgb = El.Text("!", "white", _leagueBadge, 12);
            El.Rect(lgb, 0, -1, 20, 20);

            // ---- «لقطة الأسبوع»: the featured حارة person, centre-bottom, with a «!» when this week's gift waits (update 1.7)
            _moment = El.Img("town/umsaad", _root, 64, 78);
            _moment.style.position = Position.Absolute;
            _moment.style.left = new Length(50, LengthUnit.Percent);
            _moment.style.marginLeft = -32;
            _moment.style.bottom = 844 - 638 + 2;
            El.Tap(_moment, () => app.OpenMoment());
            var momplate = El.Img("map/daily_label_plate", _moment, 84, 26);
            El.Rect(momplate, -10, 76, 84, 26);
            var mompl = El.Text(Loc.Pick("الحارة", "The alley"), "white", momplate, 12);
            El.Rect(mompl, 0, 0, 84, 25);
            _momentBadge = El.Img("play/badge", _moment, 20, 20);
            El.Rect(_momentBadge, 48, -4, 20, 20);
            var mbang = El.Text("!", "white", _momentBadge, 12);
            El.Rect(mbang, 0, -1, 20, 20);

            _weeklyBadge = El.Img("play/badge", _weekly, 20, 20);
            El.Rect(_weeklyBadge, 54, -4, 20, 20);
            var wb = El.Text("!", "white", _weeklyBadge, 12);
            El.Rect(wb, 0, -1, 20, 20);

            // ---- the season's greeting and bunting under the top bar (رمضان, the Eids, the national days)
            _seasonBand = new SeasonBand();
            _seasonBand.style.position = Position.Absolute;
            _seasonBand.style.top = 84;
            _seasonBand.style.height = 70;
            _seasonBand.style.width = UiRoot.W;
            _seasonBand.style.left = new Length(50, LengthUnit.Percent);
            _seasonBand.style.marginLeft = -UiRoot.W / 2f;
            _root.Add(_seasonBand);
            _top.BringToFront();

            // while the map celebrates a win (stars flying up, the kid hopping on), taps wait
            _blocker = new VisualElement { pickingMode = PickingMode.Position };
            _blocker.style.position = Position.Absolute;
            _blocker.style.left = 0; _blocker.style.top = 0; _blocker.style.right = 0; _blocker.style.bottom = 0;
            _blocker.style.display = DisplayStyle.None;
            _root.Add(_blocker);
            Hide();
        }

        readonly VisualElement _endless, _endlessLock;
        readonly VisualElement _league, _leagueBadge;
        readonly VisualElement _moment, _momentBadge;
        readonly VisualElement _weekly, _weeklyLock, _weeklyBadge, _trophy, _blocker, _prog, _starIcon;
        readonly VisualElement _missions, _missionsBadge;
        readonly Label _missionsBadgeText;
        readonly SeasonBand _seasonBand;

        VisualElement NavButton(VisualElement parent, string icon, string label, float cx, Action onTap, float w, float h)
        {
            var b = El.Box(null, parent);
            El.Rect(b, cx - 50, 6, 100, 66);
            var i = El.Img(icon, b, w, h);
            El.Rect(i, 50 - w / 2f, 4, w, h);
            var l = El.Text(label, "body", b, 14);
            El.Rect(l, 0, 42, 100, 22);
            El.Tap(b, onTap);
            return i;
        }

        // ------------------------------------------------------------------ the farm

        const float BorderGap = 84f;     // extra room at each world border for the gate and the world's ribbon

        public static float TrayY(int id, float contentH) => contentH - BottomPad - Step * (id - 1) - BorderGap * (Chapters.Of(id) - 1);

        public static float TrayX(int id) => PathX(id);

        /// <summary>A winding path: a slow sine with a little wobble, kept clear of the side buttons.</summary>
        public static float PathX(float id)
        {
            float t = (id - 1) * 0.55f;
            return 195f + 92f * Mathf.Sin(t) + 14f * Mathf.Sin(t * 2.3f + 1f);
        }

        /// <summary>The path's x at a height on the farm (straight between the trays around it).</summary>
        public static float PathXAt(float y, float contentH)
        {
            if (y >= TrayY(1, contentH)) return TrayX(1);
            for (int id = 1; id < Profile.MaxLevel; id++)
            {
                float ya = TrayY(id, contentH), yb = TrayY(id + 1, contentH);
                if (y <= ya && y >= yb) return Mathf.Lerp(TrayX(id), TrayX(id + 1), (ya - y) / (ya - yb));
            }
            return TrayX(Profile.MaxLevel);
        }

        /// <summary>The middle of the gap between the last tray of world w-1 and the first tray of world w.</summary>
        public static float BorderY(int w, float contentH) => (TrayY(Chapters.Last(w - 1), contentH) + TrayY(Chapters.First(w), contentH)) / 2f;

        /// <summary>Where a tray (with its stars or boss label) sits, for keeping scenery and ribbons off it.</summary>
        Rect TrayRect(int id)
        {
            float x = TrayX(id), y = TrayY(id, _contentH);
            return Progress.IsBoss(id) ? new Rect(x - 41, y - 43, 82, 112) : new Rect(x - 31, y - 31, 62, 78);
        }

        void BuildFarm(VisualElement column)
        {
            // ground from the map concept: sand, grass with canals, oasis ponds, red AlUla sand, wavy borders, patches
            column.Add(new MapGround(_contentH));
            column.Add(new MapPath(_contentH));
            var trays = new List<Rect>();
            for (int id = 1; id <= Profile.MaxLevel; id++) trays.Add(TrayRect(id));
            // a gate on the path at each border; the world's ribbon beside the path, clear of trays and gates
            var gates = new List<Rect>();
            for (int w = 2; w <= 5; w++)
            {
                float by = BorderY(w, _contentH);
                gates.Add(new Rect(PathXAt(by, _contentH) - 50, by + 22 - 59.25f, 100, 59.25f));
            }
            var ribbons = new List<Rect>();
            for (int w = 1; w <= 5; w++) ribbons.Add(RibbonRect(w, trays, gates));
            var taken = new List<Rect>(trays);
            taken.AddRange(gates);
            taken.AddRange(ribbons);
            PlaceScenery(column, taken);
            foreach (var g in gates)
            {
                var gate = El.Img("map/gate", column, g.width, g.height);
                El.Rect(gate, g.x, g.y, g.width, g.height);
            }
            for (int w = 1; w <= 5; w++) RoadSign(column, ribbons[w - 1], w);
            for (int id = 1; id <= Profile.MaxLevel; id++)
            {
                var tray = new VisualElement();
                tray.style.position = Position.Absolute;
                column.Add(tray);
                _trays.Add(tray);
                int level = id;
                El.Tap(tray, () => OnTray(level));
            }
        }

        public static readonly Color SignGreen = new Color32(0x0E, 0x7A, 0x45, 0xFF);

        /// <summary>
        /// A region's name on a green road sign (like the highway signs): the region big, its levels small, on two grey
        /// posts. Under level 1 for the first region, else just past the border, on the side away from the path.
        /// </summary>
        public static VisualElement RoadSign(VisualElement parent, Rect r, int w)
        {
            var root = new VisualElement { pickingMode = PickingMode.Ignore };
            root.style.position = Position.Absolute;
            El.Rect(root, r.x, r.y, r.width, r.height);
            parent.Add(root);
            foreach (float px in new[] { r.width * 0.24f, r.width * 0.76f - 6f })
            {
                var post = El.Box(null, root);
                El.Rect(post, px, SignH - 4, 6, r.height - SignH + 4);
                post.style.backgroundColor = (Color)new Color32(0x8E, 0x96, 0xAA, 0xFF);
            }
            var plate = El.Box(null, root);
            El.Rect(plate, 0, 0, r.width, SignH);
            plate.style.backgroundColor = SignGreen;
            plate.style.borderTopLeftRadius = plate.style.borderTopRightRadius = plate.style.borderBottomLeftRadius = plate.style.borderBottomRightRadius = 9;
            plate.style.borderTopWidth = plate.style.borderBottomWidth = plate.style.borderLeftWidth = plate.style.borderRightWidth = 3;
            plate.style.borderTopColor = plate.style.borderBottomColor = plate.style.borderLeftColor = plate.style.borderRightColor = Color.white;
            var name = El.Text(Generator.WorldNames[w - 1], "white", plate, w == 5 ? 19 : 22);
            El.Rect(name, 0, 2, r.width - 6, 30);
            var sub = El.Text(Loc.T("المستويات ") + Ar.RegionLevels(w), "white", plate, 12);
            El.Rect(sub, 0, 29, r.width - 6, 17);
            sub.style.color = (Color)new Color32(0xCF, 0xF2, 0xDE, 0xFF);
            return root;
        }

        const float SignW = 172, SignH = 50, SignTotalH = 64;

        /// <summary>Where a region's road sign stands: under level 1 for the first region, else just above its gate, on the side away from the path.</summary>
        Rect RibbonRect(int w, List<Rect> trays, List<Rect> gates)
        {
            const float rw = SignW, rh = SignTotalH;
            if (w == 1) return new Rect(390 - rw, TrayY(1, _contentH) + 52, rw, rh);
            float by = BorderY(w, _contentH);
            foreach (float dy in new[] { -112f, -150f, -190f, -230f, -270f })
            {
                float top = by + dy;
                float x = PathXAt(top + rh / 2f, _contentH) > 195 ? 0 : 390 - rw;
                var r = new Rect(x, top, rw, rh);
                if (!trays.Exists(t => t.Overlaps(r)) && !gates.Exists(g => g.Overlaps(r))) return r;
            }
            return new Rect(PathXAt(by - 94, _contentH) > 195 ? 0 : 390 - rw, by - 112, rw, rh);
        }

        // townsfolk and animals from the town art, at their size on the concept map
        static readonly (string sprite, float scale)[] PropsHara =
        {
            ("town/cat1", 0.32f), ("town/cat2", 0.36f), ("town/goat2", 0.42f), ("town/goat1", 0.38f),
            ("town/grandpa", 0.4f), ("town/sleepcat", 0.32f), ("town/sparrow1", 0.34f), ("town/bike", 0.36f),
        };
        static readonly (string sprite, float scale)[] PropsFarm =
        {
            ("town/goat1", 0.38f), ("town/goat2", 0.42f), ("town/sparrow1", 0.34f), ("town/sparrow2", 0.34f), ("town/grandpa", 0.4f),
        };
        static readonly (string sprite, float scale)[] PropsMarket =
        {
            ("town/date_mat", 0.9f), ("town/coffee", 0.42f), ("town/umsaad", 0.38f), ("town/cat1", 0.32f),
            ("town/truck", 0.34f), ("town/grandpa", 0.4f), ("town/cat2", 0.36f), ("town/sparrow1", 0.34f),
        };
        static readonly (string sprite, float scale)[] PropsOasis =
        {
            ("town/goat2", 0.42f), ("town/sparrow2", 0.34f), ("town/falcon", 0.36f), ("town/coffee", 0.42f), ("town/cat2", 0.36f),
        };
        static readonly (string sprite, float scale)[] PropsUla =
        {
            ("town/balloon1", 0.75f), ("town/balloon2", 0.8f), ("town/falcon", 0.36f), ("town/truck", 0.34f), ("town/goat1", 0.38f),
            ("town/balloon1", 0.75f), ("town/balloon2", 0.8f), ("town/sparrow2", 0.34f), ("town/bike", 0.36f), ("town/coffee", 0.42f),
        };

        /// <summary>
        /// What grows or stands beside the path in each world: palms everywhere (thickest on the palm farm and at the
        /// oasis), mud houses and towers in الحارة and the market, date mats and coffee in سوق التمور, balloons over العلا.
        /// </summary>
        static string PickScenery(int w, SeededRandom rng, out float scale)
        {
            double r = rng.NextDouble();
            float palmScale = (float)rng.Range(0.95, 1.25);
            string palm = "map/palm_" + (1 + rng.Next(14)).ToString("00");
            (string sprite, float scale) Prop((string, float)[] list) => list[rng.Next(list.Length)];
            (string sprite, float scale) pick;
            switch (w)
            {
                case 1:
                    pick = r < 0.42 ? (palm, palmScale) : r < 0.62 ? ("map/house_" + (1 + rng.Next(3)), 0.9f)
                         : r < 0.68 ? ("map/tower", 0.9f) : Prop(PropsHara);
                    break;
                case 2:
                    pick = r < 0.74 ? (palm, palmScale) : Prop(PropsFarm);
                    break;
                case 3:
                    pick = r < 0.3 ? (palm, palmScale) : r < 0.55 ? ("town/house_" + (1 + rng.Next(4)), 0.85f)
                         : r < 0.62 ? ("town/tower", 0.85f) : Prop(PropsMarket);
                    break;
                case 4:
                    pick = r < 0.66 ? (palm, palmScale) : Prop(PropsOasis);
                    break;
                default:
                    pick = r < 0.36 ? (palm, palmScale) : r < 0.46 ? ("map/tower", 0.9f) : Prop(PropsUla);
                    break;
            }
            scale = pick.sprite.StartsWith("town/") && !pick.sprite.Contains("house") && !pick.sprite.Contains("tower") ? pick.scale * 1.15f : pick.scale;
            return pick.sprite;
        }

        void PlaceScenery(VisualElement column, List<Rect> taken)
        {
            var rng = new SeededRandom(2026);
            var items = new List<(Rect r, string sprite)>();
            for (int id = 1; id <= Profile.MaxLevel; id++)
            {
                int w = Progress.WorldOf(id);
                float y0 = TrayY(id, _contentH);
                int tries = Regions.IsGreen(w) ? 5 : 4;
                for (int k = 0; k < tries; k++)
                {
                    string sprite = PickScenery(Regions.Look(w), rng, out float scale);
                    var s = Sprites.Get(sprite);
                    if (s == null) continue;
                    Vector2 size = Sprites.Size(s) * scale;
                    bool palm = sprite.StartsWith("map/palm");
                    float baseY = y0 + (float)rng.Range(-Step * 0.55, Step * 0.55);
                    if (sprite.StartsWith("town/balloon")) baseY -= 30;
                    float px = PathXAt(baseY, _contentH);
                    bool left = rng.Chance(px > 195 ? 0.75 : 0.25);
                    // a palm's trunk keeps off the path but its crown may lean over the edge; the rest stays clear
                    float clear = palm ? 36f : 24f + size.x / 2f;
                    float lo = left ? 4 + size.x * 0.25f : px + clear;
                    float hi = left ? px - clear : 386 - size.x * 0.25f;
                    if (hi - lo < 4) continue;
                    float x = (float)rng.Range(lo, hi);
                    var r = new Rect(x - size.x / 2f, baseY - size.y, size.x, size.y);
                    if (taken.Exists(t => t.Overlaps(r))) continue;
                    // the same house, person or animal never twice within a screen's third
                    if (!palm && items.Exists(o => o.sprite == sprite && Mathf.Abs(o.r.yMax - r.yMax) < 260f)) continue;
                    bool crowded = items.Exists(o =>
                    {
                        if (!o.r.Overlaps(r)) return false;
                        float ix = Mathf.Min(o.r.xMax, r.xMax) - Mathf.Max(o.r.xMin, r.xMin);
                        float iy = Mathf.Min(o.r.yMax, r.yMax) - Mathf.Max(o.r.yMin, r.yMin);
                        float small = Mathf.Min(o.r.width * o.r.height, r.width * r.height);
                        bool bothPalms = palm && o.sprite.StartsWith("map/palm");
                        return ix * iy > small * (bothPalms ? 0.32f : 0.12f);
                    });
                    if (crowded) continue;
                    items.Add((r, sprite));
                }
            }
            // farther up first, so nearer things overlap them
            items.Sort((a, b) => a.r.yMax.CompareTo(b.r.yMax));
            foreach (var (r, sprite) in items)
            {
                var deco = El.Img(sprite, column, r.width, r.height);
                El.Rect(deco, r.x, r.y, r.width, r.height);
                if (sprite.StartsWith("town/balloon")) Anim.Bob(deco, 4f, 2.4f);
                else AddLiving(deco, sprite, r);
            }
            _flyLayer = column;
        }

        // ---- the living map: palms sway, animals hop and peck, the truck and the bike potter about, birds fly over ----

        enum LifeKind { Palm, Hopper, Pecker, Sleeper, Person, Driver, Glider }

        sealed class Living
        {
            public VisualElement el;
            public LifeKind kind;
            public float phase, top, bottom;
        }

        readonly List<Living> _living = new List<Living>();
        VisualElement _flyLayer;
        float _lifeT, _flyT = 4f;

        void AddLiving(VisualElement el, string sprite, Rect r)
        {
            LifeKind kind;
            if (sprite.StartsWith("map/palm")) kind = LifeKind.Palm;
            else if (sprite.Contains("goat") || sprite == "town/cat1" || sprite == "town/cat2") kind = LifeKind.Hopper;
            else if (sprite.Contains("sparrow")) kind = LifeKind.Pecker;
            else if (sprite.Contains("sleepcat")) kind = LifeKind.Sleeper;
            else if (sprite.Contains("grandpa") || sprite.Contains("umsaad")) kind = LifeKind.Person;
            else if (sprite.Contains("truck") || sprite.Contains("bike")) kind = LifeKind.Driver;
            else if (sprite.Contains("falcon")) kind = LifeKind.Glider;
            else return;
            // palms bend from the foot of the trunk, people and animals from their feet
            el.style.transformOrigin = new TransformOrigin(new Length(50, LengthUnit.Percent), new Length(100, LengthUnit.Percent));
            _living.Add(new Living { el = el, kind = kind, phase = (r.x * 0.37f + r.y * 0.011f) % 50f, top = r.yMin, bottom = r.yMax });
        }

        /// <summary>Moves only what is on screen (and a little beyond), so a long map costs the same as a short one.</summary>
        void TickLiving(float dt)
        {
            _lifeT += dt;
            float viewTop = _scroll.scrollOffset.y - 80f, viewBottom = _scroll.scrollOffset.y + _scroll.layout.height + 80f;
            // a breath of wind that comes and goes, so the palms don't sway in lockstep forever
            float gust = 0.6f + 0.4f * Mathf.Sin(_lifeT * 0.23f);
            foreach (var l in _living)
            {
                if (l.bottom < viewTop || l.top > viewBottom) continue;
                float t = _lifeT + l.phase;
                switch (l.kind)
                {
                    case LifeKind.Palm:
                        l.el.style.rotate = new Rotate(Mathf.Sin(t * 0.9f) * 1.8f * gust + Mathf.Sin(t * 2.3f) * 0.4f);
                        break;
                    case LifeKind.Hopper:
                    {
                        // a little hop now and then, between long still spells
                        float c = t % 5.5f;
                        float hop = c < 0.45f ? Mathf.Sin(c / 0.45f * Mathf.PI) * 7f : 0f;
                        l.el.style.translate = new Translate(0, -hop);
                        float sq = c < 0.45f ? 1f + 0.06f * Mathf.Sin(c / 0.45f * Mathf.PI) : 1f;
                        l.el.style.scale = new Scale(new Vector3(2f - sq, sq, 1f));
                        break;
                    }
                    case LifeKind.Pecker:
                    {
                        // two quick pecks at the ground, then a look around
                        float c = t % 3.2f;
                        float peck = c < 0.5f ? Mathf.Abs(Mathf.Sin(c / 0.5f * Mathf.PI * 2f)) * 14f : Mathf.Sin(t * 1.3f) * 3f;
                        l.el.style.rotate = new Rotate(peck);
                        break;
                    }
                    case LifeKind.Sleeper:
                        l.el.style.scale = new Scale(new Vector3(1f, 1f + 0.035f * Mathf.Sin(t * 1.6f), 1f));
                        break;
                    case LifeKind.Person:
                        l.el.style.rotate = new Rotate(Mathf.Sin(t * 0.7f) * 1.6f);
                        break;
                    case LifeKind.Driver:
                    {
                        // potters to and fro along its bit of road, facing the way it goes
                        float x = Mathf.Sin(t * 0.3f) * 16f;
                        float dir = Mathf.Cos(t * 0.3f);
                        l.el.style.translate = new Translate(x, -Mathf.Abs(Mathf.Sin(t * 9f)) * 1.2f * Mathf.Abs(dir));
                        l.el.style.scale = new Scale(new Vector3(dir >= 0f ? 1f : -1f, 1f, 1f));
                        break;
                    }
                    case LifeKind.Glider:
                    {
                        l.el.style.translate = new Translate(Mathf.Cos(t * 0.5f) * 12f, Mathf.Sin(t * 1f) * 5f);
                        l.el.style.scale = new Scale(new Vector3(1f, 0.82f + 0.18f * Mathf.Abs(Mathf.Sin(t * 3f)), 1f));
                        break;
                    }
                }
            }
            // every so often a falcon, or a pair of sparrows, crosses the screen
            _flyT -= dt;
            if (_flyT <= 0f && _flyLayer != null && _scroll.layout.height > 0)
            {
                _flyT = UnityEngine.Random.Range(9f, 16f);
                SendFlyer();
            }
        }

        void SendFlyer()
        {
            bool falcon = UnityEngine.Random.value < 0.4f;
            bool toRight = UnityEngine.Random.value < 0.5f;
            float y = _scroll.scrollOffset.y + UnityEngine.Random.Range(170f, Mathf.Max(200f, _scroll.layout.height - 260f));
            int count = falcon ? 1 : 2;
            for (int i = 0; i < count; i++)
            {
                string sprite = falcon ? "town/falcon" : (toRight ? "town/sparrow2" : "town/sparrow1");
                var s = Sprites.Get(sprite);
                if (s == null) return;
                Vector2 size = Sprites.Size(s) * (falcon ? 0.3f : 0.24f);
                var bird = El.Img(sprite, _flyLayer, size.x, size.y);
                bird.pickingMode = PickingMode.Ignore;
                float yy = y + i * 26f, lag = i * 0.35f;
                float from = toRight ? -size.x - 10f : UiRoot.W + 10f, to = toRight ? UiRoot.W + 10f : -size.x - 10f;
                El.Rect(bird, from, yy, size.x, size.y);
                float dur = falcon ? 8f : 5.5f, ph = i * 1.7f;
                Anim.Run(dur, k =>
                {
                    bird.style.left = Mathf.Lerp(from, to, k);
                    bird.style.top = yy + Mathf.Sin(k * Mathf.PI * 2f + ph) * (falcon ? 10f : 16f);
                    float flap = falcon ? 0.8f + 0.2f * Mathf.Abs(Mathf.Sin(k * dur * 2.4f)) : 1f;
                    bird.style.scale = new Scale(new Vector3(1f, flap, 1f));
                    if (!falcon) bird.style.rotate = new Rotate(Mathf.Sin(k * dur * 11f + ph) * 6f);
                }, () => bird.RemoveFromHierarchy(), lag);
            }
        }

        void OnTray(int id)
        {
            var p = _app.Profile;
            if (!Progress.IsOpen(p, id))
            {
                Anim.Shake(_trays[id - 1]);
                Cards.UnlockAll(_app);          // says which level comes first, and offers to open them all
                return;
            }
            _app.OpenLevelCard(id);
        }

        /// <summary>A win to celebrate when the map comes back: the stars it earned fly up, and a first clear moves the kid on.</summary>
        public sealed class Celebration
        {
            public int level, oldStars, newStars;
            public bool advance;         // the frontier level was beaten: the kid hops to the next tray
        }

        Celebration _hold;               // while set, the map still shows the moment before the win

        int ShownStars(int id) => _hold != null && id == _hold.level ? _hold.oldStars : _app.Profile.stars[id];
        int ShownCurrent() => _hold != null && _hold.advance ? _hold.level : Progress.Current(_app.Profile);
        int Gained => _hold == null ? 0 : Mathf.Max(0, _hold.newStars - _hold.oldStars);

        Vector2 KidFeet(int id)
        {
            float kx = TrayX(id), ky = TrayY(id, _contentH);
            return new Vector2(kx < 250 ? kx + 48 : kx - 48, ky + 26);
        }

        // the star meter inside its pill (UI units from the pill's corner), as in the concept: it starts under the star
        // icon, whose right tip is at MeterShown, and runs to just before the count
        const float MeterX = 16f, MeterY = 14f, MeterW = 85.5f, MeterH = 11f, MeterShown = 28.5f;

        void ShowStarMeter(int totalStars)
        {
            int have = Mathf.Clamp(totalStars - _app.Profile.chests * Progress.ChestEvery, 0, Progress.ChestEvery);
            _starText.text = Ar.Digits(have) + "/" + Ar.Digits(Progress.ChestEvery);
            // no stars: only the track. From the first star the fill's round end shows past the star icon, then grows
            // in even steps to the end of the track
            float first = MeterShown - MeterX + MeterH / 2f;
            _starFill.style.width = have <= 0 ? 0f : Mathf.Lerp(first, MeterW, have / (float)Progress.ChestEvery);
            _starFill.style.display = have <= 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>Redraw trays, stars, the kid and the bars from the profile.</summary>
        public void Refresh()
        {
            var p = _app.Profile;
            int current = ShownCurrent();
            bool all = _hold == null && Progress.AllBeaten(p);
            for (int id = 1; id <= Profile.MaxLevel; id++) DrawTray(_trays[id - 1], id, ShownStars(id), current, all);
            var feet = KidFeet(current);
            _kid.Dress(p);
            _kid.Feet(feet.x, feet.y);
            Anim.Bob(_kid, 3f, 1.2f);
            El.SetCoins(_coins, p.coins);
            ShowStarMeter(Progress.TotalStars(p) - Gained);
            bool ready = _hold == null && Progress.ChestReady(p);
            _basketBadge.style.display = ready ? DisplayStyle.Flex : DisplayStyle.None;
            if (ready) Anim.Pulse(_basket, 0.1f, 0.9f); else { Anim.Stop(_basket); Anim.Scale(_basket, 1f); }
            bool dailyOpen = Progress.DailyOpen(p);
            _dailyLock.style.display = dailyOpen ? DisplayStyle.None : DisplayStyle.Flex;
            _endlessLock.style.display = Endless.IsOpen(_app.Profile) ? DisplayStyle.None : DisplayStyle.Flex;
            _dailyDay.text = dailyOpen ? (Progress.DailyDone(p, Progress.DayKey(DateTime.Now)) ? "✓" : Ar.Digits(DateTime.Now.Day)) : "";
            _daily.style.opacity = dailyOpen ? 1f : 0.75f;
            bool gift = Progress.GiftReady(p, Progress.DayKey(DateTime.Now));
            // the icon's red dot means a gift is waiting, so once today's gift is taken the plain box shows instead
            El.SetImg(_giftDot, gift ? "map/nav_icon_gift" : "map/nav_icon_gift_plain", 34, 35);
            _giftDot.style.unityBackgroundImageTintColor = Color.white;
            if (gift) Anim.Bob(_giftDot, 2.5f, 0.8f); else Anim.Stop(_giftDot);
            bool weeklyOpen = Progress.WeeklyOpen(p);
            _weeklyLock.style.display = weeklyOpen ? DisplayStyle.None : DisplayStyle.Flex;
            _weekly.style.opacity = weeklyOpen ? 1f : 0.75f;
            bool prize = weeklyOpen && p.weeklyWinWeek != Progress.WeekKey(DateTime.Now);
            _weeklyBadge.style.display = prize ? DisplayStyle.Flex : DisplayStyle.None;
            _goals = Goals.For(p);
            _goalIndex = 0; _goalT = 0f;
            ShowGoal();
            // مهمات اليوم: hidden until they open; a red count of the prizes waiting to be taken
            bool missionsOpen = _hold == null && Missions.Open(p);
            _missions.style.display = Missions.Open(p) ? DisplayStyle.Flex : DisplayStyle.None;
            int waiting = missionsOpen ? Missions.Waiting(p) : 0;
            _missionsBadge.style.display = waiting > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _missionsBadgeText.text = Ar.Digits(waiting);
            if (waiting > 0) Anim.Pulse(_missions, 0.08f, 0.9f); else { Anim.Stop(_missions); Anim.Scale(_missions, 1f); }
            RefreshEvents(p);
            _seasonBand.Refresh();
            _builtFor = current;
        }

        /// <summary>The weekly events: دوري الحواري when it is open and لقطة الأسبوع, each with its red badge.</summary>
        void RefreshEvents(Profile p)
        {
            bool league = _hold == null && Alhaq.Core.League.Open(p);
            _league.style.display = league ? DisplayStyle.Flex : DisplayStyle.None;
            bool prize = league && Alhaq.Core.League.PrizeReady(p);
            _leagueBadge.style.display = prize ? DisplayStyle.Flex : DisplayStyle.None;
            if (prize) Anim.Pulse(_league, 0.07f, 0.9f); else { Anim.Stop(_league); Anim.Scale(_league, 1f); }

            bool moment = _hold == null && Alhaq.Core.Moments.Open(p);
            _moment.style.display = moment ? DisplayStyle.Flex : DisplayStyle.None;
            if (moment)
            {
                var m = Alhaq.Core.Moments.ThisWeek(DateTime.Now);
                _moment.style.backgroundImage = new StyleBackground(Sprites.Get(Alhaq.Core.Folk.Find(m.folk).sprite));
                bool g = Alhaq.Core.Moments.GiftReady(p, DateTime.Now);
                _momentBadge.style.display = g ? DisplayStyle.Flex : DisplayStyle.None;
                if (g) Anim.Pulse(_moment, 0.07f, 0.9f); else { Anim.Stop(_moment); Anim.Scale(_moment, 1f); }
            }
        }

        void DrawTray(VisualElement tray, int id, int stars, int current, bool allBeaten)
        {
            tray.Clear();
            bool boss = Progress.IsBoss(id);
            bool done = stars > 0;
            bool open = id <= current;
            float x = TrayX(id), y = TrayY(id, _contentH);
            if (boss)
            {
                El.Rect(tray, x - 37, y - 40, 74.25f, 77.25f);
                El.SetImg(tray, "map/tray_boss", 74.25f, 77.25f);
                tray.style.opacity = open ? 1f : 0.7f;
                var label = El.Img("map/tray_boss_label", tray, 38.25f, 24.25f);
                El.Rect(label, 18, 60, 38.25f, 24.25f);
                var n = El.Text(Ar.Digits(id), "white", label, 13);
                El.Rect(n, 0, 0, 38, 23);
            }
            else if (id == current && !allBeaten)
            {
                El.Rect(tray, x - 35, y - 35, 70.25f, 70.25f);
                El.SetImg(tray, "map/tray_current", 70.25f, 70.25f);
                var ring = El.Img("map/tray_current_ring", tray, 70.25f, 70.25f);
                El.Rect(ring, 0, 0, 70.25f, 70.25f);
                PulseRing(ring);
                var n = El.Text(Ar.Digits(id), "h2", tray, 22);
                El.Rect(n, 0, 12, 70, 40);
                n.style.color = new Color(0.47f, 0.26f, 0.06f);
            }
            else
            {
                El.Rect(tray, x - 26, y - 28, 52.25f, 54.75f);
                El.SetImg(tray, done ? "map/tray_done" : "map/tray_locked", 52.25f, 54.75f);
                var n = El.Text(Ar.Digits(id), "h3", tray, 19);
                El.Rect(n, 0, 6, 52, 36);
                n.style.color = done ? new Color(0.47f, 0.26f, 0.06f) : new Color(0.62f, 0.58f, 0.52f);
            }
            if (done && !boss)
            {
                for (int s = 0; s < 3; s++)
                {
                    var star = El.Img(s < stars ? "map/star_on" : "map/star_off", tray, 17, 16.5f);
                    star.name = "star" + s;
                    float sx = 26 + (s - 1) * 17f, sy = 50 + (s == 1 ? 4 : 0);
                    El.Rect(star, sx - 8.5f, sy, 17, 16.5f);
                }
            }
            if (done && boss)
            {
                var row = El.Stars(stars, 16, tray, "map/star_on", "map/star_off");
                El.Rect(row, 0, 86, 74, 18);
            }
        }

        /// <summary>Where a tray's star slot is, in the map root's coordinates (for the stars that fly up).</summary>
        Vector2 StarSlot(int id, int s)
        {
            var tray = _trays[id - 1];
            Vector2 origin = tray.worldBound.position - _root.worldBound.position;
            if (Progress.IsBoss(id)) return origin + new Vector2(37f + (s - 1) * 20f, 95f);
            return origin + new Vector2(26f + (s - 1) * 17f, 58f + (s == 1 ? 4f : 0f));
        }

        /// <summary>
        /// The win plays out on the map: the tray stamps its new stars and copies fly up to the star basket's meter, which
        /// fills as each lands; after a first clear the kid hops along the path to the next tray, which pops open.
        /// </summary>
        void Celebrate(Celebration c, Action then)
        {
            var p = _app.Profile;
            int gained = Mathf.Max(0, c.newStars - c.oldStars);
            int current = c.advance ? c.level : Progress.Current(p);
            _hold = new Celebration { level = c.level, oldStars = c.newStars, newStars = c.newStars, advance = c.advance };
            var tray = _trays[c.level - 1];
            // the beaten tray turns gold at once (the kid still stands beside it until he hops on)
            DrawTray(tray, c.level, c.newStars, c.advance ? c.level + 1 : current, false);
            Anim.Run(0.3f, k => Anim.Scale(tray, 1f + 0.12f * Mathf.Sin(k * Mathf.PI)), () => Anim.Scale(tray, 1f), 0f, tray);
            int shown = Progress.TotalStars(p) - gained;
            Vector2 to = _starIcon.worldBound.center - _root.worldBound.position;
            for (int i = 0; i < gained; i++)
            {
                int s = c.oldStars + i;
                var slot = tray.Q("star" + s);
                if (slot != null) Anim.Stamp(slot, 0.05f + 0.2f * i);
                Vector2 from = StarSlot(c.level, s);
                var star = El.Img("map/star_on", _root, 26, 25);
                star.style.position = Position.Absolute;
                star.pickingMode = PickingMode.Ignore;
                star.style.left = from.x - 13f;
                star.style.top = from.y - 12.5f;
                Anim.Scale(star, 0f);
                Vector2 bend = Vector2.Lerp(from, to, 0.5f) + new Vector2(from.x > 195f ? -60f : 60f, -40f);
                float delay = 0.12f + 0.2f * i;
                int k0 = i;
                Anim.Run(0.22f, k => Anim.Scale(star, 1.35f * Anim.OutBack(k, 2.4f)), () =>
                {
                    Sound.I?.Play("star_fly", 0.55f, 1f + 0.06f * k0, 0.02f);
                    Anim.Run(0.6f, k =>
                    {
                        float e = Anim.InOut(k);
                        Vector2 q = Vector2.Lerp(Vector2.Lerp(from, bend, e), Vector2.Lerp(bend, to, e), e);
                        star.style.left = q.x - 13f;
                        star.style.top = q.y - 12.5f;
                        Anim.Scale(star, Mathf.Lerp(1.35f, 0.85f, k));
                        star.style.rotate = new Rotate(360f * e);
                    }, () =>
                    {
                        star.RemoveFromHierarchy();
                        shown++;
                        ShowStarMeter(shown);
                        Sound.I?.Play("star_" + Mathf.Clamp(k0 + 1, 1, 3), 0.7f);
                        Anim.Run(0.25f, k => Anim.Scale(_prog, 1f + 0.12f * Mathf.Sin(k * Mathf.PI)), () => Anim.Scale(_prog, 1f), 0f, _prog);
                    }, 0f, star);
                }, delay, star);
            }
            float wait = gained > 0 ? 0.12f + 0.2f * gained + 0.22f + 0.6f + 0.15f : 0.15f;
            if (c.advance && c.level < Profile.MaxLevel) Anim.Run(0.01f, null, () => Hop(c, then), wait);
            else Anim.Run(0.01f, null, () => Finish(then), wait);
        }

        void Hop(Celebration c, Action then)
        {
            var p = _app.Profile;
            int a = c.level, b = c.level + 1;
            Vector2 from = KidFeet(a), to = KidFeet(b);
            ScrollToLevel(b, true);
            const int hops = 3;
            int last = -1;
            Anim.Run(0.9f, k =>
            {
                Vector2 q = Vector2.Lerp(from, to, Anim.InOut(k));
                float lift = Mathf.Abs(Mathf.Sin(k * Mathf.PI * hops)) * 22f;
                _kid.Feet(q.x, q.y - lift);
                int h = Mathf.Min(hops - 1, Mathf.FloorToInt(k * hops));
                if (h != last) { last = h; Sound.I?.Play("hop", 0.7f, 1f + 0.08f * h, 0.02f); }
            }, () =>
            {
                _hold = null;
                int current = Progress.Current(p);
                bool all = Progress.AllBeaten(p);
                DrawTray(_trays[a - 1], a, p.stars[a], current, all);
                var fresh = _trays[b - 1];
                DrawTray(fresh, b, p.stars[b], current, all);
                Anim.Run(0.4f, k => Anim.Scale(fresh, Mathf.LerpUnclamped(0.3f, 1f, Anim.OutBack(k, 2.6f))), () => Anim.Scale(fresh, 1f), 0f, fresh);
                Sound.I?.Play("unlock", 0.8f);
                if (Regions.IsRegionStart(b)) RegionWelcome(Progress.WorldOf(b), () => Finish(then));
                else Anim.Run(0.01f, null, () => Finish(then), 0.5f);
            }, 0f, _blocker);
        }

        /// <summary>
        /// Crossing into a new region for the first time: a big green road sign drops in over the map with the region's
        /// name and levels («أهلًا بك في القصيم»), holds, then lifts away.
        /// </summary>
        void RegionWelcome(int world, Action then)
        {
            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            shade.style.position = Position.Absolute;
            shade.style.left = 0; shade.style.top = 0; shade.style.right = 0; shade.style.bottom = 0;
            shade.style.backgroundColor = new Color(0.1f, 0.12f, 0.2f, 0f);
            _root.Add(shade);
            const float w = 270, h = 132;
            var sign = new VisualElement { pickingMode = PickingMode.Ignore };
            sign.style.position = Position.Absolute;
            El.Rect(sign, 0, 300, w, h + 36);
            sign.style.left = new Length(50, LengthUnit.Percent);        // the middle of the screen on wide ones (iPad) too
            sign.style.marginLeft = -w / 2f;
            shade.Add(sign);
            foreach (float px in new[] { w * 0.26f, w * 0.74f - 8f })
            {
                var post = El.Box(null, sign);
                El.Rect(post, px, h - 6, 8, 42);
                post.style.backgroundColor = (Color)new Color32(0x8E, 0x96, 0xAA, 0xFF);
            }
            var plate = El.Box(null, sign);
            El.Rect(plate, 0, 0, w, h);
            plate.style.backgroundColor = SignGreen;
            plate.style.borderTopLeftRadius = plate.style.borderTopRightRadius = plate.style.borderBottomLeftRadius = plate.style.borderBottomRightRadius = 14;
            plate.style.borderTopWidth = plate.style.borderBottomWidth = plate.style.borderLeftWidth = plate.style.borderRightWidth = 4;
            plate.style.borderTopColor = plate.style.borderBottomColor = plate.style.borderLeftColor = plate.style.borderRightColor = Color.white;
            var hello = El.Text(Loc.T("أهلًا بك في"), "white", plate, 17);
            El.Rect(hello, 0, 10, w - 8, 24);
            hello.style.color = (Color)new Color32(0xCF, 0xF2, 0xDE, 0xFF);
            var name = El.Text(Generator.WorldNames[world - 1], "white", plate, world == 5 ? 34 : 40);
            El.Rect(name, 0, 34, w - 8, 52);
            var sub = El.Text(Loc.T("المستويات ") + Ar.RegionLevels(world), "white", plate, 15);
            El.Rect(sub, 0, 90, w - 8, 24);
            sub.style.color = (Color)new Color32(0xCF, 0xF2, 0xDE, 0xFF);
            sign.style.translate = new Translate(0, -420f);            // off screen until the drop starts
            Sound.I?.PlayLater("achievement", 0.35f, 0.9f);
            Sound.I?.Buzz(30);
            Anim.Run(2.6f, k =>
            {
                float drop = k < 0.18f ? Mathf.LerpUnclamped(-260f, 0f, Anim.OutBack(k / 0.18f, 1.8f)) : 0f;
                float lift = k > 0.84f ? (k - 0.84f) / 0.16f : 0f;
                sign.style.translate = new Translate(0, drop - lift * 320f);
                shade.style.backgroundColor = new Color(0.1f, 0.12f, 0.2f, 0.35f * Mathf.Clamp01(Mathf.Min(k / 0.12f, (1f - k) / 0.16f)));
            }, () => { shade.RemoveFromHierarchy(); then?.Invoke(); }, 0.35f, shade);
        }

        void Finish(Action then)
        {
            _hold = null;
            _blocker.style.display = DisplayStyle.None;
            Refresh();
            then?.Invoke();
        }

        void PulseRing(VisualElement ring)
        {
            void Loop()
            {
                if (ring.panel == null) return;
                Anim.Run(1.3f, k =>
                {
                    Anim.Scale(ring, 1f + 0.14f * k);
                    ring.style.opacity = 1f - k;
                }, Loop, 0f, ring);
            }
            Loop();
        }

        Celebration _pending;

        /// <summary>Show the map; with a celebration it waits on the moment before the win until PlayCelebration.</summary>
        public void Show(Celebration c = null)
        {
            _root.style.display = DisplayStyle.Flex;
            _hold = c;
            _pending = c;
            Refresh();
            if (c == null)
            {
                _blocker.style.display = DisplayStyle.None;
                ScrollToCurrent(false);
                return;
            }
            ScrollToLevel(c.level, false);
            _blocker.style.display = DisplayStyle.Flex;
            _blocker.BringToFront();
        }

        /// <summary>Play the waiting win (stars fly up, the kid hops on), then run then (the next level card, say).</summary>
        public void PlayCelebration(Action then)
        {
            var c = _pending;
            _pending = null;
            if (c == null) { then?.Invoke(); return; }
            Anim.Run(0.01f, null, () => Celebrate(c, then), 0.2f, _blocker);
        }

        public void Hide() => _root.style.display = DisplayStyle.None;
        public bool Visible => _root.style.display == DisplayStyle.Flex;
        /// <summary>A win is being played out (or waits for the curtain): taps, back and other cards wait for it.</summary>
        public bool Celebrating => _blocker.style.display == DisplayStyle.Flex;

        public void ScrollToCurrent(bool smooth) => ScrollToLevel(Progress.Current(_app.Profile), smooth);

        void ScrollToLevel(int id, bool smooth)
        {
            float y = TrayY(id, _contentH);
            void Go()
            {
                float viewH = _scroll.layout.height;
                if (float.IsNaN(viewH) || viewH <= 0) viewH = UiRoot.H;
                float target = Mathf.Clamp(y - viewH * 0.55f, 0, Mathf.Max(0, _contentH - viewH));
                if (!smooth) { _scroll.scrollOffset = new Vector2(0, target); return; }
                float from = _scroll.scrollOffset.y;
                Anim.Run(0.5f, k => _scroll.scrollOffset = new Vector2(0, Mathf.Lerp(from, target, Anim.InOut(k))), null, 0f, _scroll);
            }
            if (_scroll.layout.height > 0) Go();
            else _scroll.schedule.Execute(Go).ExecuteLater(30);
        }

        VisualElement _goal, _goalFill;
        Label _goalText;
        System.Collections.Generic.List<Goal> _goals = new System.Collections.Generic.List<Goal>();
        int _goalIndex;
        float _goalT;

        void ShowGoal()
        {
            if (_goals.Count == 0) { _goal.style.display = DisplayStyle.None; return; }
            _goal.style.display = DisplayStyle.Flex;
            var g = _goals[_goalIndex % _goals.Count];
            _goalText.text = Loc.T(g.text).Replace("{0}", Ar.Digits(g.number)).Replace("{1}", g.name != null ? Loc.T(g.name) : "");
            float k = g.need > 0 ? Mathf.Clamp01(g.have / (float)g.need) : 0f;
            _goalFill.style.width = 180 * k;
            Anim.Stamp(_goal, 0f);
        }

        public void Tick()
        {
            if (!Visible) return;
            // the goals take turns every six seconds
            _goalT += Time.unscaledDeltaTime;
            TickLiving(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            if (_goals.Count > 1 && _goalT > 6f) { _goalT = 0f; _goalIndex++; ShowGoal(); }
            if (_shownCoins != _app.Profile.coins) { El.SetCoins(_coins, _app.Profile.coins); _shownCoins = _app.Profile.coins; }
        }

        int _shownCoins = -1;
    }

    /// <summary>
    /// The season under the map's top bar: a rope with فوانيس in Ramadan, green-and-white pennants on National Day and
    /// Founding Day, bright pennants for the Eids, and the greeting in the middle. Nothing shows the rest of the year.
    /// </summary>
    public sealed class SeasonBand : VisualElement
    {
        Season _season = (Season)(-1);
        readonly Label _greeting;
        readonly List<VisualElement> _lanterns = new List<VisualElement>();
        static readonly Color Rope = new Color(0.45f, 0.32f, 0.22f);
        static readonly Color SaudiGreen = new Color(0f, 0.55f, 0.3f);

        public SeasonBand()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            _greeting = El.Text("", "chip", this, 14);
            El.Rect(_greeting, 110, 26, 170, 28);
            _greeting.style.borderTopLeftRadius = _greeting.style.borderTopRightRadius = _greeting.style.borderBottomLeftRadius = _greeting.style.borderBottomRightRadius = 14;
            _greeting.style.unityTextAlign = TextAnchor.MiddleCenter;
            _greeting.pickingMode = PickingMode.Ignore;
            schedule.Execute(Swing).Every(33);
        }

        static Vector2 RopeAt(float k) => new Vector2(Mathf.Lerp(-8f, 398f, k), 4f + 22f * 4f * k * (1f - k));

        public void Refresh()
        {
            var s = Seasons.Now;
            style.display = s == Season.None ? DisplayStyle.None : DisplayStyle.Flex;
            if (s == _season) return;
            _season = s;
            foreach (var l in _lanterns) l.RemoveFromHierarchy();
            _lanterns.Clear();
            _greeting.text = Seasons.Greeting(s, DateTime.Now);
            _greeting.style.backgroundColor = s == Season.Ramadan ? new Color(0.3f, 0.2f, 0.48f, 0.95f)
                                            : Seasons.Green(s) ? new Color(0f, 0.5f, 0.28f, 0.95f) : new Color(0.93f, 0.33f, 0.36f, 0.95f);
            if (s == Season.Ramadan)
            {
                foreach (float k in new[] { 0.08f, 0.2f, 0.32f, 0.68f, 0.8f, 0.92f })
                {
                    var at = RopeAt(k);
                    var holder = new VisualElement { pickingMode = PickingMode.Ignore };
                    holder.style.position = Position.Absolute;
                    holder.style.left = at.x - 9f;
                    holder.style.top = at.y;
                    holder.style.width = 18f;
                    holder.style.height = 44f;
                    holder.style.transformOrigin = new TransformOrigin(Length.Percent(50), 0);
                    var str = new VisualElement { pickingMode = PickingMode.Ignore };
                    str.style.position = Position.Absolute;
                    str.style.left = 8.5f; str.style.top = 0; str.style.width = 1.2f; str.style.height = 10f;
                    str.style.backgroundColor = Rope;
                    holder.Add(str);
                    var lamp = El.Img("town/lantern", holder, 18f);
                    lamp.style.position = Position.Absolute;
                    lamp.style.left = 0; lamp.style.top = 9f;
                    Add(holder);
                    _lanterns.Add(holder);
                }
                _greeting.BringToFront();
            }
            MarkDirtyRepaint();
        }

        void Swing()
        {
            if (_lanterns.Count == 0 || resolvedStyle.display == DisplayStyle.None) return;
            float t = Time.realtimeSinceStartup;
            for (int i = 0; i < _lanterns.Count; i++) _lanterns[i].style.rotate = new Rotate(Mathf.Sin(t * 1.3f + i * 1.1f) * 7f);
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (_season == Season.None || (int)_season < 0) return;
            var p = ctx.painter2D;
            p.strokeColor = Rope;
            p.lineWidth = 2f;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.MoveTo(RopeAt(0f));
            for (int i = 1; i <= 32; i++) p.LineTo(RopeAt(i / 32f));
            p.Stroke();
            if (_season == Season.Ramadan) return;               // the lanterns are pictures
            Color[] eid = { new Color(0.94f, 0.3f, 0.36f), new Color(1f, 0.79f, 0.24f), new Color(0.18f, 0.72f, 0.6f), new Color(0.4f, 0.55f, 0.95f) };
            const int n = 18;
            for (int i = 0; i < n; i++)
            {
                float k = (i + 0.5f) / n;
                if (Mathf.Abs(k - 0.5f) < 0.13f) continue;        // the greeting hangs in the middle
                Vector2 a = RopeAt(k - 0.021f), b = RopeAt(k + 0.021f);
                Vector2 tip = (a + b) / 2f + new Vector2(0, 17f);
                p.fillColor = Seasons.Green(_season) ? (i % 2 == 0 ? SaudiGreen : Color.white) : eid[i % eid.Length];
                p.BeginPath();
                p.MoveTo(a);
                p.LineTo(b);
                p.LineTo(tip);
                p.ClosePath();
                p.Fill();
            }
        }
    }

    /// <summary>The winding sandy path between the trays: outline, fill and centre dashes, as in map/path.</summary>
    public sealed class MapPath : VisualElement
    {
        readonly float _h;

        public MapPath(float contentH)
        {
            _h = contentH;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0; style.top = 0; style.width = UiRoot.W; style.height = contentH;
            generateVisualContent += Draw;
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            Stroke(p, new Color(0.89f, 0.78f, 0.58f), 38f);
            Stroke(p, new Color(0.99f, 0.93f, 0.80f), 30f);
            // centre dashes
            p.strokeColor = new Color(0.93f, 0.82f, 0.62f);
            p.lineWidth = 3f;
            for (int id = 1; id < Profile.MaxLevel; id++)
            {
                Vector2 a = Pt(id), b = Pt(id + 1);
                for (float t = 0.3f; t < 0.75f; t += 0.22f)
                {
                    p.BeginPath();
                    p.MoveTo(Vector2.Lerp(a, b, t));
                    p.LineTo(Vector2.Lerp(a, b, t + 0.08f));
                    p.Stroke();
                }
            }
        }

        Vector2 Pt(int id) => new Vector2(MapScreen.TrayX(id), MapScreen.TrayY(id, _h));

        void Stroke(Painter2D p, Color c, float width)
        {
            p.strokeColor = c;
            p.lineWidth = width;
            p.BeginPath();
            p.MoveTo(Pt(1) + new Vector2(0, 120));
            p.LineTo(Pt(1));
            for (int id = 1; id < Profile.MaxLevel; id++)
            {
                Vector2 a = Pt(id), b = Pt(id + 1);
                Vector2 mid = (a + b) / 2f;
                p.QuadraticCurveTo(a, mid);
            }
            p.LineTo(Pt(Profile.MaxLevel));
            p.LineTo(Pt(Profile.MaxLevel) + new Vector2(0, -160));
            p.Stroke();
        }
    }

    /// <summary>
    /// The farm's ground, as in map/bg_base: sand for الحارة and the market, grass crossed by canals on the palm farm,
    /// green with ponds at the oasis and red sand at العلا, a wavy darker edge where one world meets the next, and
    /// soft sand patches beside the path. Drawn wider than the board so wide screens never show a seam.
    /// </summary>
    public sealed class MapGround : VisualElement
    {
        const float X0 = -420f, X1 = 810f;
        static readonly Color Water = new Color32(0x6F, 0xD3, 0xEA, 0xFF);
        static readonly Color WaterEdge = new Color32(0xA2, 0xDD, 0xC3, 0xFF);
        readonly float _h;

        public MapGround(float contentH)
        {
            _h = contentH;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = 0; style.top = 0; style.width = UiRoot.W; style.height = contentH;
            generateVisualContent += Draw;
        }

        static Color Darker(Color c, float k) => new Color(c.r * (1f - 0.025f * k), c.g * (1f - 0.06f * k), c.b * (1f - 0.12f * k), 1f);

        static float Wave(float x, float phase) => 6f * Mathf.Sin(x / 58f + phase) + 3.5f * Mathf.Sin(x / 21f + phase * 2.3f);

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            // the first world everywhere, then each higher world from the top down to its wavy lower edge
            p.fillColor = MapScreen.GroundOf(1);
            p.BeginPath();
            p.MoveTo(new Vector2(X0, -10)); p.LineTo(new Vector2(X1, -10)); p.LineTo(new Vector2(X1, _h + 10)); p.LineTo(new Vector2(X0, _h + 10));
            p.ClosePath();
            p.Fill();
            for (int w = 2; w <= 5; w++)
            {
                float by = MapScreen.BorderY(w, _h);
                float phase = w * 1.7f;
                p.fillColor = MapScreen.GroundOf(w);
                p.BeginPath();
                p.MoveTo(new Vector2(X0, -10));
                p.LineTo(new Vector2(X1, -10));
                for (float x = X1; x >= X0; x -= 8f) p.LineTo(new Vector2(x, by + Wave(x, phase)));
                p.ClosePath();
                p.Fill();
                p.strokeColor = Darker(MapScreen.GroundOf(w), 1.7f);
                p.lineWidth = 9f;
                p.BeginPath();
                p.MoveTo(new Vector2(X0, by - 5 + Wave(X0, phase)));
                for (float x = X0 + 8f; x <= X1; x += 8f) p.LineTo(new Vector2(x, by - 5 + Wave(x, phase)));
                p.Stroke();
            }

            var rng = new SeededRandom(905);
            // soft patches beside the path, about one every 60 units
            for (float y = 40f; y < _h - 20f; y += 60f)
            {
                float py = y + (float)rng.Range(-20, 20);
                int w = WorldAt(py);
                float rx = (float)rng.Range(20, 40), ry = (float)rng.Range(7, 12);
                float px = MapScreen.PathXAt(py, _h);
                bool left = rng.Chance(px > 195 ? 0.7 : 0.3);
                float lo = left ? 10 + rx : px + 30 + rx, hi = left ? px - 30 - rx : 380 - rx;
                if (hi <= lo) continue;
                p.fillColor = Darker(MapScreen.GroundOf(w), Regions.IsGreen(w) ? 0.9f : 1f);
                Ellipse(p, new Vector2((float)rng.Range(lo, hi), py), rx, ry);
            }
            for (int w = 1; w <= 5; w++)
            {
                var (top, bottom) = Span(w);
                if (Regions.Look(w) == Regions.Farm)
                {
                    // canals across the palm farm (الأحساء): pairs like the concept's, near its start and higher up
                    for (float y = bottom - 45f; y > top + 40f; y -= 640f)
                    {
                        Canal(p, y, 1.1f);
                        if (y - 82f > top + 40f) Canal(p, y - 82f, 2.6f);
                    }
                }
                if (Regions.Look(w) == Regions.Oasis) Ponds(p, rng, top, bottom);
            }
        }

        /// <summary>A region's band on the map: from the border above it (top) to the border below it (bottom).</summary>
        (float top, float bottom) Span(int w)
        {
            float bottom = w == 1 ? MapScreen.TrayY(1, _h) + 100f : MapScreen.BorderY(w, _h);
            float top = w == 5 ? 60f : MapScreen.BorderY(w + 1, _h);
            return (top, bottom);
        }

        /// <summary>Ponds at the oasis (واحة الأحساء), off the path.</summary>
        void Ponds(Painter2D p, SeededRandom rng, float top, float bottom)
        {
            for (float y = bottom - 150f; y > top + 80f; y -= 330f)
            {
                float px = MapScreen.PathXAt(y, _h);
                float rx = (float)rng.Range(34, 46), ry = (float)rng.Range(13, 18);
                float cx = px > 195 ? (float)rng.Range(16 + rx, Mathf.Max(17 + rx, px - 40 - rx)) : (float)rng.Range(Mathf.Min(373 - rx, px + 40 + rx), 374 - rx);
                p.fillColor = WaterEdge;
                Ellipse(p, new Vector2(cx, y), rx + 4f, ry + 3f);
                p.fillColor = Water;
                Ellipse(p, new Vector2(cx, y), rx, ry);
                p.fillColor = new Color(1f, 1f, 1f, 0.55f);
                Ellipse(p, new Vector2(cx - rx * 0.35f, y - ry * 0.35f), rx * 0.28f, ry * 0.18f);
            }
        }

        int WorldAt(float y)
        {
            for (int w = 5; w >= 2; w--) if (y < MapScreen.BorderY(w, _h)) return w;
            return 1;
        }

        /// <summary>A canal: a gently waving blue band with a soft edge and white flow dashes.</summary>
        void Canal(Painter2D p, float y, float phase)
        {
            float Y(float x) => y + 4f * Mathf.Sin(x / 70f + phase);
            p.lineCap = LineCap.Butt;
            foreach (var (c, wdt) in new[] { (WaterEdge, 10f), (Water, 7f) })
            {
                p.strokeColor = c;
                p.lineWidth = wdt;
                p.BeginPath();
                p.MoveTo(new Vector2(X0, Y(X0)));
                for (float x = X0 + 8f; x <= X1; x += 8f) p.LineTo(new Vector2(x, Y(x)));
                p.Stroke();
            }
            p.strokeColor = new Color(1f, 1f, 1f, 0.85f);
            p.lineWidth = 2f;
            p.lineCap = LineCap.Round;
            for (float x = -20f; x < 410f; x += 34f)
            {
                p.BeginPath();
                p.MoveTo(new Vector2(x, Y(x)));
                p.LineTo(new Vector2(x + 9f, Y(x + 9f)));
                p.Stroke();
            }
        }

        static void Ellipse(Painter2D p, Vector2 c, float rx, float ry)
        {
            const float k = 0.5522848f;
            p.BeginPath();
            p.MoveTo(new Vector2(c.x + rx, c.y));
            p.BezierCurveTo(new Vector2(c.x + rx, c.y + ry * k), new Vector2(c.x + rx * k, c.y + ry), new Vector2(c.x, c.y + ry));
            p.BezierCurveTo(new Vector2(c.x - rx * k, c.y + ry), new Vector2(c.x - rx, c.y + ry * k), new Vector2(c.x - rx, c.y));
            p.BezierCurveTo(new Vector2(c.x - rx, c.y - ry * k), new Vector2(c.x - rx * k, c.y - ry), new Vector2(c.x, c.y - ry));
            p.BezierCurveTo(new Vector2(c.x + rx * k, c.y - ry), new Vector2(c.x + rx, c.y - ry * k), new Vector2(c.x + rx, c.y));
            p.ClosePath();
            p.Fill();
        }
    }
}
