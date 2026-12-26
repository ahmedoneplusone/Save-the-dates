using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>The concept sprites under Resources/Art, with their size in board units (= UI units).</summary>
    public static class Sprites
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Get(string path)
        {
            if (Cache.TryGetValue(path, out var s)) return s;
            s = Resources.Load<Sprite>("Art/" + path);
            if (s == null) Debug.LogWarning("[Alhaq] missing sprite Art/" + path);
            Cache[path] = s;
            return s;
        }

        /// <summary>Size in board units: texture pixels / (pixels per world unit x 0.01 world units per board unit).</summary>
        public static Vector2 Size(Sprite s) => s == null ? Vector2.zero : s.rect.size / (s.pixelsPerUnit * BoardSpace.Scale);
        public static Vector2 Size(string path) => Size(Get(path));
    }

    /// <summary>Small builders for UI Toolkit elements, so screens read like a layout.</summary>
    public static class El
    {
        public static Action<string> OnSound;     // the App plugs the sound player in here

        public static VisualElement Box(string cls = null, VisualElement parent = null)
        {
            var v = new VisualElement();
            if (cls != null) foreach (var c in cls.Split(' ')) v.AddToClassList(c);
            parent?.Add(v);
            return v;
        }

        public static Label Text(string text, string cls = null, VisualElement parent = null, float size = 0)
        {
            var l = new Label(text);     // in the game's current language
            if (cls != null) foreach (var c in cls.Split(' ')) l.AddToClassList(c);
            if (size > 0) l.style.fontSize = size;
            l.pickingMode = PickingMode.Ignore;
            parent?.Add(l);
            return l;
        }

        /// <summary>An element showing a concept sprite at its own size (or a given width, keeping the aspect).</summary>
        public static VisualElement Img(string path, VisualElement parent = null, float width = 0, float height = 0)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            SetImg(v, path, width, height);
            parent?.Add(v);
            return v;
        }

        public static void SetImg(VisualElement v, string path, float width = 0, float height = 0)
        {
            var s = Sprites.Get(path);
            v.style.backgroundImage = s != null ? new StyleBackground(s) : new StyleBackground();
            Vector2 size = Sprites.Size(s);
            if (width > 0 && height <= 0 && size.x > 0) { height = width * size.y / size.x; }
            else if (height > 0 && width <= 0 && size.y > 0) { width = height * size.x / size.y; }
            else if (width <= 0 && height <= 0) { width = size.x; height = size.y; }
            v.style.width = width;
            v.style.height = height;
            v.style.flexShrink = 0;
        }

        /// <summary>Place absolutely by centre in the parent's coordinates.</summary>
        public static T At<T>(T v, float cx, float cy) where T : VisualElement
        {
            v.style.position = Position.Absolute;
            float w = v.style.width.value.value, h = v.style.height.value.value;
            v.style.left = cx - w / 2f;
            v.style.top = cy - h / 2f;
            return v;
        }

        /// <summary>Place absolutely by rectangle.</summary>
        public static T Rect<T>(T v, float x, float y, float w, float h) where T : VisualElement
        {
            v.style.position = Position.Absolute;
            v.style.left = x; v.style.top = y; v.style.width = w; v.style.height = h;
            return v;
        }

        /// <summary>Make anything tappable: squash on press, a tap sound, then the action.</summary>
        public static T Tap<T>(T v, Action onTap, string sound = "button") where T : VisualElement
        {
            v.pickingMode = PickingMode.Position;
            v.RegisterCallback<PointerDownEvent>(_ => Anim.Press(v), TrickleDown.TrickleDown);
            v.AddManipulator(new Clickable(() =>
            {
                if (sound != null) OnSound?.Invoke(sound);
                onTap?.Invoke();
            }));
            return v;
        }

        /// <summary>A rounded call-to-action button with an Arabic label.</summary>
        public static VisualElement Button(string label, Action onTap, string cls = "", VisualElement parent = null)
        {
            var b = Box("btn " + cls, parent);
            Text(label, "btn-label", b);
            Tap(b, onTap);
            return b;
        }

        public static void SetButtonLabel(VisualElement b, string label)
        {
            var l = b.Q<Label>(className: "btn-label");
            if (l != null) l.text = label;
        }

        /// <summary>The coins pill: red date, the amount in Arabic digits, optional teal plus.</summary>
        public static (VisualElement pill, Label amount) CoinsPill(VisualElement parent, bool plus)
        {
            if (plus) return SlimCoinsPill(parent);
            var pill = Img("play/coins_pill", parent, 108, 42);
            var coin = Img("play/coin", pill, 16.25f, 23f);
            At(coin, 22, 20);
            var amount = Text("", "num", pill, 20);
            Rect(amount, 34, 0, 68, 40);
            amount.style.unityTextAlign = TextAnchor.MiddleCenter;
            amount.style.whiteSpace = WhiteSpace.NoWrap;          // ١٬٢٣٤ never breaks onto a second line
            return (pill, amount);
        }

        /// <summary>The narrow one of the play screen (88 wide), with its plus: drawn, so its round ends are not squeezed.</summary>
        static (VisualElement pill, Label amount) SlimCoinsPill(VisualElement parent)
        {
            var pill = Box(null, parent);
            pill.style.width = 88; pill.style.height = 40;
            pill.style.backgroundColor = Color.white;
            pill.style.borderBottomWidth = 4;
            pill.style.borderBottomColor = new Color(0.85f, 0.87f, 0.92f);
            pill.style.borderTopLeftRadius = pill.style.borderTopRightRadius = pill.style.borderBottomLeftRadius = pill.style.borderBottomRightRadius = 20;
            At(Img("play/coin", pill, 14f, 20f), 17, 18);
            var amount = Text("", "num", pill, 16);
            Rect(amount, 25, 0, 37, 36);
            amount.style.unityTextAlign = TextAnchor.MiddleCenter;
            amount.style.whiteSpace = WhiteSpace.NoWrap;
            amount.userData = true;
            At(Img("play/plus_button", pill, 22, 22), 74, 18);
            return (pill, amount);
        }

        /// <summary>Show a coin total in a coins pill, smaller as it grows so it always fits beside the date (and the plus).</summary>
        public static void SetCoins(Label amount, int coins)
        {
            bool plus = amount.userData is bool b && b;
            string s = Ar.Num(coins);
            amount.text = s;
            float size = plus ? (s.Length <= 3 ? 17 : s.Length <= 5 ? 15 : s.Length <= 6 ? 13 : 11) : (s.Length <= 5 ? 20 : s.Length <= 6 ? 17 : 15);
            amount.style.fontSize = size;
        }

        /// <summary>A white round icon button from a concept sprite.</summary>
        public static VisualElement Icon(string path, Action onTap, VisualElement parent, float width = 0)
        {
            var v = Img(path, parent, width);
            Tap(v, onTap);
            return v;
        }

        public static Label Badge(VisualElement parent, string text, float right = -4, float top = -4)
        {
            var b = Text(text, "badge", parent);
            b.style.right = right;
            b.style.top = top;
            return b;
        }

        /// <summary>An on/off switch.</summary>
        public static VisualElement Switch(bool on, Action<bool> changed, VisualElement parent)
        {
            var sw = Box("switch", parent);
            var knob = Box("knob", sw);
            bool state = on;
            void Show()
            {
                sw.EnableInClassList("switch-on", state);
                knob.style.translate = new Translate(state ? 0 : 26, 0);
            }
            Show();
            Tap(sw, () => { state = !state; Show(); changed?.Invoke(state); });
            return sw;
        }

        /// <summary>A card centred on the screen with a title and a close button.</summary>
        public static VisualElement Card(UiRoot ui, string title, float width, float height, Action onClose)
        {
            var card = Box("card");
            card.style.width = width;
            card.style.height = height;
            card.style.left = (ui.ScreenW - width) / 2f;
            card.style.top = (ui.ScreenH - height) / 2f;
            if (!string.IsNullOrEmpty(title)) Text(title, "card-title h1", card);
            if (onClose != null)
            {
                card.userData = onClose;          // UiRoot: a tap outside the card does the same as the X
                var x = Box("close", card);
                var icon = new Glyph(Glyph.Kind.Close, new Color(0.24f, 0.24f, 0.33f)) { pickingMode = PickingMode.Ignore };
                icon.style.position = Position.Absolute;
                icon.style.left = 10; icon.style.top = 9; icon.style.width = 20; icon.style.height = 20;
                x.Add(icon);
                Tap(x, onClose, "panel_close");
            }
            return card;
        }

        /// <summary>
        /// Sizes a card to what is in it once it is laid out (and keeps it centred), for cards whose content changes with
        /// the week or the player: a fixed height left a band of empty card under the last row, or cut a long one off.
        /// </summary>
        public static void FitHeight(VisualElement card, UiRoot ui, float min = 0f, VisualElement last = null)
        {
            // a card that starts shorter than its things must grow, not squeeze them (the win card's green button was half its height)
            foreach (var c in card.Children()) c.style.flexShrink = 0;
            void Fit(GeometryChangedEvent _)
            {
                float bottom = 0f;
                foreach (var c in card.Children())
                {
                    if (c.resolvedStyle.position == Position.Absolute || c.resolvedStyle.display == DisplayStyle.None) continue;   // the X
                    bottom = Mathf.Max(bottom, c.layout.yMax + c.resolvedStyle.marginBottom);
                }
                if (bottom <= 0f) return;
                float h = Mathf.Max(min, bottom + card.resolvedStyle.paddingBottom + card.resolvedStyle.borderBottomWidth);
                if (Mathf.Abs(h - card.resolvedStyle.height) < 1f) return;
                card.style.height = h;
                card.style.top = (ui.ScreenH - h) / 2f;
            }
            card.RegisterCallback<GeometryChangedEvent>(Fit);
            last?.RegisterCallback<GeometryChangedEvent>(Fit);           // the last thing on the card moves when something above it opens
        }

        /// <summary>Stars row (earned gold, the rest grey).</summary>
        public static VisualElement Stars(int have, float size, VisualElement parent, string on = "play/star_on", string off = "play/star_off")
        {
            var row = Box(null, parent);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.justifyContent = Justify.Center;
            for (int i = 0; i < 3; i++)
            {
                var s = Img(i < have ? on : off, row, size);
                s.style.marginLeft = 2; s.style.marginRight = 2;
            }
            return row;
        }

        /// <summary>Reward line: icon and amount, used by chests, gifts and results.</summary>
        public static VisualElement RewardTile(Alhaq.Core.Reward r, VisualElement parent, float size = 64)
        {
            var tile = Box(null, parent);
            tile.style.width = size + 16;
            tile.style.alignItems = Align.Center;
            tile.style.marginLeft = 4; tile.style.marginRight = 4;
            var icon = Img(RewardIcon(r), tile, size);
            icon.style.width = size;
            icon.style.height = size;                    // a square box, the picture fitted inside, so every tile lines up
            icon.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            icon.style.marginBottom = 2;
            string text = r.kind == Alhaq.Core.RewardKind.Coins ? Ar.Num(r.amount) : Ar.Times(r.amount);
            Text(text, "num", tile, 17);
            return tile;
        }

        public static string RewardIcon(Alhaq.Core.Reward r)
        {
            switch (r.kind)
            {
                case Alhaq.Core.RewardKind.Coins: return "play/coin";
                case Alhaq.Core.RewardKind.Item: return ItemSprite((Alhaq.Core.Item)r.index);
                case Alhaq.Core.RewardKind.Special:
                {
                    var p = App.I != null ? App.I.Profile : null;
                    return p != null ? ShotSprite((Alhaq.Core.Gear)r.index, p.weapon, p) : ShotSprite((Alhaq.Core.Gear)r.index, Alhaq.Core.Weapon.Sling, Alhaq.Core.Looks.DefaultWeapon);
                }
                default: return App.I != null && App.I.Profile != null ? BoostSprite((Alhaq.Core.Boost)r.index, App.I.Profile) : BoostSprite((Alhaq.Core.Boost)r.index);
            }
        }

        public static string ItemSprite(Alhaq.Core.Item i)
        {
            switch (i)
            {
                case Alhaq.Core.Item.Shake: return "play/btn_shake_palm";
                case Alhaq.Core.Item.Faz3a: return "play/btn_faz3a";
                case Alhaq.Core.Item.Slipper: return "play/btn_slipper";
                default: return "play/btn_watermelon";
            }
        }

        /// <summary>A boost's picture for the weapon it goes with (the boot and the bag of balls are the football's).</summary>
        public static string BoostSprite(Alhaq.Core.Boost b, Alhaq.Core.Weapon w)
        {
            if (w == Alhaq.Core.Weapon.Ball || b == Alhaq.Core.Boost.Sunglasses) return BoostSprite(b);
            bool bow = w == Alhaq.Core.Weapon.Bow;
            if (b == Alhaq.Core.Boost.Boots) return bow ? "gear/boost_string" : "gear/boost_band";
            return bow ? "gear/boost_quiver" : "gear/boost_pebble_bag";
        }

        public static string BoostSprite(Alhaq.Core.Boost b, Alhaq.Core.Profile p) => BoostSprite(b, p.weapon);

        public static string BoostSprite(Alhaq.Core.Boost b)
        {
            switch (b)
            {
                case Alhaq.Core.Boost.Boots: return "gear/boost_boot";
                case Alhaq.Core.Boost.Sunglasses: return "gear/boost_glasses";
                default: return "gear/boost_ball_bag";
            }
        }

        /// <summary>A shot's picture for the weapon it leaves, drawn with the player's own نبّاطة or bow.</summary>
        public static string ShotSprite(Alhaq.Core.Gear g, Alhaq.Core.Weapon w, Alhaq.Core.Profile p) => ShotSprite(g, w, p.WeaponLook(w));

        /// <summary>A shot's picture for the weapon it leaves: the plain shot shows the نبّاطة or bow he carries.</summary>
        public static string ShotSprite(Alhaq.Core.Gear g, Alhaq.Core.Weapon w, string weaponId)
        {
            if (w == Alhaq.Core.Weapon.Ball && g != Alhaq.Core.Gear.Pebbles) return GearSprite(g);
            bool bow = w == Alhaq.Core.Weapon.Bow && g != Alhaq.Core.Gear.Pebbles && Alhaq.Core.Looks.IsBow(weaponId);
            switch (g)
            {
                case Alhaq.Core.Gear.Twin: return bow ? "gear/twin_arrow" : "gear/twin_rock";
                case Alhaq.Core.Gear.Ember: return bow ? "gear/ember_arrow" : "gear/ember_rock";
                case Alhaq.Core.Gear.Rocket: return bow ? "gear/rocket_arrow" : "gear/rocket_rock";
                case Alhaq.Core.Gear.Top: return bow ? "gear/top_arrow" : "gear/top_rock";
                default: return Alhaq.Core.Looks.WeaponIcon(weaponId);
            }
        }

        public static string GearSprite(Alhaq.Core.Gear g)
        {
            switch (g)
            {
                case Alhaq.Core.Gear.Pebbles: return "gear/slingshot";
                case Alhaq.Core.Gear.Twin: return "gear/twin_ball";
                case Alhaq.Core.Gear.Ember: return "gear/ember_ball";
                case Alhaq.Core.Gear.Rocket: return "gear/rocket_ball";
                case Alhaq.Core.Gear.Top: return "gear/top_ball";
                default: return "gear/football";
            }
        }
    }
}
