using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>
    /// A tiny tween runner for the UI (ticked once a frame by the App). Cards pop in with a little overshoot,
    /// buttons squash when pressed, numbers count up. Kept small and code-driven, like the 120 fps animation plan.
    /// </summary>
    public static class Anim
    {
        sealed class Tween
        {
            public float t, dur, delay;
            public Action<float> apply;
            public Action done;
            public object owner;
        }

        static readonly List<Tween> _tweens = new List<Tween>();
        static readonly List<Tween> _adding = new List<Tween>();

        /// <summary>Slows every UI tween down (test tools, to catch an animation half way); 1 in the game.</summary>
        public static float TimeScale = 1f;

        public static void Tick(float dt)
        {
            dt *= TimeScale;
            if (_adding.Count > 0) { _tweens.AddRange(_adding); _adding.Clear(); }
            for (int i = _tweens.Count - 1; i >= 0; i--)
            {
                // a callback can Stop or Clear other tweens and shrink the list under us (it threw ArgumentOutOfRange)
                if (i >= _tweens.Count) continue;
                var tw = _tweens[i];
                if (tw.delay > 0) { tw.delay -= dt; if (tw.delay > 0) continue; }
                tw.t = Mathf.Min(tw.dur, tw.t + dt);
                float k = tw.dur <= 0 ? 1f : tw.t / tw.dur;
                try { tw.apply?.Invoke(k); } catch (Exception e) { Debug.LogException(e); tw.t = tw.dur; }
                if (tw.t >= tw.dur)
                {
                    if (i < _tweens.Count && _tweens[i] == tw) _tweens.RemoveAt(i);
                    else _tweens.Remove(tw);                     // the list moved (or it was already stopped)
                    try { tw.done?.Invoke(); } catch (Exception e) { Debug.LogException(e); }
                }
            }
        }

        /// <summary>Run apply(k) with k from 0 to 1 over the duration; owner lets a newer tween replace an older one.</summary>
        public static void Run(float dur, Action<float> apply, Action done = null, float delay = 0f, object owner = null)
        {
            if (owner != null) Stop(owner);
            _adding.Add(new Tween { dur = dur, apply = apply, done = done, delay = delay, owner = owner });
        }

        public static void Stop(object owner)
        {
            _tweens.RemoveAll(t => t.owner == owner);
            _adding.RemoveAll(t => t.owner == owner);
        }

        public static void Clear() { _tweens.Clear(); _adding.Clear(); }

        // ------------------------------------------------------------------ eases

        public static float OutBack(float k, float s = 1.70158f) { k -= 1f; return k * k * ((s + 1f) * k + s) + 1f; }
        public static float OutCubic(float k) { k -= 1f; return k * k * k + 1f; }
        public static float InCubic(float k) => k * k * k;
        public static float InOut(float k) => k < 0.5f ? 2f * k * k : 1f - Mathf.Pow(-2f * k + 2f, 2f) / 2f;
        public static float OutElastic(float k) => k <= 0 ? 0 : k >= 1 ? 1 : Mathf.Pow(2, -10 * k) * Mathf.Sin((k * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;

        // ------------------------------------------------------------------ ready-made moves

        public static void Scale(VisualElement v, float s) => v.style.scale = new Scale(new Vector3(s, s, 1));

        public static void PopIn(VisualElement v, float delay = 0f)
        {
            v.style.opacity = 0;
            Scale(v, 0.86f);
            Run(0.26f, k =>
            {
                v.style.opacity = Mathf.Clamp01(k * 2.2f);
                Scale(v, Mathf.LerpUnclamped(0.86f, 1f, OutBack(k, 2.2f)));
            }, () => { v.style.opacity = 1; Scale(v, 1f); }, delay, v);
        }

        public static void PopOut(VisualElement v, Action done)
        {
            v.pickingMode = PickingMode.Ignore;
            Run(0.14f, k =>
            {
                v.style.opacity = 1f - k;
                Scale(v, Mathf.Lerp(1f, 0.92f, k));
            }, done, 0f, v);
        }

        /// <summary>Pressed buttons squash a little and spring back.</summary>
        public static void Press(VisualElement v)
        {
            Run(0.22f, k =>
            {
                float s = k < 0.3f ? Mathf.Lerp(1f, 0.9f, k / 0.3f) : Mathf.LerpUnclamped(0.9f, 1f, OutBack((k - 0.3f) / 0.7f, 3f));
                Scale(v, s);
            }, () => Scale(v, 1f), 0f, v);
        }

        /// <summary>A gentle endless bob, for the current level tray and the chest when it is ready.</summary>
        public static void Bob(VisualElement v, float amp = 3f, float period = 1.4f)
        {
            float phase = UnityEngine.Random.value * 6f;
            void Loop()
            {
                if (v.panel == null) return;
                Run(period, k => v.style.translate = new Translate(0, Mathf.Sin((k + phase) * Mathf.PI * 2f) * amp), Loop, 0f, v);
            }
            Loop();
        }

        public static void Pulse(VisualElement v, float amount = 0.06f, float period = 1.1f)
        {
            void Loop()
            {
                if (v.panel == null) return;
                Run(period, k => Scale(v, 1f + amount * Mathf.Sin(k * Mathf.PI * 2f)), Loop, 0f, v);
            }
            Loop();
        }

        public static void Shake(VisualElement v, float amp = 6f)
        {
            Run(0.35f, k => v.style.translate = new Translate(Mathf.Sin(k * 40f) * amp * (1f - k), 0), () => v.style.translate = new Translate(0, 0), 0f, v);
        }

        /// <summary>Count a label up from one number to another.</summary>
        public static void Count(Label label, int from, int to, float dur = 0.8f, float delay = 0f, Func<int, string> format = null)
        {
            format = format ?? Ar.Num;
            label.text = format(from);
            Run(dur, k => label.text = format(Mathf.RoundToInt(Mathf.Lerp(from, to, OutCubic(k)))), () => label.text = format(to), delay, label);
        }

        public static void Toast(Label t, float seconds)
        {
            t.style.opacity = 0;
            t.style.translate = new Translate(0, -30);
            Run(0.25f, k => { t.style.opacity = k; t.style.translate = new Translate(0, Mathf.Lerp(-30, 0, OutBack(k))); }, () =>
                Run(0.3f, k => { t.style.opacity = 1f - k; t.style.translate = new Translate(0, Mathf.Lerp(0, -20, k)); }, () => t.RemoveFromHierarchy(), seconds), 0f, t);
        }

        /// <summary>A star (or any element) lands with a stamp: big, then settles with a wobble.</summary>
        public static void Stamp(VisualElement v, float delay)
        {
            v.style.opacity = 0;
            Run(0.4f, k =>
            {
                v.style.opacity = Mathf.Clamp01(k * 4f);
                Scale(v, Mathf.LerpUnclamped(2.2f, 1f, OutBack(k, 1.4f)));
                v.style.rotate = new Rotate(Mathf.Lerp(-25f, 0f, OutCubic(k)));
            }, () => { Scale(v, 1f); v.style.rotate = new Rotate(0); }, delay, v);
        }
    }
}
