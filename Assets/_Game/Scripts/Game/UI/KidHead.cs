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
    /// </summary>
    public sealed class KidHead : VisualElement
    {
        // the shared dress-up canvas (192 x 320 units, 768 x 1280 px) and the square round the head in it
        const float CanvasW = 192f, CanvasH = 320f, CropX = 12f, CropY = 10f, CropSize = 168f;
        static readonly int[] HeadLayers = { 3, 4, 5, 6, 8, 9, 10 };   // head wear back, head, hair, face, head wear front or cap, عقال, glasses

        public KidHead(string head, string hair, float size, string thobe = "thobe_white", string glasses = "glasses_none")
        {
            pickingMode = PickingMode.Ignore;
            style.width = size;
            style.height = size;
            style.overflow = Overflow.Hidden;                      // the شماغ's tails run on down his back
            float k = size / CropSize;
            var parts = KidPortrait.Parts(thobe, head, glasses, hair);   // her جلابية: her layers (RoyaParts)
            foreach (int i in HeadLayers)
            {
                var s = parts[i] != null ? Sprites.Get("shop/parts/" + parts[i]) : null;
                if (s == null) continue;
                var v = new VisualElement { pickingMode = PickingMode.Ignore };
                v.style.position = Position.Absolute;
                v.style.left = -CropX * k;
                v.style.top = -CropY * k;
                v.style.width = CanvasW * k;
                v.style.height = CanvasH * k;
                v.style.backgroundImage = new StyleBackground(s);
                Add(v);
            }
        }
    }
}
