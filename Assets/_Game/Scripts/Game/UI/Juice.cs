using System;
using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.Meta;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>
    /// Little reward animations over everything (they live in the toast layer, above cards and the dimmer):
    /// coins flying from the win card into the coin counter while it ticks up, and the achievement banners.
    /// </summary>
    public static class Juice
    {
        /// <summary>The coin counter is holding this number while coins fly into it (the HUD shows it instead of the profile's).</summary>
        public static int? HeldCoins;

        /// <summary>
        /// Coins pour from an element (the win card's coin box) into the coin counter at the top left, which pops up above
        /// the dimmer and counts from the old total to the new one as they land.
        /// </summary>
        public static void FlyCoins(UiRoot ui, VisualElement from, int before, int after, float delay)
        {
            int gained = after - before;
            if (gained <= 0 || from == null) return;
            HeldCoins = before;
            Rect stage = ui.StageRect;
            var (pill, amount) = El.CoinsPill(ui.Toasts, false);
            El.Rect(pill, stage.x + 14, stage.y + 40, 108, 42);
            pill.pickingMode = PickingMode.Ignore;
            El.SetCoins(amount, before);
            pill.style.opacity = 0;
            Vector2 target = new Vector2(stage.x + 14 + 22, stage.y + 40 + 20);
            int n = Mathf.Clamp(gained / 6, 6, 14);
            int shown = before;
            int landed = 0;
            Anim.Run(0.2f, k => { pill.style.opacity = k; Anim.Scale(pill, Mathf.LerpUnclamped(0.7f, 1f, Anim.OutBack(k, 2f))); }, null, delay);
            for (int i = 0; i < n; i++)
            {
                int index = i;
                var coin = El.Img("play/coin", ui.Toasts, 16.25f, 23f);
                coin.style.position = Position.Absolute;
                coin.pickingMode = PickingMode.Ignore;
                coin.style.opacity = 0;
                coin.style.left = -100; coin.style.top = -100;
                Vector2 jitter = new Vector2(UnityEngine.Random.Range(-60f, 60f), UnityEngine.Random.Range(-14f, 14f));
                Vector2 swing = new Vector2(UnityEngine.Random.Range(-70f, 70f), -90f);
                Vector2 start = Vector2.zero, bend = Vector2.zero;
                bool placed = false;
                float spin = UnityEngine.Random.Range(-360f, 360f);
                Anim.Run(0.62f, k =>
                {
                    if (!placed)
                    {
                        // read the coin box's place now: the card has been laid out by the time the coins start
                        placed = true;
                        Rect src = from.worldBound;
                        Vector2 c = float.IsNaN(src.x) || src.width <= 0 ? new Vector2(ui.ScreenW / 2f, ui.ScreenH / 2f) : src.center;
                        start = c + jitter;
                        bend = Vector2.Lerp(start, target, 0.45f) + swing;
                    }
                    float e = Anim.InCubic(k) * 0.55f + k * 0.45f;
                    Vector2 a = Vector2.Lerp(start, bend, e), b = Vector2.Lerp(bend, target, e);
                    Vector2 p = Vector2.Lerp(a, b, e);
                    coin.style.left = p.x - 8f;
                    coin.style.top = p.y - 11.5f;
                    coin.style.opacity = Mathf.Clamp01(k * 6f);
                    coin.style.rotate = new Rotate(spin * k);
                    Anim.Scale(coin, Mathf.Lerp(1.15f, 0.75f, k));
                }, () =>
                {
                    coin.RemoveFromHierarchy();
                    landed++;
                    shown = landed >= n ? after : before + gained * landed / n;
                    El.SetCoins(amount, shown);
                    Anim.Run(0.16f, k => Anim.Scale(pill, 1f + 0.12f * Mathf.Sin(k * Mathf.PI)), () => Anim.Scale(pill, 1f), 0f, pill);
                    Sound.I?.Play("coin", 0.45f, 1f + 0.035f * index, 0.02f);
                    if (landed >= n)
                    {
                        HeldCoins = null;
                        Anim.Run(0.3f, k => pill.style.opacity = 1f - k, () => pill.RemoveFromHierarchy(), 0.7f);
                    }
                }, delay + 0.15f + 0.055f * i);
            }
        }

        // ------------------------------------------------------------------ achievement banners

        static readonly Queue<Achievement> _banners = new Queue<Achievement>();
        static bool _showing;

        /// <summary>Queue banners for achievements just reached; they slide down one after another.</summary>
        public static void Achieved(UiRoot ui, List<Achievement> got, float delay = 0f)
        {
            if (got == null) return;
            foreach (var a in got) _banners.Enqueue(a);
            if (!_showing && _banners.Count > 0) Anim.Run(0.01f, null, () => Next(ui), delay);
        }

        static void Next(UiRoot ui)
        {
            if (_banners.Count == 0) { _showing = false; return; }
            _showing = true;
            var a = _banners.Dequeue();
            var box = El.Box(null, ui.Toasts);
            box.pickingMode = PickingMode.Ignore;
            box.style.position = Position.Absolute;
            float w = 300f;
            box.style.left = (ui.ScreenW - w) / 2f;
            box.style.top = ui.StageRect.y + 150;           // under the top bar and the toasts
            box.style.width = w;
            box.style.height = 70;
            box.style.flexDirection = FlexDirection.RowReverse;
            box.style.alignItems = Align.Center;
            box.style.backgroundColor = Color.white;
            box.style.paddingLeft = 14; box.style.paddingRight = 10;
            Round(box, 22);
            box.style.borderBottomWidth = 4;
            box.style.borderBottomColor = new Color(0.98f, 0.78f, 0.25f);
            var cup = El.Img("map/nav_icon_trophy", box, 46);
            cup.style.marginLeft = 10;
            var words = El.Box(null, box);
            words.style.flexGrow = 1;
            words.style.alignItems = Align.FlexEnd;
            var top = El.Text(Loc.T("إنجاز جديد!"), "muted", words, 12);
            top.style.color = new Color(0.94f, 0.52f, 0.1f);
            El.Text(a.title, "h3", words, 19).style.color = new Color(0.24f, 0.24f, 0.33f);
            var prize = El.Box(null, box);
            prize.style.flexDirection = FlexDirection.Row;
            prize.style.alignItems = Align.Center;
            El.Img("play/coin", prize, 12, 17);
            var n = El.Text("+" + Ar.Num(a.coins), "num", prize, 17);
            n.style.marginLeft = 4;
            Sound.I?.Play("achievement", 0.85f);
            Sound.I?.Buzz(20);
            box.style.translate = new Translate(0, -110);
            Anim.Run(0.35f, k => box.style.translate = new Translate(0, Mathf.LerpUnclamped(-110f, 0f, Anim.OutBack(k, 1.6f))), () =>
                Anim.Run(0.3f, k => { box.style.translate = new Translate(0, Mathf.Lerp(0f, -110f, Anim.InCubic(k))); box.style.opacity = 1f - k * 0.6f; },
                    () => { box.RemoveFromHierarchy(); Next(ui); }, 2.3f));
            Anim.Stamp(cup, 0.2f);
        }

        static void Round(VisualElement v, float r) => v.style.borderTopLeftRadius = v.style.borderTopRightRadius = v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = r;
    }
}
