using UnityEngine;

namespace Alhaq.Game
{
    /// <summary>Flat boxes in board units, used to fill the screen around the 390 x 844 frame.</summary>
    public static class Backdrop
    {
        /// <summary>An axis-aligned box given in board units (x, y = top-left).</summary>
        public static SpriteRenderer Box(Transform parent, string name, float x, float y, float w, float h, Color c, int order)
        {
            var sr = Art.SpriteObj(name, parent, Art.Rect(), c, order);
            sr.transform.localPosition = BoardSpace.ToWorld(x + w / 2, y + h / 2, 0.5f);
            // the rect sprite is 8 x 8 board units
            sr.transform.localScale = new Vector3(w / 8f, h / 8f, 1);
            return sr;
        }

        /// <summary>A box that fades from one colour at the top to another at the bottom.</summary>
        public static SpriteRenderer GradientBox(Transform parent, string name, float x, float y, float w, float h, Color top, Color bottom, int order)
        {
            var sr = Art.SpriteObj(name, parent, Art.Gradient(top, bottom), Color.white, order);
            sr.transform.localPosition = BoardSpace.ToWorld(x + w / 2, y + h / 2, 0.5f);
            sr.transform.localScale = new Vector3(w / 8f, h / 8f, 1);
            return sr;
        }
    }
}
