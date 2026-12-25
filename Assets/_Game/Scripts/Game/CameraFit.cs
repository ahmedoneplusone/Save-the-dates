using UnityEngine;

namespace Alhaq.Game
{
    /// <summary>Keeps the whole 390 x 844 board on screen on any aspect ratio.</summary>
    /// <remarks>Lives in its own file: Unity serializes a MonoBehaviour in a scene through the script file named after it.</remarks>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFit : MonoBehaviour
    {
        const float BoardW = 390f * BoardSpace.Scale, BoardH = 844f * BoardSpace.Scale;
        Camera _cam;
        Vector3 _home;

        /// <summary>A brief push-in for big moments (the last block of a level): 1 = none, 1.06 = 6% closer.</summary>
        public static float Zoom = 1f;
        /// <summary>Where the push-in leans, in world units from the frame's centre.</summary>
        public static Vector2 Lean;

        void Awake() { _cam = GetComponent<Camera>(); _home = transform.position; Fit(); }
        void LateUpdate() { Fit(); }

        void Fit()
        {
            if (_cam == null) return;
            _cam.orthographic = true;
            float aspect = Mathf.Max(0.1f, _cam.aspect);
            float size = Mathf.Max(BoardH / 2f, BoardW / aspect / 2f);
            float zoomed = size / Mathf.Max(0.5f, Zoom);
            _cam.orthographicSize = zoomed;
            // lean only as far as the picture goes, so the push-in never shows past the frame's edge
            float maxX = Mathf.Max(0f, BoardW / 2f - zoomed * aspect), maxY = Mathf.Max(0f, BoardH / 2f - zoomed);
            transform.position = _home + new Vector3(Mathf.Clamp(Lean.x, -maxX, maxX), Mathf.Clamp(Lean.y, -maxY, maxY), 0);
        }
    }
}
