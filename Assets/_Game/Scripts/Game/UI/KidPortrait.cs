using Alhaq.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Alhaq.Game.UI
{
    /// <summary>
    /// The dress-up kid in the UI: the concept's layers stacked on one canvas (same size, same feet pivot), so the
    /// map, the shop mirror and the result card all show the look the player picked. Width sets the size.
    /// </summary>
    public sealed class KidPortrait : VisualElement
    {
        // the shared dress-up canvas is 192 x 320 board units (768 x 1280 px at 4 px per unit)
        const float CanvasW = 192f, CanvasH = 320f;
        readonly VisualElement[] _layers = new VisualElement[12];
        readonly float _w;

        public KidPortrait(float width)
        {
            _w = width;
            pickingMode = PickingMode.Ignore;
            style.width = width;
            style.height = width * CanvasH / CanvasW;
            for (int i = 0; i < _layers.Length; i++)
            {
                var v = new VisualElement { pickingMode = PickingMode.Ignore };
                v.style.position = Position.Absolute;
                v.style.left = 0; v.style.top = 0; v.style.right = 0; v.style.bottom = 0;
                Add(v);
                _layers[i] = v;
            }
            // the back of a غترة or شماغ hangs down his back, so it is drawn behind the body (it used to lie over his
            // chest like a bib); the shadow stays under everything
            _layers[3].SendToBack();
            _layers[0].SendToBack();
        }

        /// <summary>The hour's light over the whole picture (white: as drawn).</summary>
        public void Tint(Color c) { foreach (var l in _layers) l.style.unityBackgroundImageTintColor = c; }

        public float Width => _w;
        public float Height => _w * CanvasH / CanvasW;

        public void Dress(Profile p, bool standing = true)
        {
            var w = p.Wearing();
            Dress(w.thobe, w.head, w.glasses, w.hair, standing);
        }

        /// <summary>
        /// standing (the default everywhere since 1.7.2: the fitting room, the map and the cards still showed him on one leg):
        /// the body standing on both feet (body_*_stand). The usual body is the football pose, its back leg bent up out of sight behind the
        /// thobe, which looked like a missing leg there (the developer's phone test of 1.6.1; the same fix as the play rig's
        /// bodies in 1.5, Tools/kid/legs15.py).
        /// </summary>
        public void Dress(string thobe, string head, string glasses, string hair, bool standing = true)
        {
            var parts = Parts(thobe, head, glasses, hair);
            if (standing && !Looks.IsRoya(thobe)) parts[1] += "_stand";      // she always stands on both feet
            for (int i = 0; i < parts.Length; i++) Set(i, parts[i]);
        }

        /// <summary>The thobe's colour as the art names it (white, sugar, grey, navy, brown, green).</summary>
        public static string Colour(string thobe) =>
            Looks.IsRoya(thobe) ? thobe.Substring("rdress_".Length) :
            thobe == "thobe_sukkari" ? "sugar" : thobe == "thobe_grey" ? "grey" : thobe == "thobe_navy" ? "navy" :
            thobe == "thobe_brown" ? "brown" : thobe == "thobe_green" ? "green" : "white";

        /// <summary>
        /// The shop/parts picture for each of the 12 layers of a look, back to front (null where the look has none):
        /// shadow, body, scarf, back of the head wear, head, hair, face, plaster, front of the head wear or cap, عقال,
        /// glasses, front arm. The loader's close-up (KidBust) stacks the same layers.
        /// </summary>
        public static string[] Parts(string thobe, string head, string glasses, string hair)
        {
            if (Looks.IsRoya(thobe)) return RoyaParts(thobe, head, glasses, hair);
            string colour = Colour(thobe);
            string wrap = head == "head_shmagh" || head == "head_shmagh_iqal" ? "shemagh" : head == "head_ghutra" || head == "head_ghutra_iqal" ? "ghutra" : null;
            string cut = Looks.HairDrawn(head, hair).Replace("hair_", "");
            string g = glasses == "glasses_round" ? "round" : glasses == "glasses_sun" ? "sun" : glasses == "glasses_color" ? "colour" : glasses == "glasses_stars" ? "stars" : null;
            return new[]
            {
                "shadow",
                "body_" + colour,
                null,                                              // (the teen's shoulder شماغ; the little kid ties his round his waist)
                wrap != null ? "headwear_" + wrap + "_back" : null,
                "head_base",
                wrap != null ? "hair_fringe" : "hair_" + cut,
                "face_default",
                null,                                              // (the teen's plaster)
                wrap != null ? "headwear_" + wrap + "_front" : head == "head_taqiya" ? "headwear_taqiyah" : null,
                head == "head_shmagh_iqal" || head == "head_ghutra_iqal" ? "headwear_agal" : null,
                g != null ? "glasses_" + g : null,
                "arm_front_" + colour,
            };
        }

        static string GlassesPart(string glasses) =>
            glasses == "glasses_round" ? "round" : glasses == "glasses_sun" ? "sun" : glasses == "glasses_color" ? "colour" : glasses == "glasses_stars" ? "stars" : null;

        /// <summary>
        /// رؤيا's layers (Tools/roya), in the same 12 slots as his: her hair's back (or a شيلة or بخنق's back) behind her
        /// body, her hair over her forehead and its braids, her face, the head piece over her hair, his glasses.
        /// </summary>
        public static string[] RoyaParts(string dress, string head, string glasses, string hair)
        {
            string colour = Colour(dress);
            string piece = head != null && head.StartsWith("rhead_") ? head.Substring("rhead_".Length) : "band";
            bool shows = Looks.RoyaHairShows(head);
            string cut = hair != null && hair.StartsWith("rhair_") ? hair.Substring("rhair_".Length) : "braids";
            string g = GlassesPart(glasses);
            return new[]
            {
                "shadow",
                "roya_body_" + colour,
                null,
                shows ? "roya_hair_" + cut + "_back" : "roya_head_" + piece + "_back",
                "head_base",
                shows ? "roya_hair_" + cut + "_front" : null,
                "roya_face_default",
                null,
                piece != "none" ? "roya_head_" + piece + "_front" : null,
                null,
                g != null ? "glasses_" + g : null,
                "roya_arm_front_" + colour,
            };
        }

        void Set(int i, string part)
        {
            var s = part != null ? Sprites.Get("shop/parts/" + part) : null;
            _layers[i].style.backgroundImage = s != null ? new StyleBackground(s) : new StyleBackground();
            _layers[i].style.display = s != null ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>Position so the feet (the canvas pivot) land on a point in the parent.</summary>
        public KidPortrait Feet(float x, float y)
        {
            float k = _w / CanvasW;
            style.position = Position.Absolute;
            style.left = x - CanvasW / 2f * k;
            style.top = y - (CanvasH - 19f) * k;          // pivot 76 px = 19 units above the canvas bottom
            return this;
        }
    }
}
