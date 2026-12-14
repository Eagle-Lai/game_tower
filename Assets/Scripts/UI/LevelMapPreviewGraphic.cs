using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FTProject
{
    /// <summary>Read-only presentation of the current formal map, never conceptual key art.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LevelMapPreviewGraphic : MaskableGraphic
    {
        private LevelMapConfig _map;
        private readonly HashSet<int> _route = new HashSet<int>();
        private string _heldKey;
        public Sprite Preview { get; private set; }
        [SerializeField] private float cornerRadius;
        public float CornerRadius { get => cornerRadius; set { cornerRadius = value; SetVerticesDirty(); } }
#if UNITY_EDITOR
        public void BindEditorPreview(Sprite sprite)
        {
            ClearPreview();
            Preview = sprite;
            _map = null;
            SetAllDirty();
        }
#endif
        public override Texture mainTexture => Preview ? Preview.texture : base.mainTexture;

        protected override void OnDisable()
        {
            ClearPreview();
            base.OnDisable();
        }

        private void ClearPreview()
        {
            Preview = null;
            SelectLevelItemView.Release(ref _heldKey);
            SetMaterialDirty();
        }

        public void Bind(int levelId)
        {
            if (Preview && _heldKey == LevelPreviewCatalog.LogicalName(levelId)) return;
            ClearPreview();
            if (Application.isPlaying)
                Preview = SelectLevelItemView.Acquire(levelId, out _heldKey);
            if (!Preview)
            {
                Bind(Configs.GetLevelMapOfLevel(levelId));
                return;
            }
            _map = null;
            raycastTarget = false;
            SetAllDirty();
        }
        public void Bind(LevelMapConfig map)
        {
            ClearPreview();
            _map = map;
            _route.Clear();
            if (_map != null && _map.Rows > 0 && _map.Cols > 0)
            {
                int start = -1, end = -1;
                for (int r = 0; r < _map.Rows; r++)
                    for (int c = 0; c < _map.Cols; c++)
                    {
                        char cell = _map.GetCell(r, c);
                        if (cell == 'S') start = r * _map.Cols + c;
                        if (cell == 'E') end = r * _map.Cols + c;
                    }
                var parent = new Dictionary<int, int>();
                var queue = new Queue<int>();
                if (start >= 0 && end >= 0) { queue.Enqueue(start); parent[start] = -1; }
                int[] dr = { -1, 1, 0, 0 }, dc = { 0, 0, -1, 1 };
                while (queue.Count > 0 && !parent.ContainsKey(end))
                {
                    int current = queue.Dequeue(), r = current / _map.Cols, c = current % _map.Cols;
                    for (int d = 0; d < 4; d++)
                    {
                        int nr = r + dr[d], nc = c + dc[d], next = nr * _map.Cols + nc;
                        if (nr < 0 || nr >= _map.Rows || nc < 0 || nc >= _map.Cols || parent.ContainsKey(next)) continue;
                        char cell = _map.GetCell(nr, nc);
                        if (!BoardGeometry.IsWalkable(BoardGeometry.ParseCell(cell))) continue;
                        parent[next] = current; queue.Enqueue(next);
                    }
                }
                if (end >= 0 && parent.ContainsKey(end))
                    for (int at = end; at >= 0; at = parent[at]) _route.Add(at);
            }
            raycastTarget = false; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Preview)
            {
                var rect = GetPixelAdjustedRect();
                var pixels = Preview.rect;
                float scale = Mathf.Min(rect.width / pixels.width, rect.height / pixels.height);
                Vector2 half = pixels.size * (.5f * scale);
                Vector2 a = rect.center - half, b = rect.center + half;
                Vector4 uv = UnityEngine.Sprites.DataUtility.GetOuterUV(Preview);
                float radius = Mathf.Clamp(cornerRadius,0,Mathf.Min(half.x,half.y));
                if (radius > 0)
                {
                    const int steps = 8;
                    vh.AddVert(rect.center, Color.white, new Vector2((uv.x+uv.z)*.5f,(uv.y+uv.w)*.5f));
                    for (int i=0;i<4;i++)
                    {
                        Vector2 corner = new Vector2(i < 2 ? a.x+radius : b.x-radius, i==0||i==3 ? a.y+radius : b.y-radius);
                        for (int j=0;j<=steps;j++)
                        {
                            float angle = (3 - i - (float)j/steps) * Mathf.PI*.5f;
                            Vector2 v = corner + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                            Vector2 tex = new Vector2(Mathf.Lerp(uv.x,uv.z,(v.x-a.x)/(b.x-a.x)),
                                Mathf.Lerp(uv.y,uv.w,(v.y-a.y)/(b.y-a.y)));
                            vh.AddVert(v,Color.white,tex);
                            int index=vh.currentVertCount-1;
                            if(index>1)vh.AddTriangle(0,index-1,index);
                        }
                    }
                    vh.AddTriangle(0,vh.currentVertCount-1,1);
                    return;
                }
                vh.AddVert(a, Color.white, new Vector2(uv.x, uv.y));
                vh.AddVert(new Vector2(a.x, b.y), Color.white, new Vector2(uv.x, uv.w));
                vh.AddVert(b, Color.white, new Vector2(uv.z, uv.w));
                vh.AddVert(new Vector2(b.x, a.y), Color.white, new Vector2(uv.z, uv.y));
                vh.AddTriangle(0, 1, 2);
                vh.AddTriangle(0, 2, 3);
                return;
            }
            if (_map == null || _map.Rows <= 0 || _map.Cols <= 0) return;
            Rect bounds = GetPixelAdjustedRect();
            float unit = Mathf.Min(bounds.width / _map.Cols, bounds.height / _map.Rows);
            Vector2 origin = bounds.center + new Vector2(-_map.Cols * unit, -_map.Rows * unit) * .5f;
            for (int r = 0; r < _map.Rows; r++)
                for (int c = 0; c < _map.Cols; c++)
                {
                    char cell = _map.GetCell(r, c);
                    if (cell == 'X') continue;
                    Color tint = cell == 'S' ? new Color(.12f,.64f,.47f) : cell == 'E' ? new Color(1f,.3f,.37f)
                        : cell == '#' ? new Color(.21f,.31f,.22f) : new Color(.44f,.56f,.29f);
                    float x = origin.x + c * unit, y = origin.y + (_map.Rows - r - 1) * unit;
                    Quad(vh, new Rect(x + 1, y + 1, unit - 2, unit - 2), tint);
                    if (_route.Contains(r * _map.Cols + c))
                        Quad(vh, new Rect(x + unit * .4f, y + unit * .4f, unit * .2f, unit * .2f), new Color(1f,.86f,.45f));
                }
        }
        private static void Quad(VertexHelper vh, Rect r, Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin,r.yMin),color,Vector2.zero);
            vh.AddVert(new Vector3(r.xMin,r.yMax),color,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,r.yMax),color,Vector2.zero);
            vh.AddVert(new Vector3(r.xMax,r.yMin),color,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
        }
    }
}
