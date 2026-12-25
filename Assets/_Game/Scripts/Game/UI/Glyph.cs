using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>
    /// Small vector glyphs drawn with Painter2D for the few symbols the concept sprites do not cover
    /// (close, back, lock, check, retry, music, sound, vibration, play). They stay sharp at any size.
    /// </summary>
    public sealed class Glyph : VisualElement
    {
        public enum Kind { Close, Back, Lock, Check, Retry, Music, Sound, SoundOff, Vibrate, Play, Home, Next, Chest, Calendar, Fast, Language }

        Kind _kind;
        Color _color;

        public Glyph(Kind kind, Color color)
        {
            _kind = kind;
            _color = color;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(Kind kind, Color color) { _kind = kind; _color = color; MarkDirtyRepaint(); }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float w = contentRect.width, h = contentRect.height;
            if (w <= 0 || h <= 0) return;
            float s = Mathf.Min(w, h);
            Vector2 c = new Vector2(w / 2f, h / 2f);
            Vector2 P(float x, float y) => c + new Vector2(x, y) * s;
            p.strokeColor = _color;
            p.fillColor = _color;
            p.lineWidth = s * 0.14f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            switch (_kind)
            {
                case Kind.Close:
                    Line(p, P(-0.32f, -0.32f), P(0.32f, 0.32f));
                    Line(p, P(0.32f, -0.32f), P(-0.32f, 0.32f));
                    break;
                case Kind.Back:     // points right: the back direction in a right-to-left layout
                    p.BeginPath(); p.MoveTo(P(-0.15f, -0.35f)); p.LineTo(P(0.2f, 0f)); p.LineTo(P(-0.15f, 0.35f)); p.Stroke();
                    break;
                case Kind.Next:
                    p.BeginPath(); p.MoveTo(P(0.15f, -0.35f)); p.LineTo(P(-0.2f, 0f)); p.LineTo(P(0.15f, 0.35f)); p.Stroke();
                    break;
                case Kind.Lock:
                    p.lineWidth = s * 0.11f;
                    p.BeginPath(); p.Arc(P(0, -0.12f), s * 0.2f, 180f, 360f); p.Stroke();
                    Line(p, P(-0.2f, -0.12f), P(-0.2f, 0.02f));
                    Line(p, P(0.2f, -0.12f), P(0.2f, 0.02f));
                    RoundRect(p, P(-0.32f, 0f), s * 0.64f, s * 0.42f, s * 0.08f);
                    p.Fill();
                    break;
                case Kind.Check:
                    p.BeginPath(); p.MoveTo(P(-0.3f, 0.02f)); p.LineTo(P(-0.08f, 0.24f)); p.LineTo(P(0.32f, -0.22f)); p.Stroke();
                    break;
                case Kind.Retry:
                    p.BeginPath(); p.Arc(c, s * 0.3f, -60f, 220f); p.Stroke();
                    p.BeginPath(); p.MoveTo(P(0.06f, -0.42f)); p.LineTo(P(0.26f, -0.26f)); p.LineTo(P(0.02f, -0.16f)); p.ClosePath(); p.Fill();
                    break;
                case Kind.Music:
                    p.lineWidth = s * 0.1f;
                    Line(p, P(-0.08f, 0.22f), P(-0.08f, -0.32f));
                    Line(p, P(0.28f, 0.14f), P(0.28f, -0.4f));
                    Line(p, P(-0.08f, -0.32f), P(0.28f, -0.4f));
                    Disc(p, P(-0.2f, 0.24f), s * 0.13f);
                    Disc(p, P(0.16f, 0.16f), s * 0.13f);
                    break;
                case Kind.Sound:
                case Kind.SoundOff:
                    p.BeginPath(); p.MoveTo(P(-0.38f, -0.12f)); p.LineTo(P(-0.2f, -0.12f)); p.LineTo(P(0.02f, -0.32f));
                    p.LineTo(P(0.02f, 0.32f)); p.LineTo(P(-0.2f, 0.12f)); p.LineTo(P(-0.38f, 0.12f)); p.ClosePath(); p.Fill();
                    p.lineWidth = s * 0.09f;
                    if (_kind == Kind.Sound)
                    {
                        p.BeginPath(); p.Arc(P(0.02f, 0f), s * 0.18f, -45f, 45f); p.Stroke();
                        p.BeginPath(); p.Arc(P(0.02f, 0f), s * 0.32f, -45f, 45f); p.Stroke();
                    }
                    else
                    {
                        Line(p, P(0.16f, -0.14f), P(0.4f, 0.14f));
                        Line(p, P(0.4f, -0.14f), P(0.16f, 0.14f));
                    }
                    break;
                case Kind.Vibrate:
                    p.lineWidth = s * 0.09f;
                    RoundRect(p, P(-0.16f, -0.36f), s * 0.32f, s * 0.72f, s * 0.07f);
                    p.Stroke();
                    Line(p, P(-0.3f, -0.16f), P(-0.3f, 0.16f));
                    Line(p, P(0.3f, -0.16f), P(0.3f, 0.16f));
                    Line(p, P(-0.42f, -0.08f), P(-0.42f, 0.08f));
                    Line(p, P(0.42f, -0.08f), P(0.42f, 0.08f));
                    break;
                case Kind.Play:     // the play triangle points left in Arabic
                    p.BeginPath(); p.MoveTo(P(0.26f, -0.32f)); p.LineTo(P(-0.3f, 0f)); p.LineTo(P(0.26f, 0.32f)); p.ClosePath(); p.Fill();
                    break;
                case Kind.Language:
                    // the universal language mark: the character 文 (a top dot and bar over a crossing 乂), like Google Translate
                    p.lineWidth = s * 0.1f;
                    Line(p, P(-0.02f, -0.46f), P(0.03f, -0.34f));      // the top dot (亠)
                    Line(p, P(-0.3f, -0.2f), P(0.3f, -0.2f));          // the bar under it
                    p.BeginPath(); p.MoveTo(P(0.1f, -0.2f)); p.LineTo(P(-0.32f, 0.44f)); p.Stroke();   // the left-falling stroke 丿
                    p.BeginPath(); p.MoveTo(P(-0.14f, -0.02f)); p.LineTo(P(0.32f, 0.44f)); p.Stroke(); // the right-falling stroke ㇏
                    break;
                case Kind.Fast:     // two play triangles, pointing left like Play
                    p.BeginPath(); p.MoveTo(P(0.04f, -0.28f)); p.LineTo(P(-0.4f, 0f)); p.LineTo(P(0.04f, 0.28f)); p.ClosePath(); p.Fill();
                    p.BeginPath(); p.MoveTo(P(0.42f, -0.28f)); p.LineTo(P(-0.02f, 0f)); p.LineTo(P(0.42f, 0.28f)); p.ClosePath(); p.Fill();
                    break;
                case Kind.Home:
                    p.BeginPath(); p.MoveTo(P(-0.36f, 0.02f)); p.LineTo(P(0f, -0.32f)); p.LineTo(P(0.36f, 0.02f)); p.Stroke();
                    RoundRect(p, P(-0.24f, -0.02f), s * 0.48f, s * 0.36f, s * 0.04f);
                    p.Fill();
                    break;
                case Kind.Chest:
                    RoundRect(p, P(-0.36f, -0.12f), s * 0.72f, s * 0.44f, s * 0.06f); p.Fill();
                    p.BeginPath(); p.Arc(P(0, -0.12f), s * 0.36f, 180f, 360f); p.ClosePath(); p.Fill();
                    break;
                case Kind.Calendar:
                    p.lineWidth = s * 0.09f;
                    RoundRect(p, P(-0.34f, -0.28f), s * 0.68f, s * 0.6f, s * 0.08f); p.Stroke();
                    Line(p, P(-0.34f, -0.1f), P(0.34f, -0.1f));
                    Line(p, P(-0.16f, -0.38f), P(-0.16f, -0.2f));
                    Line(p, P(0.16f, -0.38f), P(0.16f, -0.2f));
                    break;
            }
        }

        static void Line(Painter2D p, Vector2 a, Vector2 b) { p.BeginPath(); p.MoveTo(a); p.LineTo(b); p.Stroke(); }

        static void Disc(Painter2D p, Vector2 c, float r) { p.BeginPath(); p.Arc(c, r, 0f, 360f); p.ClosePath(); p.Fill(); }

        static void RoundRect(Painter2D p, Vector2 topLeft, float w, float h, float r)
        {
            p.BeginPath();
            p.MoveTo(topLeft + new Vector2(r, 0));
            p.LineTo(topLeft + new Vector2(w - r, 0));
            p.ArcTo(topLeft + new Vector2(w, 0), topLeft + new Vector2(w, r), r);
            p.LineTo(topLeft + new Vector2(w, h - r));
            p.ArcTo(topLeft + new Vector2(w, h), topLeft + new Vector2(w - r, h), r);
            p.LineTo(topLeft + new Vector2(r, h));
            p.ArcTo(topLeft + new Vector2(0, h), topLeft + new Vector2(0, h - r), r);
            p.LineTo(topLeft + new Vector2(0, r));
            p.ArcTo(topLeft, topLeft + new Vector2(r, 0), r);
            p.ClosePath();
        }
    }
}
