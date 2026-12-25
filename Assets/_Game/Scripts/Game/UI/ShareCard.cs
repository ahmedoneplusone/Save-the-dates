using Alhaq.Core;
using Alhaq.Game.Meta;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>
    /// The share image (update 1.7): a square «برج فخر» card drawn with the game's own art — the kid in the player's
    /// look, the goat, stars and the score — rendered off screen to a PNG so it can go to Snapchat, WhatsApp and the
    /// rest through the OS share sheet (Share). Nothing is uploaded by the game itself.
    /// </summary>
    public static class ShareCard
    {
        public const int Size = 1080;

        /// <summary>Makes the off-screen panel that the card is drawn into, and returns its root to build on.</summary>
        public static (GameObject go, RenderTexture rt, VisualElement root) Begin()
        {
            var rt = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { name = "ShareRT" };
            rt.Create();
            var go = new GameObject("ShareDoc");
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.targetTexture = rt;
            ps.scaleMode = PanelScaleMode.ConstantPixelSize;
            ps.clearColor = true;   // the panel clears to transparent; the card draws its own background
            var theme = Resources.Load<ThemeStyleSheet>("UI/Theme");
            if (theme != null) ps.themeStyleSheet = theme;
            var doc = go.AddComponent<UIDocument>();
            doc.panelSettings = ps;
            var root = doc.rootVisualElement;
            var sheet = Resources.Load<StyleSheet>("UI/Game");
            if (sheet != null) root.styleSheets.Add(sheet);
            root.style.unityFontDefinition = FontDefinition.FromFont(UiRoot.Bold);
            root.style.unityTextGenerator = TextGeneratorType.Advanced;
            root.languageDirection = Loc.En ? LanguageDirection.LTR : LanguageDirection.RTL;
            root.style.width = Size; root.style.height = Size;
            var bg = new VisualElement();
            bg.style.position = Position.Absolute;
            bg.style.left = 0; bg.style.top = 0; bg.style.width = Size; bg.style.height = Size;
            bg.style.backgroundColor = new Color(1f, 0.96f, 0.9f);
            root.Add(bg);
            return (go, rt, root);
        }

        /// <summary>Draws the brag card for a finished level into the root.</summary>
        public static void Build(VisualElement root, App app, TurnLoop loop, LevelData L)
        {
            var p = app.Profile;
            bool endless = L.endless;
            bool roya = p.IsRoya;

            // a soft frame
            var frame = new VisualElement();
            frame.style.position = Position.Absolute;
            frame.style.left = 40; frame.style.top = 40; frame.style.width = Size - 80; frame.style.height = Size - 80;
            frame.style.backgroundColor = new Color(1f, 0.99f, 0.95f);
            frame.style.borderTopLeftRadius = frame.style.borderTopRightRadius = frame.style.borderBottomLeftRadius = frame.style.borderBottomRightRadius = 48;
            frame.style.borderBottomWidth = 14;
            frame.style.borderBottomColor = new Color(1f, 0.79f, 0.24f);
            root.Add(frame);

            // app name
            var title = El.Text(Loc.T("الحق التمر"), "h1", frame, 76);
            title.style.position = Position.Absolute;
            title.style.top = 36; title.style.left = 0; title.style.width = Size - 80;
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            title.style.color = new Color(0.42f, 0.28f, 0.12f);

            // the kid in the player's own look, and the goat beside
            var kid = new KidPortrait(420f);
            kid.Dress(p, standing: true);
            kid.style.position = Position.Absolute;
            kid.style.left = roya ? Size - 80 - 560 : 160;
            kid.style.top = 180;
            frame.Add(kid);

            var goat = El.Img("goat/calm", frame, 300, 300);
            goat.style.position = Position.Absolute;
            goat.style.left = roya ? 150 : Size - 80 - 450;
            goat.style.top = 420;
            goat.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);

            // stars (levels) or the turn count (endless)
            var strip = new VisualElement();
            strip.style.position = Position.Absolute;
            strip.style.top = 700; strip.style.left = 0; strip.style.width = Size - 80;
            strip.style.flexDirection = FlexDirection.Row;
            strip.style.justifyContent = Justify.Center;
            frame.Add(strip);
            if (endless)
            {
                var t = El.Text(Loc.T("صمدت ") + Ar.Digits(loop.Turn - 1) + Loc.T(" دور"), "h1", strip, 64);
                t.style.color = new Color(0.94f, 0.55f, 0.14f);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    var st = El.Img(i < loop.Stars ? "play/star_on" : "play/star_off", strip, 120, 116);
                    st.style.marginLeft = 10; st.style.marginRight = 10;
                    st.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
                }
            }

            // the line under it
            string sub = endless ? ""
                       : Loc.T("المستوى ") + Ar.Digits(L.id) + "  ·  " + Ar.Num(loop.Score);
            if (sub.Length > 0)
            {
                var s = El.Text(sub, "h2", frame, 54);
                s.style.position = Position.Absolute;
                s.style.top = 836; s.style.left = 0; s.style.width = Size - 80;
                s.style.unityTextAlign = TextAnchor.MiddleCenter;
                s.style.color = new Color(0.45f, 0.33f, 0.14f);
            }

            // a call to play
            var cta = El.Text(Loc.T("تقدر تكسر رقمي؟"), "h2", frame, 46);
            cta.style.position = Position.Absolute;
            cta.style.top = 916; cta.style.left = 0; cta.style.width = Size - 80;
            cta.style.unityTextAlign = TextAnchor.MiddleCenter;
            cta.style.color = new Color(0.55f, 0.45f, 0.36f);
        }

        /// <summary>Reads the rendered panel back as PNG bytes.</summary>
        public static byte[] Capture(RenderTexture rt)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            var png = tex.EncodeToPNG();
            Object.Destroy(tex);
            return png;
        }

        public static void End(GameObject go, RenderTexture rt)
        {
            if (go != null) Object.Destroy(go);
            if (rt != null) { rt.Release(); Object.Destroy(rt); }
        }

        /// <summary>The text that rides along with the image in the share sheet.</summary>
        public static string Caption(TurnLoop loop, LevelData L)
        {
            if (L.endless) return Loc.T("صمدت ") + Ar.Digits(loop.Turn - 1) + Loc.T(" دور") + " — " + Loc.T("الحق التمر");
            return Loc.T("المستوى ") + Ar.Digits(L.id) + " — " + Loc.T("الحق التمر");
        }
    }
}
