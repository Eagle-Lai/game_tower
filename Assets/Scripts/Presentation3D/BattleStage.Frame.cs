using System.Collections.Generic;
using UnityEngine;

namespace FTProject
{
    public sealed partial class BattleStage
    {
        public Transform Root => transform;
        BattleMesh _marks;
        BattleMesh Marks => _marks ??= new BattleMesh(transform, "Mode overlays", _garden.OverlayMaterial, true);

        float _frameDelta;
        public void BeginFrame(float delta)
        {
            _frameDelta = delta;
            _garden.ActorShadows.Clear();
            _bars.Clear();
            _fx.Clear();
            _marks?.Clear();
            BeginEffects(delta);
        }

        public void EndFrame()
        {
            DrawFeedback(_frameDelta);
            _garden.ActorShadows.Flush();
            _bars.Flush();
            _fx.Flush();
            _particles?.Flush();
            _marks?.Flush();
        }

        public void Shadow(Vector3 position, float width, float depth, float opacity) =>
            _garden.ActorShadows.Shadow(position, width, depth, opacity);

        public void Bar(Vector3 anchor, float width, float height, float fill, Color color, float shield = 0)
        {
            var left = anchor - _right * (width * .5f);
            var length = _right * width;
            var up = _up * height;
            void Strip(Vector3 start, float amount, Color tint)
            {
                var end = start + length * Mathf.Clamp01(amount);
                _bars.Quad(start, start + up, end + up, end, tint);
            }
            Strip(left, 1f, Inset);
            left += _eye * (.012f * Cell);
            Strip(left, fill, color);
            if (shield > 0) Strip(left + up * 1.4f, shield, Ice);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color) =>
            Marks.Quad(a, b, c, d, color);

        public void Circle(Vector3 center, float radius, Color color, bool dashed) =>
            Marks.Ring(center, radius, .045f * Cell, color, 1, dashed);

        // 连续格坐标沿用棋盘的左上角原点，行向下、列向右。
        int _modeCols;
        Vector2 _modeOrigin;
        public Vector3 World(float row, float col, float height) =>
            BattleProjection.ToWorld(BoardGeometry.CellCenter(row, col, Cell, _modeOrigin), height);

        Vector2 CenterOf(int index) =>
            BoardGeometry.CellCenter(index / _modeCols, index % _modeCols, Cell, _modeOrigin);

        readonly List<Vector3> _routePoints = new List<Vector3>();
        bool _routePreview, _routeGrid;
        public void GroundRoute(IReadOnlyList<int> cells, bool preview)
        {
            int count = cells?.Count ?? 0;
            bool changed = preview != _routePreview || _routeGrid != _gridVisible || count != _routePoints.Count;
            if (!changed)
            {
                for (int i = 0; i < count; ++i)
                    if ((Vector2)_routePoints[i] != CenterOf(cells[i])) { changed = true; break; }
            }
            if (!changed) return;
            if (_routePreview != preview) DrawRoute(null, _routePreview);
            _routePreview = preview;
            _routeGrid = _gridVisible;
            _routePoints.Clear();
            for (int i = 0; i < count; ++i) _routePoints.Add(CenterOf(cells[i]));
            DrawRoute(_routePoints, preview);
        }

        readonly CellData _modeFocus = new CellData();
        public void Focus(int cell, bool occupied, bool valid, float outer, float inner)
        {
            var position = cell >= 0 ? CenterOf(cell) : Vector2.zero;
            var state = cell < 0 ? CellHighlight.None : occupied ? CellHighlight.Selected :
                valid ? CellHighlight.Buildable : CellHighlight.Blocked;
            if (_state == state && _rangePosition == position && _radius == outer && _inner == inner) return;
            _state = state;
            _highlight = cell >= 0 ? _modeFocus : null;
            _modeFocus.Center = _rangePosition = position;
            _radius = outer;
            _inner = inner;
            DrawSelection();
        }
    }
}
