using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>
    /// The one UI Toolkit panel. Its reference frame is the concept's 390 x 844 phone, fitted inside the screen the
    /// same way CameraFit fits the board, so the play HUD and the board share coordinates. Arabic runs through the
    /// Advanced Text Generator (HarfBuzz shaping and bidi) with Baloo Bhaijaan 2.
    /// </summary>
    public sealed class UiRoot
    {
        public const float W = 390f, H = 844f;

        public readonly UIDocument Doc;
        public readonly VisualElement Root;     // the whole screen
        public readonly VisualElement Screens;  // full-screen pages: title, map, shop
        public readonly VisualElement Stage;    // 390 x 844, lined up with the board: the play HUD lives here
        public readonly VisualElement Popups;   // cards over everything, with a dimmer
        public readonly VisualElement Toasts;
        public readonly VisualElement Fade;     // full-screen colour for page changes
        public static Font Bold, Semi, Extra;
        readonly VisualElement _dim;
        readonly List<VisualElement> _stack = new List<VisualElement>();

        public UiRoot(Transform parent)
        {
            Bold = Resources.Load<Font>("Fonts/BalooBhaijaan2-Bold");
            Semi = Resources.Load<Font>("Fonts/BalooBhaijaan2-SemiBold");
            Extra = Resources.Load<Font>("Fonts/BalooBhaijaan2-ExtraBold");

            var go = new GameObject("UI");
            go.transform.SetParent(parent, false);
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.name = "Alhaq Panel";
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.referenceResolution = new Vector2Int((int)W, (int)H);
            ps.screenMatchMode = PanelScreenMatchMode.Expand;            // the whole 390 x 844 frame always fits
            ps.clearColor = false;
            ps.sortingOrder = 10;
            var theme = Resources.Load<ThemeStyleSheet>("UI/Theme");
            if (theme != null) ps.themeStyleSheet = theme;
            Doc = go.AddComponent<UIDocument>();
            Doc.panelSettings = ps;

            Root = Doc.rootVisualElement;
            Root.name = "root";
            var sheet = Resources.Load<StyleSheet>("UI/Game");
            if (sheet != null) Root.styleSheets.Add(sheet);
            Root.AddToClassList("app");
            Root.style.unityFontDefinition = FontDefinition.FromFont(Bold);
            Root.style.unityTextGenerator = TextGeneratorType.Advanced;
            // Arabic is laid out right to left: without this every label ran left to right, and a closing «!», «؟» or
            // «:» showed at the start of its sentence (the right) instead of the end (the left). English runs left to right
            ApplyLanguage();
            Root.pickingMode = PickingMode.Ignore;

            Screens = Layer("screens");
            Stage = new VisualElement { name = "stage", pickingMode = PickingMode.Ignore };
            Stage.style.position = Position.Absolute;
            Stage.style.width = W;
            Stage.style.height = H;
            Root.Add(Stage);
            Popups = Layer("popups");
            _dim = new VisualElement { name = "dim" };
            _dim.AddToClassList("dim");
            _dim.style.display = DisplayStyle.None;
            // a tap outside the top card closes it, like its X (cards without an X wait for their own buttons)
            _dim.AddManipulator(new Clickable(() =>
            {
                if (TopPopup?.userData is Action close) { El.OnSound?.Invoke("panel_close"); close(); }
            }));
            Popups.Add(_dim);
            Toasts = Layer("toasts");
            Fade = Layer("fade");
            Fade.style.backgroundColor = new Color(1f, 0.965f, 0.91f, 0f);
            Root.RegisterCallback<GeometryChangedEvent>(_ => Layout());
        }

        /// <summary>The text's direction for the game's language (the screens keep their places in both).</summary>
        public void ApplyLanguage() => Root.languageDirection = Alhaq.Core.Loc.En ? LanguageDirection.LTR : LanguageDirection.RTL;

        VisualElement Layer(string name)
        {
            var v = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            v.style.position = Position.Absolute;
            v.style.left = 0; v.style.top = 0; v.style.right = 0; v.style.bottom = 0;
            Root.Add(v);
            return v;
        }

        /// <summary>Keep the stage centred: extra screen goes to the sides on wide phones, above and below on tall ones.</summary>
        void Layout()
        {
            var r = Root.layout;
            if (float.IsNaN(r.width) || r.width <= 0) return;
            Stage.style.left = (r.width - W) / 2f;
            Stage.style.top = (r.height - H) / 2f;
        }

        public Rect StageRect => new Rect(Stage.resolvedStyle.left, Stage.resolvedStyle.top, W, H);
        public float ScreenW => Root.layout.width;
        public float ScreenH => Root.layout.height;

        /// <summary>True when a screen point (pixels, bottom-left origin) is over a button or card, so the board must not aim.</summary>
        public bool IsOverUi(Vector2 screenPos)
        {
            if (Root.panel == null) return false;
            Vector2 p = RuntimePanelUtils.ScreenToPanel(Root.panel, new Vector2(screenPos.x, Screen.height - screenPos.y));
            var picked = Root.panel.Pick(p);
            return picked != null;
        }

        // ------------------------------------------------------------------ popups

        public bool HasPopup => _stack.Count > 0;
        public VisualElement TopPopup => _stack.Count > 0 ? _stack[_stack.Count - 1] : null;

        /// <summary>Show a card over everything; the dimmer catches taps behind it.</summary>
        public void Push(VisualElement card, bool dim = true)
        {
            _stack.Add(card);
            Popups.Add(card);
            _dim.style.display = dim || _stack.Count > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            _dim.BringToFront();
            card.BringToFront();
            Anim.PopIn(card);
        }

        public void Pop(VisualElement card)
        {
            if (!_stack.Remove(card)) return;
            // while it shrinks away its buttons are dead: a quick second tap on العب or التالي would run them twice
            card.RegisterCallback<PointerDownEvent>(e => e.StopImmediatePropagation(), TrickleDown.TrickleDown);
            Anim.PopOut(card, () => card.RemoveFromHierarchy());
            if (_stack.Count == 0) _dim.style.display = DisplayStyle.None;
            else { _dim.BringToFront(); _stack[_stack.Count - 1].BringToFront(); }
        }

        public void PopAll()
        {
            foreach (var c in _stack.ToArray()) c.RemoveFromHierarchy();
            _stack.Clear();
            _dim.style.display = DisplayStyle.None;
        }

        /// <summary>A short message that slides in at the top and leaves by itself.</summary>
        public void Toast(string text, float seconds = 2.2f)
        {
            var t = new Label(Alhaq.Core.Loc.T(text));
            t.AddToClassList("toast");
            Toasts.Add(t);
            Anim.Toast(t, seconds);
        }

        /// <summary>Fade the screen to cream, run the change, fade back.</summary>
        public void Transition(Action change)
        {
            Anim.Run(0.16f, k => Fade.style.backgroundColor = new Color(1f, 0.965f, 0.91f, k), () =>
            {
                change?.Invoke();
                Anim.Run(0.2f, k => Fade.style.backgroundColor = new Color(1f, 0.965f, 0.91f, 1f - k), null);
            });
        }
    }
}
