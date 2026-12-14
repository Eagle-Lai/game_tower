using UnityEngine;

namespace FTProject
{
    /// <summary>Shared by Boot and the loaded UI. Crop a painting to the screen without stretching it.</summary>
    public static class CanvasArtwork
    {
        public static Rect Cover(Rect screen, Vector2 size, Vector2 anchor)
        {
            if (size.x <= 0 || size.y <= 0 || screen.width <= 0 || screen.height <= 0) return screen;
            var fitted = size * Mathf.Max(screen.width / size.x, screen.height / size.y);
            return new Rect(screen.min - Vector2.Scale(fitted - screen.size, anchor), fitted);
        }

        // Background anchors stretch with their safe-area parent. The artwork extends to the root canvas.
        public static void Fit(RectTransform background, Sprite image, Vector2 anchor)
        {
            var parent = background.parent as RectTransform;
            var canvas = background.GetComponentInParent<Canvas>();
            if (!parent || !canvas) return;
            var screen = (RectTransform)canvas.rootCanvas.transform;
            Vector2 min = parent.InverseTransformPoint(screen.TransformPoint(screen.rect.min));
            Vector2 max = parent.InverseTransformPoint(screen.TransformPoint(screen.rect.max));
            var bounds = Cover(new Rect(min, max - min), image ? image.rect.size : Vector2.zero, anchor);
            var offsetMin = bounds.min - parent.rect.min;
            var offsetMax = bounds.max - parent.rect.max;
            if ((background.offsetMin - offsetMin).sqrMagnitude > .001f) background.offsetMin = offsetMin;
            if ((background.offsetMax - offsetMax).sqrMagnitude > .001f) background.offsetMax = offsetMax;
        }

        public static readonly Vector2 LoadingAnchor = new Vector2(.43f, .18f);
    }
}
