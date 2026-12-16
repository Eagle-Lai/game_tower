using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    // Fits the inner enamel of Songfeng's sliced meter. Its original gold border,
    // drop shadow and label remain intact, including when cards are reused.
    [DisallowMultipleComponent]
    internal sealed class TowerGradeInlay : MaskableGraphic
    {
        private int _level;

        internal static void Apply(Transform plate, int level)
        {
            if (!plate) return;
            var fill = plate.GetComponentInChildren<TowerGradeInlay>(true);
            if (level <= 1)
            {
                if (fill) fill.gameObject.SetActive(false);
                return;
            }
            if (!fill)
            {
                var go = new GameObject("GradeInlay", typeof(RectTransform), typeof(CanvasRenderer));
                go.layer = plate.gameObject.layer;
                var rect = (RectTransform)go.transform;
                rect.SetParent(plate, false);
                rect.anchorMin = new Vector2(.06f,.222f);
                rect.anchorMax = new Vector2(.94f,.782f);
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                fill = go.AddComponent<TowerGradeInlay>();
                fill.raycastTarget = false;
            }
            fill.gameObject.SetActive(true);
            if (fill._level == level) return;
            fill._level = level;
            fill.SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var bounds = rectTransform.rect;
            float radius = Mathf.Min(bounds.width, bounds.height) * .5f;
            if (radius <= 0) return;
            var theme = TowerGradePalette.For(_level);
            var lower = Color.Lerp(theme.Inset, theme.Lacquer, .27f);
            var upper = Color.Lerp(theme.Lacquer, theme.Body, .20f);
            var center = bounds.center;
            vh.AddVert(center, theme.Lacquer, Vector2.zero);
            const int steps = 12;
            for (int side = 0; side < 2; ++side)
            {
                float x = side == 0 ? bounds.xMax-radius : bounds.xMin+radius;
                for (int i=0; i<=steps; ++i)
                {
                    float angle = (side + (float)i/steps - .5f) * Mathf.PI;
                    float y = Mathf.Sin(angle);
                    var point = new Vector2(x + radius*Mathf.Cos(angle), center.y + radius*y);
                    vh.AddVert(point, Color.Lerp(lower,upper,y*.5f+.5f), Vector2.zero);
                }
            }
            int count = vh.currentVertCount - 1;
            for (int i=1; i<=count; ++i) vh.AddTriangle(0, i%count + 1, i);
        }
    }
}
