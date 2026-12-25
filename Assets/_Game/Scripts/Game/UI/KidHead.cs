using System.Collections.Generic;
using Alhaq.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>
    /// The head on a محل الشكل tile, built from the same dress-up layers as the character (KidPortrait.Parts): the back of
    /// a شماغ or غترة, the head, the hair as the character shows it, the face, the front of the head wear or the طاقية, the
    /// عقال, cropped to a square round the head. So a tile shows what he would look like in it: his own haircut, the short
    /// cut under a طاقية (Looks.HairDrawn; the old drawn icon had the curls poking out under the cap), a fringe under a
    /// شماغ or غترة.
    ///
    /// رؤيا's bun, ponytail, braids and شيلة reach well past that square and were cut at its edges (the developer's phone,
    /// December 2026), so hers is a taller box (RoyaBox) with the whole of what she wears scaled to fit and centred in it.
    /// </summary>
    public sealed class KidHead : VisualElement
    {
        // the shared dress-up canvas (192 x 320 units, 768 x 1280 px) and the square round the head in it
        const float CanvasW = 192f, CanvasH = 320f, CropX = 12f, CropY = 10f, CropSize = 168f;
        /// <summary>The box her head fits in on a tile (his is the square of the size asked for).</summary>
        public const float RoyaW = 88f, RoyaH = 76f;
        const float RoyaScale = 0.38f;                             // as big as his head on a tile, when all of it fits

        // what each haircut and head piece covers of the canvas with her head (left, top, right, bottom; from the pictures)
        static readonly Dictionary<string, Rect> RoyaBounds = new Dictionary<string, Rect>
        {
            { "rhead_none", Rect.MinMaxRect(24, 53, 168, 170) },
            { "rhair_braids", Rect.MinMaxRect(24, 35, 175, 242) },
            { "rhair_ponytail", Rect.MinMaxRect(13, 33, 158, 187) },
            { "rhair_bun", Rect.MinMaxRect(34, 3, 158, 170) },
            { "rhair_long", Rect.MinMaxRect(25, 35, 172, 227) },
            { "rhair_side_braid", Rect.MinMaxRect(25, 35, 176, 254) },
            { "rhair_curly", Rect.MinMaxRect(20, 33, 174, 176) },
            { "rhead_band", Rect.MinMaxRect(34, 44, 154, 82) },
            { "rhead_flowers", Rect.MinMaxRect(41, 46, 79, 75) },
            { "rhead_garangao", Rect.MinMaxRect(16, 21, 181, 173) },
            { "rhead_shayla", Rect.MinMaxRect(18, 23, 176, 238) },
            { "rhead_shayla_white", Rect.MinMaxRect(18, 23, 176, 238) },
            { "rhead_bukhnaq", Rect.MinMaxRect(18, 23, 176, 268) },
        };

        static readonly int[] HeadLayers = { 3, 4, 5, 6, 8, 9, 10 };   // head wear back, head, hair, face, head wear front or cap, عقال, glasses

        public KidHead(string head, string hair, float size, string thobe = "thobe_white", string glasses = "glasses_none")
        {
            pickingMode = PickingMode.Ignore;
            float k = size / CropSize, x = CropX, y = CropY;
            if (Looks.IsRoya(thobe))
            {
                Rect r = RoyaFit(head, hair);
                k = Mathf.Min(RoyaScale, Mathf.Min(RoyaW / r.width, RoyaH / r.height));
                x = r.center.x - RoyaW / 2f / k;
                y = r.center.y - RoyaH / 2f / k;
                style.width = RoyaW;
                style.height = RoyaH;
            }
            else
            {
                style.width = size;
                style.height = size;
                style.overflow = Overflow.Hidden;                  // the شماغ's tails run on down his back
            }
            var parts = KidPortrait.Parts(thobe, head, glasses, hair);   // her جلابية: her layers (RoyaParts)
            foreach (int i in HeadLayers)
            {
                var s = parts[i] != null ? Sprites.Get("shop/parts/" + parts[i]) : null;
                if (s == null) continue;
                var v = new VisualElement { pickingMode = PickingMode.Ignore };
                v.style.position = Position.Absolute;
                v.style.left = -x * k;
                v.style.top = -y * k;
                v.style.width = CanvasW * k;
                v.style.height = CanvasH * k;
                v.style.backgroundImage = new StyleBackground(s);
                Add(v);
            }
        }

        /// <summary>All of her head in a look: the head piece and, where it shows, the hair.</summary>
        static Rect RoyaFit(string head, string hair)
        {
            Rect r = RoyaBounds["rhead_none"];
            if (head != null && RoyaBounds.TryGetValue(head, out var h)) r = Union(r, h);
            if (Looks.RoyaHairShows(head) && RoyaBounds.TryGetValue(hair ?? Looks.RoyaHair, out var c)) r = Union(r, c);
            return r;
        }

        static Rect Union(Rect a, Rect b) =>
            Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
    }
}
