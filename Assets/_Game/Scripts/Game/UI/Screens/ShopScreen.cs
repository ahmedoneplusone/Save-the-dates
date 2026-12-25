using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.Meta;
using Alhaq.Game.Play;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI.Screens
{
    /// <summary>
    /// المتجر, from the shop concept. Tab one is محل الشكل: the mirror shows the kid trying a piece on before buying,
    /// four shelves (ثياب, شماغ, نظارات, قصّات) and the ready looks. The middle tab is السلاح: the نبّاطات and bows (each
    /// with its own مخباة or جعبة), the حصى styles with their trails, and the football's looks, shown big on a stage
    /// before buying. The last tab is العدّة: items and boosts for coins.
    /// Everything is paid with coins earned in play; nothing changes a shot's strength.
    /// </summary>
    public sealed class ShopScreen
    {
        readonly App _app;
        readonly VisualElement _root, _page, _looksPage, _gearPage, _grid, _outfits;
        readonly Label _coins, _pieceName;
        readonly VisualElement _buy;
        readonly KidPortrait _mirror;
        readonly VisualElement _mirrorBall;
        readonly VisualElement[] _shelfTabs = new VisualElement[4];
        readonly VisualElement[] _pageTabs = new VisualElement[3];
        Shelf _shelf = Shelf.Head;
        bool _outfitsMode;       // the «جاهزة» tab is picked: the grid shows the ready-made looks instead of a shelf's pieces
        VisualElement _outfitTab;
        Look _trying;            // a piece on the mirror (or the السلاح stage) that is not bought yet
        Outfit _tryingOutfit;
        int _pageShown;
        static readonly string[] ShelfEn = { "Thobes", "Headwear", "Glasses", "Hair", "Balls", "Slingshots", "Stones", "Bows" };   // the shelves' names in English (Looks.ShelfNames)
        static readonly Shelf[] LookShelves = { Shelf.Thobe, Shelf.Head, Shelf.Glasses, Shelf.Hair };
        static readonly Shelf[] ArmsShelves = { Shelf.Weapon, Shelf.Bow, Shelf.Ammo, Shelf.Ball };   // right to left: the نبّاطات, the bows, the حصى both of them shoot, the balls
        static readonly string[] ShelfEnRoya = { "Dresses", "Head", "Glasses", "Hair", "Balls", "Slingshots", "Stones", "Bows" };
        Hero Kid => _app.Profile.hero;
        string ShelfName(Shelf s) => Loc.En ? (Kid == Hero.Roya ? ShelfEnRoya : ShelfEn)[(int)s] : Looks.ShelfName(s, Kid);
        readonly Label[] _shelfLabels = new Label[4], _armsLabels = new Label[4];
        readonly VisualElement[] _kidTags = new VisualElement[2];

        // السلاح: the stage (the weapon with its bag, a حصى style with its trail and arrow, or a ball), name, buy, shelves
        readonly VisualElement _armsPage, _armsGrid, _armsBuy, _armsWeapon, _armsBag, _armsStrip, _armsArrow, _armsBall, _armsStage;
        readonly Label _armsName, _armsNote;
        readonly VisualElement[] _armsTabs = new VisualElement[4];
        Shelf _armsShelf = Shelf.Weapon;

        static readonly Dictionary<string, string> Icon = new Dictionary<string, string>
        {
            { "thobe_white", "icon_thobe_white" }, { "thobe_sukkari", "icon_thobe_sugar" }, { "thobe_grey", "icon_thobe_grey" },
            { "thobe_navy", "icon_thobe_navy" }, { "thobe_brown", "icon_thobe_brown" }, { "thobe_green", "icon_thobe_green" },
            { "glasses_none", "icon_glasses_none" }, { "glasses_round", "icon_glasses_round" }, { "glasses_sun", "icon_glasses_sun" },
            { "glasses_color", "icon_glasses_colour" }, { "glasses_stars", "icon_glasses_stars" },
            { "hair_kadash", "icon_hair_kadash" }, { "hair_naem", "icon_hair_naem" }, { "hair_spiky", "icon_hair_spiky" },
            { "hair_marines", "icon_hair_marines" }, { "hair_combed", "icon_hair_combed" }, { "hair_captain", "icon_hair_captain" },
        };

        static string IconPath(Look look)
        {
            if (look.hero == Hero.Roya && look.shelf == Shelf.Thobe) return "shop/icon_" + look.id;
            if (look.shelf == Shelf.Ball) return BallsView.SkinSprite(look.id);
            if (Looks.IsWeaponShelf(look.shelf)) return Looks.WeaponIcon(look.id);
            if (look.shelf == Shelf.Ammo) return WeaponLooks.GetAmmo(look.id).rock;
            return Icon.TryGetValue(look.id, out var ic) ? "shop/" + ic : null;
        }

        static readonly Dictionary<string, string> OutfitArt = new Dictionary<string, string>
        {
            { "school", "look_school" }, { "eid", "look_eid" }, { "winter", "look_winter" },
            { "kashta", "look_kashta" }, { "captain", "look_captain" }, { "national", "look_national_day" },
        };

        public ShopScreen(App app)
        {
            _app = app;
            _root = new VisualElement { name = "shop" };
            _root.style.position = Position.Absolute;
            _root.style.left = 0; _root.style.top = 0; _root.style.right = 0; _root.style.bottom = 0;
            _root.style.backgroundColor = new Color(1f, 0.92f, 0.8f);
            app.Ui.Screens.Add(_root);
            _page = new VisualElement();
            _page.style.position = Position.Absolute;
            _page.style.width = UiRoot.W; _page.style.top = 0; _page.style.bottom = 0;
            _page.style.left = new Length(50, LengthUnit.Percent);
            _page.style.marginLeft = -UiRoot.W / 2f;
            _root.Add(_page);

            // header: back (right), title, coins (left)
            var back = El.Box(null, _page);
            El.Rect(back, 330, 44, 44, 44);
            back.style.backgroundColor = Color.white;
            Round(back, 22);
            var arrow = new Glyph(Glyph.Kind.Back, new Color(0.24f, 0.24f, 0.33f));
            El.Rect(arrow, 12, 12, 20, 20);
            back.Add(arrow);
            El.Tap(back, () => app.ShowMap(), "panel_close");
            var title = El.Text(Loc.T("المتجر"), "h1", _page, 28);
            El.Rect(title, 130, 44, 190, 44);
            title.style.unityTextAlign = TextAnchor.MiddleRight;
            var (pill, amount) = El.CoinsPill(_page, false);
            El.Rect(pill, 14, 45, 108, 42);
            _coins = amount;

            // page tabs, right to left: محل الشكل, السلاح, العدّة (page 0, 2, 1: the map opens pages 0 and 1)
            string[] pages = { Loc.T("محل الشكل"), Loc.T("العدّة"), Loc.T("السلاح") };
            int[] slot = { 0, 2, 1 };
            for (int i = 0; i < 3; i++)
            {
                var t = El.Box(null, _page);
                El.Rect(t, 261 - slot[i] * 125, 98, 118, 40);
                t.style.backgroundColor = new Color(0.96f, 0.88f, 0.76f);
                Round(t, 20);
                var l = El.Text(pages[i], "h3", t, 16);
                El.Rect(l, 0, 0, 118, 38);
                int k = i;
                El.Tap(t, () => ShowPage(k));
                _pageTabs[i] = t;
            }

            // ---- looks page
            _looksPage = new VisualElement();
            El.Rect(_looksPage, 0, 146, UiRoot.W, 700);
            _page.Add(_looksPage);
            var arch = El.Box(null, _looksPage);
            El.Rect(arch, 105, 0, 180, 250);
            arch.style.backgroundColor = new Color(1f, 0.97f, 0.9f);
            arch.style.borderTopLeftRadius = arch.style.borderTopRightRadius = 90;
            arch.style.borderBottomLeftRadius = arch.style.borderBottomRightRadius = 12;
            arch.style.borderTopWidth = arch.style.borderLeftWidth = arch.style.borderRightWidth = 4;
            arch.style.borderTopColor = arch.style.borderLeftColor = arch.style.borderRightColor = new Color(0.96f, 0.85f, 0.66f);
            _mirror = new KidPortrait(150f);
            _mirror.Feet(90, 238);
            arch.Add(_mirror);
            _mirrorBall = El.Img("play/ball", arch, 30, 30);
            El.Rect(_mirrorBall, 126, 206, 30, 30);
            _mirrorBall.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            // who to dress and play as: two name tags hung beside the mirror, حمودي and رؤيا (update 1.7); the one picked is
            // white and tilted out, the other faded
            string[] names = { Loc.T("حمودي"), Loc.T("رؤيا") };
            for (int h = 0; h < 2; h++)
            {
                var tag = El.Box(null, _looksPage);
                El.Rect(tag, 293, 22 + h * 46, 86, 38);
                tag.style.backgroundColor = Color.white;
                tag.style.borderBottomWidth = 3;
                tag.style.borderBottomColor = new Color(0.92f, 0.86f, 0.78f);
                Round(tag, 12);
                var tagName = El.Text(names[h], "h3", tag, 18);
                El.Rect(tagName, 0, 0, 86, 34);
                tagName.style.unityTextAlign = TextAnchor.MiddleCenter;
                tagName.style.marginLeft = 0; tagName.style.marginRight = 0; tagName.style.marginTop = 0; tagName.style.marginBottom = 0;
                tagName.style.paddingLeft = 0; tagName.style.paddingRight = 0; tagName.style.paddingTop = 0; tagName.style.paddingBottom = 0;
                tagName.style.color = h == 1 ? new Color(0.89f, 0.27f, 0.5f) : new Color(0.24f, 0.24f, 0.33f);
                var hero = (Hero)h;
                El.Tap(tag, () => PickKid(hero));
                _kidTags[h] = tag;
            }
            // رقصة الفوز: under the name tags, opens the picker (Cards.Dances)
            var dance = El.Box(null, _looksPage);
            El.Rect(dance, 293, 124, 86, 52);
            dance.style.backgroundColor = new Color(1f, 0.93f, 0.72f);
            dance.style.borderBottomWidth = 3;
            dance.style.borderBottomColor = new Color(0.93f, 0.74f, 0.33f);
            Round(dance, 12);
            var danceName = El.Text(Loc.T("رقصة الفوز"), "h3", dance, 14);
            El.Rect(danceName, 0, 0, 86, 48);
            danceName.style.unityTextAlign = TextAnchor.MiddleCenter;
            danceName.style.whiteSpace = WhiteSpace.Normal;
            danceName.style.marginLeft = 0; danceName.style.marginRight = 0; danceName.style.marginTop = 0; danceName.style.marginBottom = 0;
            danceName.style.paddingLeft = 0; danceName.style.paddingRight = 0; danceName.style.paddingTop = 0; danceName.style.paddingBottom = 0;
            danceName.style.color = new Color(0.48f, 0.3f, 0.1f);
            El.Tap(dance, () => Cards.Dances(_app));
            _pieceName = El.Text("", "h2", _looksPage, 22);
            El.Rect(_pieceName, 0, 254, UiRoot.W, 30);
            var looksButtons = ButtonRow(_looksPage, 286);
            _buy = El.Button("", Buy, "", looksButtons);
            BuySize(_buy);
            _tryLooks = TryButton(looksButtons);
            // five tabs, right to left: the four shelves, then «جاهزة» (the ready-made looks) on its own at the far end
            for (int i = 0; i < 4; i++)
            {
                var shelf = LookShelves[i];
                var t = El.Box("tab", _looksPage);
                El.Rect(t, 306 - i * 75, 348, 72, 52);
                var l = El.Text(ShelfName(shelf), "muted", t, 12);
                _shelfLabels[i] = l;
                El.Tap(t, () => { _outfitsMode = false; _shelf = shelf; _trying = null; _tryingOutfit = null; Refresh(); });
                _shelfTabs[i] = t;
            }
            _outfitTab = El.Box("tab", _looksPage);
            El.Rect(_outfitTab, 306 - 4 * 75, 348, 72, 52);
            El.Text(Loc.T("جاهزة"), "muted", _outfitTab, 12);
            El.Tap(_outfitTab, () => { _outfitsMode = true; _trying = null; _tryingOutfit = null; Refresh(); });
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            El.Rect(scroll, 8, 406, 374, 0);
            scroll.style.bottom = 0;
            scroll.style.height = StyleKeyword.Auto;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
            _looksPage.Add(scroll);
            _grid = new VisualElement();
            _grid.style.flexDirection = FlexDirection.RowReverse;
            _grid.style.flexWrap = Wrap.Wrap;
            _grid.style.justifyContent = Justify.Center;
            scroll.Add(_grid);
            _outfits = new VisualElement();
            _outfits.style.flexDirection = FlexDirection.RowReverse;
            _outfits.style.flexWrap = Wrap.Wrap;
            _outfits.style.justifyContent = Justify.Center;
            _outfits.style.paddingBottom = 40;
            scroll.Add(_outfits);

            // ---- السلاح
            _armsPage = new VisualElement();
            El.Rect(_armsPage, 0, 146, UiRoot.W, 700);
            _page.Add(_armsPage);
            _armsStage = El.Box(null, _armsPage);
            El.Rect(_armsStage, 45, 0, 300, 196);
            _armsStage.pickingMode = PickingMode.Ignore;
            _armsStage.style.backgroundColor = new Color(1f, 0.97f, 0.9f);
            Round(_armsStage, 26);
            _armsStage.style.borderTopWidth = _armsStage.style.borderLeftWidth = _armsStage.style.borderRightWidth = _armsStage.style.borderBottomWidth = 4;
            _armsStage.style.borderTopColor = _armsStage.style.borderLeftColor = _armsStage.style.borderRightColor = _armsStage.style.borderBottomColor = new Color(0.96f, 0.85f, 0.66f);
            // the weapon and its bag end at 156, clear of the note under them (164..186); they used to run into it
            _armsBag = StageImg(40, 44, 87, 112);
            _armsWeapon = StageImg(152, 4, 112, 152);
            _armsStrip = StageImg(18, 26, 256, 84);
            _armsArrow = StageImg(56, 98, 180, 54);          // with room under it for the note (it ran into the arrow)
            _armsBall = StageImg(106, 44, 80, 80);
            _armsNote = El.Text("", "muted", _armsStage, 12);
            El.Rect(_armsNote, 0, 164, 292, 22);
            _armsNote.style.unityTextAlign = TextAnchor.MiddleCenter;
            _armsName = El.Text("", "h2", _armsPage, 22);
            El.Rect(_armsName, 0, 200, UiRoot.W, 30);
            var armsButtons = ButtonRow(_armsPage, 232);
            _armsBuy = El.Button("", Buy, "", armsButtons);
            BuySize(_armsBuy);
            _tryArms = TryButton(armsButtons);
            for (int i = 0; i < ArmsShelves.Length; i++)
            {
                var shelf = ArmsShelves[i];
                var t = El.Box("tab", _armsPage);
                El.Rect(t, 292 - i * 92, 294, 86, 50);       // four tabs, like the looks page
                _armsLabels[i] = El.Text(ShelfName(shelf), "muted", t, 14);
                El.Tap(t, () => { _armsShelf = shelf; _trying = null; _tryingOutfit = null; RefreshArms(); });
                _armsTabs[i] = t;
            }
            var armsScroll = new ScrollView(ScrollViewMode.Vertical);
            El.Rect(armsScroll, 8, 352, 374, 0);
            armsScroll.style.bottom = 0;
            armsScroll.style.height = StyleKeyword.Auto;
            armsScroll.verticalScrollerVisibility = ScrollerVisibility.Auto;
            _armsPage.Add(armsScroll);
            _armsGrid = new VisualElement();
            _armsGrid.style.flexDirection = FlexDirection.RowReverse;
            _armsGrid.style.flexWrap = Wrap.Wrap;
            _armsGrid.style.justifyContent = Justify.Center;
            _armsGrid.style.paddingBottom = 40;
            armsScroll.Add(_armsGrid);

            // ---- gear page (items and boosts)
            _gearPage = new VisualElement();
            El.Rect(_gearPage, 0, 146, UiRoot.W, 700);
            _page.Add(_gearPage);
            Hide();
        }

        // try before buy (update 1.7): a small button beside the buy button, to play the next level with the piece
        VisualElement _tryLooks, _tryArms;

        // The buy button (the main action) and, beside it, the «جرّبها بمرحلة» try button share one centred row, laid out by
        // flexbox so they always keep a clear gap and never land on top of each other. Row-reverse puts buy on the right and
        // try on the left (Arabic reading order); when the try button is hidden, buy stays centred on its own.
        const float BuyW = 186f, TryW = 104f;

        /// <summary>A full-width, centred row that holds the buy (and try) buttons, pinned at height y.</summary>
        VisualElement ButtonRow(VisualElement page, float y)
        {
            var row = El.Box(null, page);
            El.Rect(row, 0, y, UiRoot.W, 52);
            row.style.flexDirection = FlexDirection.RowReverse;
            row.style.justifyContent = Justify.Center;
            row.style.alignItems = Align.Center;
            row.pickingMode = PickingMode.Ignore;
            return row;
        }

        static void BuySize(VisualElement buy)
        {
            buy.style.width = BuyW; buy.style.height = 52;
            buy.style.marginLeft = 5; buy.style.marginRight = 5;
            buy.style.flexShrink = 0;
        }

        VisualElement TryButton(VisualElement row)
        {
            var b = El.Button("", () => { if (_trying != null) _app.TryInLevel(_trying); }, "btn-white", row);
            b.style.width = TryW; b.style.height = 52;
            b.style.marginLeft = 5; b.style.marginRight = 5;
            b.style.flexShrink = 0;
            b.Clear();
            // two short lines, so the label never runs past the button on a narrow phone
            var l = El.Text(Loc.T("جرّبها بمرحلة"), "btn-label", b, 14);
            l.style.width = TryW;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginLeft = 0; l.style.marginRight = 0; l.style.marginTop = 0; l.style.marginBottom = 0;
            l.style.paddingLeft = 2; l.style.paddingRight = 2; l.style.paddingTop = 0; l.style.paddingBottom = 0;
            b.style.display = DisplayStyle.None;
            return b;
        }

        VisualElement StageImg(float x, float y, float w, float h)
        {
            var v = El.Img(Looks.WeaponIcon(Looks.DefaultWeapon), _armsStage, w, h);
            El.Rect(v, x, y, w, h);
            v.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            return v;
        }

        static void Round(VisualElement v, float r) => v.style.borderTopLeftRadius = v.style.borderTopRightRadius = v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = r;

        public void Show(int page)
        {
            _root.style.display = DisplayStyle.Flex;
            _trying = null;
            _tryingOutfit = null;
            ShowPage(page);
        }

        public void Hide() => _root.style.display = DisplayStyle.None;
        public bool Visible => _root.style.display == DisplayStyle.Flex;

        void ShowPage(int page)
        {
            _pageShown = page;
            _trying = null;
            _tryingOutfit = null;
            _outfitsMode = false;
            for (int i = 0; i < 3; i++)
            {
                _pageTabs[i].style.backgroundColor = i == page ? Color.white : new Color(0.96f, 0.88f, 0.76f);
                _pageTabs[i].style.borderBottomWidth = i == page ? 4 : 0;
                _pageTabs[i].style.borderBottomColor = new Color(0.96f, 0.6f, 0.25f);
            }
            _looksPage.style.display = page == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _gearPage.style.display = page == 1 ? DisplayStyle.Flex : DisplayStyle.None;
            _armsPage.style.display = page == 2 ? DisplayStyle.Flex : DisplayStyle.None;
            if (page == 0) Refresh(); else if (page == 1) { if (_gearList != null) _gearList.scrollOffset = Vector2.zero; BuildGear(); } else RefreshArms();
        }

        // ------------------------------------------------------------------ looks

        /// <summary>Dress and play as the other kid: the mirror, the shelves and the game switch to them.</summary>
        void PickKid(Hero h)
        {
            var p = _app.Profile;
            if (p.hero == h) return;
            p.hero = h;
            _trying = null;
            _tryingOutfit = null;
            _app.Save();
            _app.Session.Dress(p);
            Sound.I?.Play("panel_open");
            Anim.Stamp(_mirror, 0f);
            if (_pageShown == 2) RefreshArms(); else Refresh();
        }

        void KidTabs()
        {
            for (int h = 0; h < 2; h++)
            {
                bool on = (int)Kid == h;
                _kidTags[h].style.opacity = on ? 1f : 0.55f;
                _kidTags[h].style.rotate = new Rotate(on ? 6f : 0f);
                _kidTags[h].style.borderBottomColor = on ? new Color(0.96f, 0.6f, 0.25f) : new Color(0.92f, 0.86f, 0.78f);
            }
            for (int i = 0; i < 4; i++) _shelfLabels[i].text = ShelfName(LookShelves[i]);
            for (int i = 0; i < ArmsShelves.Length; i++)
            {
                _armsLabels[i].text = ShelfName(ArmsShelves[i]);
                _armsTabs[i].style.display = DisplayStyle.Flex;
            }
        }

        void Refresh()
        {
            var p = _app.Profile;
            El.SetCoins(_coins, p.coins);
            KidTabs();
            for (int i = 0; i < 4; i++) _shelfTabs[i].EnableInClassList("tab-on", !_outfitsMode && LookShelves[i] == _shelf);
            _outfitTab.EnableInClassList("tab-on", _outfitsMode);
            // the mirror: equipped look, with the piece or outfit being tried on
            var w = p.Wearing();
            string thobe = w.thobe, head = w.head, glasses = w.glasses, hair = w.hair, ball = p.ball;
            if (_tryingOutfit != null) { thobe = _tryingOutfit.thobe; head = _tryingOutfit.head; glasses = _tryingOutfit.glasses; hair = _tryingOutfit.hair; }
            else if (_trying != null)
            {
                switch (_trying.shelf)
                {
                    case Shelf.Thobe: thobe = _trying.id; break;
                    case Shelf.Head: head = _trying.id; break;
                    case Shelf.Glasses: glasses = _trying.id; break;
                    case Shelf.Ball: ball = _trying.id; break;
                    default: hair = _trying.id; break;
                }
            }
            _mirror.Dress(thobe, head, glasses, hair);
            El.SetImg(_mirrorBall, BallsView.SkinSprite(ball), 30, 30);
            _mirrorBall.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            if (_tryingOutfit != null)
            {
                int cost = Looks.MissingPrice(p, _tryingOutfit);
                _pieceName.text = Loc.T(_tryingOutfit.name);
                SetBuy(cost > 0 ? Loc.T("اشترِ") : Loc.T("البس"), cost, cost <= p.coins);
            }
            else if (_trying != null)
            {
                _pieceName.text = Loc.T(_trying.name);
                SetBuy(Loc.T("اشترِ"), _trying.price, _trying.price <= p.coins);
            }
            else if (_outfitsMode)
            {
                _pieceName.text = "";
                _buy.style.display = DisplayStyle.None;
            }
            else
            {
                var current = Looks.Find(p.Equipped(_shelf));
                _pieceName.text = current != null ? Loc.T(current.name) : "";
                _buy.style.display = DisplayStyle.None;
            }
            bool showTry = _trying != null && _tryingOutfit == null;
            _tryLooks.style.display = showTry ? DisplayStyle.Flex : DisplayStyle.None;
            // pieces on a shelf, or the ready-made looks under the «جاهزة» tab — never both at once
            _grid.Clear();
            if (!_outfitsMode) foreach (var look in Looks.OnShelf(_shelf, Kid)) Tile(look, p, _grid, Refresh);
            _outfits.Clear();
            if (_outfitsMode) foreach (var o in Looks.OutfitsFor(Kid)) OutfitTile(o, p);
        }

        void SetBuy(string label, int price, bool afford) => SetBuy(_buy, label, price, afford);

        static void SetBuy(VisualElement buy, string label, int price, bool afford)
        {
            buy.style.display = DisplayStyle.Flex;
            buy.Clear();
            buy.EnableInClassList("btn-disabled", !afford);
            El.Text(label, "btn-label", buy, 20);
            if (price > 0)
            {
                var pr = El.Box(null, buy);
                pr.style.flexDirection = FlexDirection.Row;
                pr.style.alignItems = Align.Center;
                pr.style.marginRight = 10;
                El.Img("play/coin", pr, 11, 16);
                El.Text(Ar.Num(price), "btn-label", pr, 18).style.marginLeft = 4;
            }
        }

        void Tile(Look look, Profile p, VisualElement grid, System.Action refresh)
        {
            var t = El.Box("tile", grid);
            bool owned = p.Owns(look);
            bool worn = p.Equipped(look.shelf) == look.id;
            bool trying = _trying == look;
            t.EnableInClassList("tile-selected", worn || trying);
            // ثياب aside, a look (head wear, glasses, haircut) shows on the current kid's own head, built from the same
            // layers as the character, so a girl sees رؤيا and never حمودي, and a haircut shows whole instead of a cropped icon
            bool portrait = look.shelf == Shelf.Head || look.shelf == Shelf.Glasses || look.shelf == Shelf.Hair;
            string icon = portrait ? null : IconPath(look);
            if (portrait)
            {
                bool roya = Kid == Hero.Roya;
                string dress = roya ? p.rDress : "thobe_white";
                string bare = roya ? "rhead_none" : "head_none";   // a bareheaded head, so the hair shows
                KidHead head;
                switch (look.shelf)
                {
                    case Shelf.Head:    head = new KidHead(look.id, roya ? p.rHair : p.hair, 64, dress); break;
                    case Shelf.Glasses: head = new KidHead(bare, roya ? p.rHair : p.hair, 64, dress, look.id); break;
                    default:            head = new KidHead(bare, look.id, 64, dress); break;   // haircut
                }
                head.style.position = Position.Absolute;
                head.style.top = roya ? 3 : 6;
                head.style.left = roya ? (104 - KidHead.RoyaW) / 2f : 20;
                t.Add(head);
            }
            else if (icon != null)
            {
                bool ball = look.shelf == Shelf.Ball || look.shelf == Shelf.Ammo;
                var img = El.Img(icon, t, 64, 64);
                img.style.position = Position.Absolute;
                img.style.top = ball ? 12 : 6;
                img.style.left = ball ? 28 : 20;
                img.style.width = ball ? 48 : 64; img.style.height = ball ? 48 : 64;
                img.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            }
            El.Text(look.name, "body", t, 14);
            if (owned) El.Text(Loc.T("معك"), "owned-chip", t);
            else
            {
                var pr = El.Box("price", t);
                El.Img("play/coin", pr, 9, 13);
                El.Text(Ar.Num(look.price), "muted", pr, 13).style.marginRight = 3;
            }
            El.Tap(t, () =>
            {
                _tryingOutfit = null;
                if (owned)
                {
                    p.Equip(look);
                    _trying = null;
                    _app.Save();
                    _app.Session.Dress(p);
                }
                else _trying = look;
                refresh();
            });
        }

        void OutfitTile(Outfit o, Profile p)
        {
            var t = El.Box("tile", _outfits);
            t.style.width = 110; t.style.height = 150;
            t.EnableInClassList("tile-selected", _tryingOutfit == o);
            if (o.hero == Hero.Roya)
            {
                // her ready look, worn: the same layers as the mirror, so nothing is cut at a picture's edge
                var kid = new KidPortrait(60f);
                kid.Dress(o.thobe, o.head, o.glasses, o.hair);
                kid.style.position = Position.Absolute;
                kid.style.top = 5; kid.style.left = 25;
                t.Add(kid);
            }
            else if (OutfitArt.TryGetValue(o.id, out var art))
            {
                var img = El.Img("shop/" + art, t, 70);
                img.style.position = Position.Absolute;
                img.style.top = 6; img.style.left = 20;
                img.style.width = 70; img.style.height = 100;
                img.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            }
            El.Text(o.name, "body", t, 13);
            int cost = Looks.MissingPrice(p, o);
            if (cost == 0) El.Text(Loc.T("معك"), "owned-chip", t);
            else
            {
                var pr = El.Box("price", t);
                El.Img("play/coin", pr, 9, 13);
                El.Text(Ar.Num(cost), "muted", pr, 13).style.marginRight = 3;
            }
            El.Tap(t, () => { _tryingOutfit = o; _trying = null; Refresh(); });
        }

        /// <summary>Not enough dates: say how many are missing, and shake the button that was pressed.</summary>
        void Short(int price, VisualElement button)
        {
            int missing = price - _app.Profile.coins;
            _app.Ui.Toast(missing > 0 ? Loc.Pick("ناقصك ", "You need ") + Ar.Num(missing) + Loc.Pick(" من التمر", " more dates") : Loc.T("ما عندك تمر كافي"));
            Anim.Shake(button);
        }

        void Buy()
        {
            var p = _app.Profile;
            if (_tryingOutfit != null)
            {
                if (!Progress.Buy(p, _tryingOutfit)) { Short(Looks.MissingPrice(p, _tryingOutfit), _buy); return; }
            }
            else if (_trying != null)
            {
                if (!Progress.Buy(p, _trying)) { Short(_trying.price, _pageShown == 2 ? _armsBuy : _buy); return; }
                p.Equip(_trying);
            }
            else return;
            Sound.I?.Play("coins_burst");
            Anim.Stamp(_pageShown == 2 ? _armsStage : _mirror, 0f);
            _trying = null;
            _tryingOutfit = null;
            _app.Save();
            _app.Session.Dress(p);
            if (_pageShown == 2) RefreshArms(); else Refresh();
            _app.CheckAchievements(0.5f);            // «كشخة»: five pieces from محل الشكل
        }

        // ------------------------------------------------------------------ السلاح

        void RefreshArms()
        {
            var p = _app.Profile;
            El.SetCoins(_coins, p.coins);
            KidTabs();
            for (int i = 0; i < ArmsShelves.Length; i++) _armsTabs[i].EnableInClassList("tab-on", ArmsShelves[i] == _armsShelf);
            // no bow yet: the shelf opens on the first one, to try on and buy
            if (_armsShelf == Shelf.Bow && _trying == null && !p.HasBow) _trying = Looks.OnShelf(Shelf.Bow, Kid)[0];
            // the stage shows the piece being tried, or what he has now
            bool arms = Looks.IsWeaponShelf(_armsShelf);
            string weapon = _trying != null && Looks.IsWeaponShelf(_trying.shelf) ? _trying.id : p.Equipped(_armsShelf == Shelf.Bow ? Shelf.Bow : Shelf.Weapon);
            string ammo = _trying != null && _trying.shelf == Shelf.Ammo ? _trying.id : p.ammo;
            string ball = _trying != null && _trying.shelf == Shelf.Ball ? _trying.id : p.ball;
            bool bow = Looks.IsBow(weapon);
            Display(_armsWeapon, arms);
            Display(_armsBag, arms);
            Display(_armsStrip, _armsShelf == Shelf.Ammo || _armsShelf == Shelf.Ball);
            Display(_armsArrow, _armsShelf == Shelf.Ammo);
            Display(_armsBall, false);                    // the balls show on the strip, with their trails
            _armsNote.text = "";
            // the حصى strip sits high, with its arrow under it and space before the note; a ball's strip sits in the middle
            El.Rect(_armsStrip, 18, _armsShelf == Shelf.Ball ? 52 : 12, 256, 84);
            if (arms)
            {
                SetStage(_armsWeapon, Looks.WeaponIcon(weapon));
                SetStage(_armsBag, WeaponLooks.Get(weapon).worn);
                _armsNote.text = bow ? Loc.T("مع جعبتها: السهام ترجع لها لحالها") : Loc.T("مع مخباتها: الحصى يرجع لها");
            }
            else if (_armsShelf == Shelf.Ammo)
            {
                var a = WeaponLooks.GetAmmo(ammo);
                SetStage(_armsStrip, "ammo/strip_" + ammo.Substring(3));
                SetStage(_armsArrow, a.arrow);              // what this حصى turns into with a bow
                _armsNote.text = Loc.T("بالقوس تصير سهام بنفس الشكل");
            }
            else SetStage(_armsStrip, "ammo/ballstrip_" + (ball.StartsWith("ball_") ? ball.Substring(5) : "classic"));
            if (_trying != null)
            {
                _armsName.text = Loc.T(_trying.name);
                SetBuy(_armsBuy, Loc.T("اشترِ"), _trying.price, _trying.price <= p.coins);
            }
            else
            {
                var current = Looks.Find(p.Equipped(_armsShelf));
                _armsName.text = current != null ? Loc.T(current.name) : "";
                _armsBuy.style.display = DisplayStyle.None;
            }
            _tryArms.style.display = _trying != null ? DisplayStyle.Flex : DisplayStyle.None;
            _armsGrid.Clear();
            foreach (var look in Looks.OnShelf(_armsShelf, Kid)) Tile(look, p, _armsGrid, RefreshArms);
        }

        static void Display(VisualElement v, bool on) => v.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        static void SetStage(VisualElement v, string path)
        {
            var s = Sprites.Get(path);
            v.style.backgroundImage = s != null ? new StyleBackground(s) : new StyleBackground();
        }

        // ------------------------------------------------------------------ items and boosts

        ScrollView _gearList;

        void BuildGear()
        {
            var p = _app.Profile;
            El.SetCoins(_coins, p.coins);
            // the list is filled again after each buy, but it stays the same list: it keeps its place instead of jumping up
            if (_gearList == null)
            {
                _gearList = new ScrollView(ScrollViewMode.Vertical);
                El.Rect(_gearList, 8, 0, 374, 0);
                _gearList.style.bottom = 0;
                _gearList.style.height = StyleKeyword.Auto;
                _gearList.verticalScrollerVisibility = ScrollerVisibility.Auto;
                _gearPage.Add(_gearList);
            }
            var scroll = _gearList;
            scroll.Clear();
            Header(scroll, Loc.T("الأغراض"), Loc.T("تستخدمها مرة وحدة وسط المستوى"));
            for (int i = 0; i < 4; i++)
            {
                var item = (Item)i;
                Row(scroll, El.ItemSprite(item), Progress.ItemNames[i], Progress.ItemHelp(item), p.items[i], Progress.Price(item),
                    Progress.ItemOpen(p, item), Loc.T("يفتح في ") + Ar.Level(Progress.IntroLevel(item)), () => Progress.Buy(p, item));
            }
            Header(scroll, Loc.T("المقوّيات"), Loc.T("تختارها قبل المستوى وتشتغل طول المستوى"));
            for (int i = 0; i < 3; i++)
            {
                var boost = (Boost)i;
                Row(scroll, El.BoostSprite(boost, p), Progress.BoostName(boost, p), Progress.BoostHelp(boost, p), p.boosts[i], Progress.Price(boost),
                    Progress.BoostOpen(p, boost), Loc.T("يفتح في ") + Ar.Level(Progress.IntroLevel(boost)), () => Progress.Buy(p, boost));
            }
            // the special shots: each opens after a boss, then a level played with one uses one
            Header(scroll, Loc.T("الذخيرة الخاصة"), Loc.T("تختارها من بطاقة المستوى، وكل مستوى ياخذ وحدة"));
            foreach (var g in Progress.Specials)
            {
                var shot = g;
                Row(scroll, El.ShotSprite(shot, p.weapon, p), Progress.GearName(shot, p.weapon), Progress.GearHelp(shot), Progress.SpecialsLeft(p, shot),
                    Progress.Price(shot), Progress.GearOpen(p, shot), Loc.T("تفتح في ") + Ar.Level(GearRules.UnlockLevel(shot)), () => Progress.Buy(p, shot));
            }
            var note = El.Text(Loc.T("كل شي بالتمر اللي تلقطه وأنت تلعب، وما فيه شراء بفلوس"), "muted", null, 12);
            note.style.marginTop = 14;
            note.style.marginBottom = 40;
            scroll.Add(note);
        }

        void Header(VisualElement parent, string title, string sub)
        {
            var h = El.Text(title, "h2", null, 20);
            h.style.unityTextAlign = TextAnchor.MiddleRight;
            h.style.marginTop = 14;
            parent.Add(h);
            var s = El.Text(sub, "muted", null, 12);
            s.style.unityTextAlign = TextAnchor.MiddleRight;
            parent.Add(s);
        }

        void Row(VisualElement parent, string icon, string name, string help, int have, int price, bool open, string lockedText, System.Func<bool> buy)
        {
            var r = El.Box(null, null);
            parent.Add(r);
            r.style.flexDirection = FlexDirection.RowReverse;
            r.style.alignItems = Align.Center;
            r.style.height = 78;
            r.style.marginTop = 8;
            r.style.paddingLeft = 10; r.style.paddingRight = 10;
            r.style.backgroundColor = Color.white;
            r.style.borderBottomWidth = 4;
            r.style.borderBottomColor = new Color(0.92f, 0.86f, 0.78f);
            Round(r, 18);
            var img = El.Img(icon, r, 50, 50);
            img.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            img.style.width = 50; img.style.height = 50;
            var text = El.Box(null, r);
            text.style.flexGrow = 1;
            text.style.marginRight = 10;
            var n = El.Text(name, "h3", text, 16);
            n.style.unityTextAlign = TextAnchor.MiddleRight;
            if (open) El.Badge(img, Ar.Digits(have), -6, -6);
            var hl = El.Text(open ? help : lockedText, "muted", text, 12);
            hl.style.unityTextAlign = TextAnchor.MiddleRight;
            if (!open) { r.style.opacity = 0.55f; return; }
            var b = El.Box("btn btn-small" + (_app.Profile.coins >= price ? "" : " btn-disabled"), r);
            b.style.minWidth = 86;
            b.style.flexDirection = FlexDirection.Row;
            El.Img("play/coin", b, 10, 14);
            El.Text(Ar.Num(price), "btn-label", b, 16).style.marginLeft = 4;
            El.Tap(b, () =>
            {
                if (!buy()) { Short(price, b); return; }
                Sound.I?.Play("coin");
                _app.Save();
                BuildGear();
            });
        }

        public void Tick() { }
    }
}
