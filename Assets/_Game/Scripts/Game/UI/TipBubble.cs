using System;
using Alhaq.Core;
using Alhaq.Game.Meta;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>
    /// A tip on the play screen (Tips): a white card with a title and a line or two, its tail pointing at what it is about
    /// (a piece on the board, the goat, the level pill, the star bar or تسريع), which gets a pulsing gold ring. It stays
    /// until the player taps it or shoots; the board can still be aimed at round it. Lives on the HUD, in stage units
    /// (the 390 x 844 frame, the same as board units).
    /// </summary>
    public sealed class TipBubble
    {
        const float W = 286f;                              // the card's width
        const float Gap = 14f;                             // between the card and what it points at
        static readonly Color Edge = new Color(0.85f, 0.87f, 0.92f);
        static readonly Color Ring = new Color(1f, 0.79f, 0.24f);

        readonly VisualElement _card, _tailUp, _tailDown, _ring;
        readonly Label _title, _text;
        readonly Action<Tip, bool> _closed;
        Tip _tip;
        float _shownAt;

        /// <summary>closed(tip, read): read when it was tapped away, or up for a second before it went.</summary>
        public TipBubble(VisualElement parent, Action<Tip, bool> closed)
        {
            _closed = closed;
            _ring = new VisualElement { pickingMode = PickingMode.Ignore };
            _ring.style.position = Position.Absolute;
            _ring.style.borderTopWidth = _ring.style.borderBottomWidth = _ring.style.borderLeftWidth = _ring.style.borderRightWidth = 3;
            _ring.style.borderTopColor = _ring.style.borderBottomColor = _ring.style.borderLeftColor = _ring.style.borderRightColor = Ring;
            _ring.style.backgroundColor = new Color(1f, 0.86f, 0.4f, 0.16f);
            _ring.style.display = DisplayStyle.None;
            parent.Add(_ring);

            _card = new VisualElement();
            _card.style.position = Position.Absolute;
            _card.style.width = W;
            _card.style.backgroundColor = Color.white;
            _card.style.paddingTop = 10; _card.style.paddingBottom = 12;
            _card.style.paddingLeft = 18; _card.style.paddingRight = 18;
            _card.style.borderTopLeftRadius = _card.style.borderTopRightRadius = _card.style.borderBottomLeftRadius = _card.style.borderBottomRightRadius = 18;
            _card.style.borderBottomWidth = 3;
            _card.style.borderBottomColor = Edge;
            _card.style.display = DisplayStyle.None;
            parent.Add(_card);
            // the tail on the side facing what the tip is about (one shows at a time); a turned square, half inside the card
            _tailUp = Tail(true);
            _tailDown = Tail(false);
            _title = El.Text("", "h3", _card, 16);
            _title.style.color = new Color(0.86f, 0.42f, 0.08f);
            _text = El.Text("", "body", _card, 14.5f);
            _text.style.marginTop = 2;
            var close = new Glyph(Glyph.Kind.Close, new Color(0.24f, 0.24f, 0.33f, 0.4f)) { pickingMode = PickingMode.Ignore };
            El.Rect(close, 10, 10, 11, 11);
            _card.Add(close);
            El.Tap(_card, () => Hide(true));
        }

        VisualElement Tail(bool up)
        {
            var t = new VisualElement { pickingMode = PickingMode.Ignore };
            t.style.position = Position.Absolute;
            t.style.width = 16; t.style.height = 16;
            t.style.backgroundColor = Color.white;                  // white on white inside the card, a point outside it
            t.style.rotate = new Rotate(45);
            if (up) t.style.top = -7; else t.style.bottom = -9;
            t.style.display = DisplayStyle.None;
            _card.Add(t);
            t.SendToBack();
            return t;
        }

        public bool Showing => _tip != null;
        public Tip Current => _tip;

        /// <summary>Show a tip. target: what it points at (stage units), or null for a card in the open sky. round: a round ring.</summary>
        public void Show(Tip tip, Rect? target, bool round)
        {
            if (_tip != null) Hide(false);
            _tip = tip;
            _shownAt = Time.unscaledTime;
            _title.text = Loc.T(tip.title);
            _text.text = Loc.T(tip.text);
            _tailUp.style.display = _tailDown.style.display = DisplayStyle.None;
            if (target is Rect r)
            {
                Vector2 c = r.center;
                float left = Mathf.Clamp(c.x - W / 2f, 10f, UiRoot.W - 10f - W);
                float tailX = Mathf.Clamp(c.x - left - 8f, 20f, W - 36f);
                _card.style.left = left;
                if (c.y < 430f)
                {
                    // what sits high up: the card hangs under it
                    _card.style.top = r.yMax + Gap;
                    _card.style.bottom = StyleKeyword.Auto;
                    _tailUp.style.left = tailX;
                    _tailUp.style.display = DisplayStyle.Flex;
                }
                else
                {
                    // what sits low down: the card stands over it
                    _card.style.top = StyleKeyword.Auto;
                    _card.style.bottom = UiRoot.H - (r.yMin - Gap);
                    _tailDown.style.left = tailX;
                    _tailDown.style.display = DisplayStyle.Flex;
                }
                El.Rect(_ring, r.x, r.y, r.width, r.height);
                float radius = round ? Mathf.Min(r.width, r.height) / 2f : Mathf.Min(16f, r.height / 2f);
                _ring.style.borderTopLeftRadius = _ring.style.borderTopRightRadius = _ring.style.borderBottomLeftRadius = _ring.style.borderBottomRightRadius = radius;
                _ring.style.display = DisplayStyle.Flex;
                Pulse();
            }
            else
            {
                // nothing to point at: in the open sky between the dates and the kid
                _card.style.left = (UiRoot.W - W) / 2f;
                _card.style.top = 330f;
                _card.style.bottom = StyleKeyword.Auto;
                Anim.Stop(_ring);
                _ring.style.display = DisplayStyle.None;
            }
            _card.pickingMode = PickingMode.Position;
            _card.style.display = DisplayStyle.Flex;
            _card.BringToFront();
            Anim.PopIn(_card);
            Sound.I?.Play("button", 0.45f, 1.25f);
        }

        void Pulse()
        {
            if (_ring.style.display == DisplayStyle.None) return;
            Anim.Run(1.2f, k =>
            {
                float w = Mathf.Sin(k * Mathf.PI);
                Anim.Scale(_ring, 1f + 0.1f * w);
                _ring.style.opacity = 0.5f + 0.5f * w;
            }, Pulse, 0f, _ring);
        }

        /// <summary>Put the tip away: tapped, or the shot went (it counts as read if it was up for a second).</summary>
        public void Hide(bool tapped)
        {
            if (_tip == null) return;
            var tip = _tip;
            bool read = tapped || Time.unscaledTime - _shownAt >= 1f;
            _tip = null;
            Anim.Stop(_ring);
            _ring.style.display = DisplayStyle.None;
            Anim.PopOut(_card, () => { if (_tip == null) _card.style.display = DisplayStyle.None; });
            _closed?.Invoke(tip, read);
        }

        /// <summary>Gone at once, with no say on whether it was read (the level was left).</summary>
        public void Clear()
        {
            if (_tip != null) Hide(false);
            Anim.Stop(_card);
            _card.style.display = DisplayStyle.None;
        }
    }
}
