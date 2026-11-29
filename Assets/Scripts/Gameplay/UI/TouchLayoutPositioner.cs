using UnityEngine;

namespace EachOneCoin.Gameplay
{
    // Applies safe-area normalized positions to existing, statically configured UI elements.
    public static class TouchLayoutPositioner
    {
        public static bool Apply(RectTransform target, TouchLayoutEntry entry, Vector3 baseScale)
        {
            if (target == null || !entry.configured) return false;
            var canvas = target.GetComponentInParent<Canvas>();
            var parent = target.parent as RectTransform;
            if (canvas == null || parent == null) return false;
            target.localScale = baseScale * entry.scale;
            var root = canvas.rootCanvas;
            Camera camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            Rect safe = Screen.safeArea;
            Vector2 position = TouchLayoutSettings.ClampToSafeArea(entry.normalizedPosition, safe,
                new Vector2(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y)));
            Vector2 screen = new Vector2(safe.xMin + position.x * safe.width, safe.yMin + position.y * safe.height);
            if (!RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, screen, camera, out Vector3 world)) return false;
            target.position = world;
            return true;
        }
    }
}
