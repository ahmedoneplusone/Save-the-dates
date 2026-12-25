using System;
using System.Collections.Generic;
using Alhaq.Core;
using Alhaq.Game.Meta;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    public enum LoadKind { Eat, Sling, Ball }

    /// <summary>
    /// The short loading curtain between the map and a level (a second or so). It covers the screen while the page
    /// changes underneath, with the kid in a sunny circle: on the way to the map a close-up of him taking a date from
    /// the basket and eating it (<see cref="KidBust"/>), on the way into a level pulling back his نبّاطة or bow (the
    /// one chosen in محل الشكل, with its حصاة or arrow), or bouncing his football on football levels.
    /// </summary>
    public static class Loader
    {
        const float In = 0.18f, Out = 0.24f;
        static readonly Color Cream = new Color(1f, 0.965f, 0.91f);
        static bool _busy;

        public static bool Busy => _busy;

        /// <summary>Cover the screen, run change while covered, play the kid's moment, then reveal and run revealed.</summary>
        public static void Run(UiRoot ui, LoadKind kind, Profile p, Gear gear, Action change, Action revealed = null)
        {
            if (_busy) { change?.Invoke(); revealed?.Invoke(); return; }
            _busy = true;
            float hold = kind == LoadKind.Eat ? KidBust.Duration : 1.0f;
            var curtain = new VisualElement { name = "loader", pickingMode = PickingMode.Position };
            curtain.style.position = Position.Absolute;
            curtain.style.left = 0; curtain.style.top = 0; curtain.style.right = 0; curtain.style.bottom = 0;
            curtain.style.backgroundColor = Cream;
            curtain.style.opacity = 0;
            ui.Fade.Add(curtain);

            float cx = ui.ScreenW / 2f, cy = ui.ScreenH / 2f - 20f;
            var sun = Disc(curtain, cx, cy, 236f, new Color(1f, 0.89f, 0.66f));
            var ring = Disc(curtain, cx, cy, 236f, new Color(0, 0, 0, 0));
            ring.style.borderTopWidth = ring.style.borderBottomWidth = ring.style.borderLeftWidth = ring.style.borderRightWidth = 7;
            ring.style.borderTopColor = ring.style.borderBottomColor = ring.style.borderLeftColor = ring.style.borderRightColor = new Color(1f, 0.79f, 0.36f);
            var stage = new VisualElement { pickingMode = PickingMode.Ignore };
            stage.style.position = Position.Absolute;
            stage.style.left = cx - 118f; stage.style.top = cy - 118f;
            stage.style.width = 236f; stage.style.height = 236f;
            stage.style.overflow = Overflow.Hidden;
            stage.style.borderTopLeftRadius = stage.style.borderTopRightRadius = stage.style.borderBottomLeftRadius = stage.style.borderBottomRightRadius = 118f;
            curtain.Add(stage);
            KidPortrait kid = null;
            KidBust bust = null;
            if (kind == LoadKind.Eat)
            {
                bust = new KidBust(p, 236f);
                stage.Add(bust);
            }
            else
            {
                kid = new KidPortrait(118f);
                kid.Dress(p, true);                 // on both feet: the football pose's back leg hides behind the thobe
                kid.Feet(118f, 214f);
                stage.Add(kid);
            }
            var caption = El.Text("", "h3", curtain, 18);
            El.Rect(caption, cx - 140f, cy + 136f, 280f, 30f);
            caption.style.unityTextAlign = TextAnchor.MiddleCenter;
            caption.style.color = new Color(0.47f, 0.3f, 0.12f);
            var weapon = GearRules.WeaponFor(gear, p.weapon);           // the نبّاطة or the bow, for LoadKind.Sling
            string words = kind == LoadKind.Eat ? Loc.T("على الخريطة") : kind == LoadKind.Sling ? (p.IsRoya ? (p.WeaponLook(weapon) == "rw_top" ? Loc.T("نجهّز الخذروف") : Loc.T("نجهّز المهفّة"))
                : weapon == Weapon.Bow ? Loc.T("نجهّز القوس") : Loc.T("نجهّز النبّاطة")) : Loc.T("نسخّن الكورة");

            Anim.Run(In, k =>
            {
                curtain.style.opacity = k;
                Anim.Scale(sun, Mathf.LerpUnclamped(0.6f, 1f, Anim.OutBack(k, 2f)));
                Anim.Scale(ring, Mathf.LerpUnclamped(0.6f, 1f, Anim.OutBack(k, 2f)));
                Anim.Scale(stage, Mathf.LerpUnclamped(0.6f, 1f, Anim.OutBack(k, 2f)));
            }, () =>
            {
                try { change?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                switch (kind)
                {
                    case LoadKind.Eat:      // he keeps grinning while the curtain fades
                        Anim.Run(hold + Out, k => bust.Play(k * (hold + Out)), null, 0f, bust);
                        break;
                    case LoadKind.Sling: Sling(stage, kid, hold, p.WeaponLook(weapon), p.ammo, gear); break;
                    default: Bounce(stage, kid, gear, hold); break;
                }
                // the caption with dots that walk
                Anim.Run(hold, k => caption.text = words + new string('.', 1 + Mathf.FloorToInt(k * 6f) % 3), null, 0f, caption);
                Anim.Run(Out, k =>
                {
                    curtain.style.opacity = 1f - k;
                    Anim.Scale(stage, 1f + 0.08f * k);
                    Anim.Scale(sun, 1f + 0.08f * k);
                    Anim.Scale(ring, 1f + 0.08f * k);
                }, () =>
                {
                    curtain.RemoveFromHierarchy();
                    _busy = false;
                    try { revealed?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                }, hold);
            });
        }

        static VisualElement Disc(VisualElement parent, float cx, float cy, float d, Color c)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            v.style.position = Position.Absolute;
            v.style.left = cx - d / 2f; v.style.top = cy - d / 2f;
            v.style.width = d; v.style.height = d;
            v.style.backgroundColor = c;
            v.style.borderTopLeftRadius = v.style.borderTopRightRadius = v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = d / 2f;
            parent.Add(v);
            return v;
        }

        static Vector2 KidPoint(KidPortrait kid, float fx, float fy)
        {
            float left = kid.style.left.value.value, top = kid.style.top.value.value;
            return new Vector2(left + kid.Width * fx, top + kid.Height * fy);
        }

        static void Chew(KidPortrait kid, float delay)
        {
            Anim.Run(0.36f, k =>
            {
                float s = 1f + 0.045f * Mathf.Sin(k * Mathf.PI * 4f) * (1f - k);
                kid.style.scale = new Scale(new Vector3(2f - s, s, 1));
            }, () => kid.style.scale = new Scale(Vector3.one), delay);      // no owner: the bob keeps going
        }

        // ------------------------------------------------------------------ into a level: the نبّاطة or bow pulled back and let go

        static void Sling(VisualElement stage, KidPortrait kid, float hold, string weaponId, string ammoId, Gear gear)
        {
            // his own نبّاطة (the fork without its bands, which are drawn here in its colour) or bow (its string drawn here),
            // held out at his side by his shoulder, clear of his face; a bow is turned to shoot outward, away from him
            var kit = Play.WeaponLooks.Get(weaponId);
            var ammo = Play.WeaponLooks.AmmoFor(weaponId, gear, ammoId);
            var sprite = kit.piece != null ? Sprites.Get(kit.piece) : null;
            float sw = kit.bow ? 34f : 40f;
            var piece = El.Img(kit.piece ?? ammo.rock, stage, sw);
            piece.style.position = Position.Absolute;
            if (kit.piece == null) piece.style.display = DisplayStyle.None;      // التيلة: only the marble in her fingers
            float sh = piece.style.height.value.value;
            float scale = sprite != null ? sw / sprite.rect.width : 1f;                    // UI px for a picture px
            Vector2 pivot = sprite != null ? new Vector2(sprite.pivot.x, sprite.rect.height - sprite.pivot.y) * scale : new Vector2(sw / 2f, sh * 0.75f);
            Vector2 grip = KidPoint(kid, 0.86f, 0.56f);
            piece.style.left = grip.x - pivot.x;
            piece.style.top = grip.y - pivot.y;
            piece.style.transformOrigin = new TransformOrigin(pivot.x, pivot.y);
            float flip = kit.bow ? -1f : 1f;
            if (kit.bow) piece.style.scale = new Scale(new Vector3(-1f, 1f, 1f));
            const float px = 6f;                                                          // picture px a board unit
            Vector2 tipA = grip + new Vector2(flip * kit.tipA.x, -kit.tipA.y) * (px * scale);
            Vector2 tipB = grip + new Vector2(flip * kit.tipB.x, -kit.tipB.y) * (px * scale);
            Vector2 rest = kit.bow ? (tipA + tipB) / 2f : (tipA + tipB) / 2f + new Vector2(0f, 6f);
            Vector2 pulled = kit.bow ? rest + new Vector2(-20f, 0f) : new Vector2(grip.x + 18f, grip.y + 22f);
            // the leather pouch dot belongs to his نبّاطة only — her مهفّة and التيلة have no bands or pouch
            var band = new Band(tipA, tipB, rest, kit.line, kit.bow ? 1.6f : 3f, !kit.bow && !kit.NoBands);
            stage.Add(band);
            band.BringToFront();
            // the حصاة in the pouch, or the arrow on the string
            var shot = El.Img(Play.WeaponLooks.ShotSprite(ammo, kit), stage, kit.bow ? 34f : 18f);
            shot.style.position = Position.Absolute;
            float shw = shot.style.width.value.value, shh = shot.style.height.value.value;
            float pull = 0.5f, release = 0.56f;
            int ticks = -1;
            kid.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(94));
            Anim.Run(hold, k =>
            {
                float t = k * hold;
                Vector2 pouch;
                if (t < pull)
                {
                    float e = Anim.InOut(t / pull);
                    pouch = Vector2.Lerp(rest, pulled, e);
                    kid.style.rotate = new Rotate(-5f * e);
                    // the مهفّة tilts back for its flap; his نبّاطة barely moves as the pouch is drawn
                    // the خذروف winds back as the string is pulled; the مهفّة tilts back for its flap; his نبّاطة barely moves
                    piece.style.rotate = new Rotate((kit.top ? -40f : kit.fan ? -15f : 4f) * e);
                    if (!kit.NoBands)   // the ratchet of a drawn band — her tools have none
                    {
                        int tick = Mathf.FloorToInt(e * 4f);
                        if (tick != ticks) { ticks = tick; Sound.I?.Play("aim_tick", 0.35f, 0.8f + 0.1f * tick, 0.02f); }
                    }
                }
                else if (t < release) pouch = pulled + new Vector2(Mathf.Sin(t * 90f) * 0.8f, 0);      // holding, trembling a little
                else
                {
                    float e = (t - release) / Mathf.Max(0.01f, hold - release);
                    if (ticks < 99) { ticks = 99; Sound.I?.Play(kit.sound, 0.9f); Sound.I?.Buzz(15); }
                    pouch = Vector2.LerpUnclamped(pulled, rest, Anim.OutElastic(Mathf.Clamp01(e * 1.6f)));
                    kid.style.rotate = new Rotate(Mathf.Lerp(-5f, 4f, Mathf.Clamp01(e * 3f)) * (1f - e));
                    // the مهفّة swings forward from its tilt-back — the flap that sends the حصاة
                    // on release the خذروف whirls fast; the مهفّة swings forward from its tilt — the flap that sends the حصاة
                    piece.style.rotate = new Rotate(kit.top ? -40f + 400f * Anim.OutCubic(e) : (kit.fan ? -15f : 4f) * (1f - Mathf.Clamp01(e * 3f)));
                }
                band.Pouch = pouch;
                band.MarkDirtyRepaint();
                // the shot sits in the pouch (or on the string) until the release, then flies off the top of the circle
                Vector2 pp = pouch;
                if (t >= release)
                {
                    float f = Mathf.Clamp01((t - release) / 0.22f);
                    pp = Vector2.Lerp(pulled, kit.bow ? new Vector2(rest.x + 140f, -30f) : new Vector2(rest.x - 60f, -40f), Anim.OutCubic(f));
                    shot.style.opacity = 1f - f * 0.3f;
                }
                if (kit.bow)
                {
                    // the arrow lies on the string, its nock at the string, pointing out (up a little as it flies)
                    shot.style.left = pp.x;
                    shot.style.top = pp.y - shh / 2f;
                    shot.style.rotate = new Rotate(t >= release ? -12f : 0f);
                }
                else
                {
                    shot.style.left = pp.x - shw / 2f;
                    shot.style.top = pp.y - shh / 2f;
                }
            }, () => kid.style.rotate = new Rotate(0), 0f, band);
        }

        /// <summary>A نبّاطة's rubber from each fork tip to the pouch, or a bow's string from tip to tip through the nock.</summary>
        sealed class Band : VisualElement
        {
            readonly Vector2 _a, _b;
            public Vector2 Pouch;

            public Band(Vector2 a, Vector2 b, Vector2 pouch, Color color, float width, bool leather)
            {
                _a = a; _b = b; Pouch = pouch;
                pickingMode = PickingMode.Ignore;
                style.position = Position.Absolute;
                style.left = 0; style.top = 0; style.right = 0; style.bottom = 0;
                generateVisualContent += ctx =>
                {
                    var p = ctx.painter2D;
                    p.strokeColor = color;
                    p.lineWidth = width;
                    p.lineCap = LineCap.Round;
                    p.BeginPath(); p.MoveTo(_a); p.LineTo(Pouch); p.LineTo(_b); p.Stroke();
                    if (!leather) return;
                    p.fillColor = new Color(0.45f, 0.3f, 0.2f);
                    p.BeginPath(); p.Arc(Pouch, 6f, 0f, 360f); p.Fill();
                };
            }
        }

        // ------------------------------------------------------------------ into a football level: keepy-uppy

        static void Bounce(VisualElement stage, KidPortrait kid, Gear gear, float hold)
        {
            // the ball goes up and down off his foot, in front of his legs, never as high as his face
            // his ball in its skin from السلاح (the twin too); the ember and rocket balls keep their own look
            var pr = App.I != null ? App.I.Profile : null;
            string look = gear != Gear.Twin && Progress.IsSpecial(gear) ? El.GearSprite(gear) : pr != null ? BallsView.SkinSprite(pr.ball) : El.GearSprite(Gear.Football);
            var ball = El.Img(look, stage, 28f);
            ball.style.position = Position.Absolute;
            Vector2 foot = KidPoint(kid, 0.6f, 0.92f);          // his right shoe
            const int touches = 3;
            int last = -1;
            Anim.Run(hold, k =>
            {
                float t = k * touches;
                int i = Mathf.Min(touches - 1, Mathf.FloorToInt(t));
                float f = t - i;
                float up = 4f * f * (1f - f) * (i == touches - 1 ? 46f : 36f);
                ball.style.left = foot.x - 14f + Mathf.Sin(k * 9f) * 3f;
                ball.style.top = foot.y - 28f - up;
                ball.style.rotate = new Rotate(k * 720f);
                if (i != last) { last = i; Sound.I?.Play("kick", 0.4f, 1f + 0.06f * i, 0.02f); Chew(kid, 0f); }
            }, null, 0f, ball);
            Anim.Bob(kid, 2f, 0.5f);
        }
    }
}
