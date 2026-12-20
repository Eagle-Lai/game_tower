using System.Collections.Generic;
using UnityEngine;

namespace FTProject
{
    public sealed partial class BattleStage
    {
        public static readonly Color Cyan = new Color32(53,224,255,255);
        public static readonly Color Gold = new Color32(255,201,77,255);
        public static readonly Color Danger = new Color32(255,77,94,255);
        public static readonly Color Ice = new Color32(125,232,255,255);
        static readonly Color Green = new Color32(81,239,161,255);
        public static readonly Color Orange = new Color32(255,122,41,255);
        static readonly Color Inset = new Color32(15,23,37,255);

        CellData _highlight;
        CellHighlight _state;
        float _radius, _inner;
        internal bool RangeVisible => _radius > 0f;
        Vector2 _rangePosition;

        public void Build(BoardView board, LevelMapConfig map)
        {
            var center = BoardGeometry.BoardCenter(map.Rows, map.Cols, Cell, board.Origin);
            _garden.Build(map, Cell, center, BattleProjection.Pitch);
        }

#if UNITY_EDITOR
        public static System.Action DrawPreviewDeck(Transform root, LevelMapConfig map, float cell,
            Material overlay, System.Func<string, System.Type, Object> loadAsset)
        {
            var garden = new BattleGarden();
            try
            {
                garden.Prepare(root, overlay, loadAsset);
                garden.Build(map, cell, Vector2.zero, BattleProjection.Pitch);
                return garden.Dispose;
            }
            catch
            {
                garden.Dispose();
                throw;
            }
        }
#endif

        internal void BuildMode(int rows, int cols, string[] tiles, int entry, int exit, int air)
        {
            // 远征和守城由各自战斗时钟驱动同一套场景绘制。
            _modeCols = cols;
            _modeOrigin = BoardGeometry.Origin(rows, cols, Cell);
            enabled = false;
            char Tile(int r, int c)
            {
                int index = r * cols + c;
                return index == entry ? 'S' : index == exit ? 'E' : tiles != null && tiles[r][c] == '#' ? '#' : '.';
            }
            _garden.Build(rows, cols, Tile, air, Cell, Vector2.zero, BattleProjection.Pitch, tiles == null);
        }

        internal void SetBoardView(bool placing) => _garden.SetView(BattleProjection.Pitch, placing);

        private bool _gridVisible;
        bool[] _blockedCells;

        // One mesh for the board. Build only on entry, never on pointer movement.
        internal void ShowBuildGrid(bool visible)
        {
            var board = BoardView.Instance;
            if (!board || !board.IsBuilt) return;
            ShowBuildGrid(visible, board.Rows, board.Cols, board.Origin, board);
        }

        internal void ShowBuildGrid(bool visible, int rows, int cols, Vector2 corner, BoardView board = null, bool[] blocked = null)
        {
            if (_disposed || _gridVisible == visible && (!visible || _blockedCells == blocked)) return;
            _blockedCells = blocked;
            _gridVisible = visible;
            _grid.Clear();
            if (visible)
            {
                var origin = BattleProjection.ToWorld(corner, .022f * Cell);
                var across = Vector3.right * (cols * Cell);
                var down = Vector3.back * (rows * Cell);
                var ink = new Color32(15,58,59,155);
                var light = new Color32(239,255,224,190);
                void Edge(Vector3 a, Vector3 b)
                {
                    _grid.Stripe(a,b,.038f*Cell,ink);
                    _grid.Stripe(a,b,.016f*Cell,light);
                }
                for (int row = 0; row <= rows; row++)
                {
                    var a = origin + Vector3.back * (row * Cell);
                    Edge(a, a + across);
                }
                for (int col = 0; col <= cols; col++)
                {
                    var a = origin + Vector3.right * (col * Cell);
                    Edge(a, a + down);
                }
                for (int row = 0; row < rows; row++)
                for (int col = 0; col < cols; col++)
                {
                    var cell = board ? board.GetCell(row, col) : null;
                    int index = row * cols + col;
                    if (cell != null ? cell.IsBuildable && !cell.HasTower :
                        blocked == null || !blocked[index]) continue;
                    var position = cell != null ? cell.Center : CenterOf(index);
                    _grid.Rect(BattleProjection.ToWorld(position,.021f*Cell),
                        .96f*Cell,.96f*Cell,new Color32(163,49,40,76));
                }
            }
            _grid.Flush();
            if (board) Route(AStarManager.Instance?.CurrentPathWorld, false);
        }

        public int Route(Vector3[] path, bool preview) => DrawRoute(path, preview);

        // Both modes supply world XY. Lane separation belongs only to the meshes.
        IReadOnlyList<Vector3> _liveRoute, _plannedRoute;
        readonly HashSet<(Vector2, Vector2)> _otherEdges = new HashSet<(Vector2, Vector2)>();

        int DrawRoute(IReadOnlyList<Vector3> path, bool preview)
        {
            if (path == null || path.Count < 2) path = null;
            if (preview && path == null && _plannedRoute == null) return 0;
            if (preview) _plannedRoute = path;
            else _liveRoute = path;

            // Keep the gold lane on the side that the detour takes at the fork.
            float side = 1;
            if (_liveRoute != null && _plannedRoute != null)
            {
                int n = Mathf.Min(_liveRoute.Count, _plannedRoute.Count);
                for (int i = 1; i < n; ++i)
                {
                    Vector2 delta = _plannedRoute[i] - _liveRoute[i];
                    if (delta.sqrMagnitude < .0001f) continue;
                    Vector2 incoming = i > 1 ? _liveRoute[i-1] - _liveRoute[i-2] : _liveRoute[i] - _liveRoute[0];
                    side = Mathf.Sign(incoming.y * delta.x - incoming.x * delta.y);
                    break;
                }
            }
            int live = PaintRoute(_liveRoute, _plannedRoute, false, -side);
            int planned = PaintRoute(_plannedRoute, _liveRoute, true, side);
            return preview ? planned : live;
        }

        int PaintRoute(IReadOnlyList<Vector3> route, IReadOnlyList<Vector3> other, bool preview, float side)
        {
            var mesh = preview ? _preview : _path;
            mesh.Clear();
            if (route == null || route.Count < 2)
            {
                mesh.Flush();
                return 0;
            }
            _otherEdges.Clear();
            for (int i = 1; other != null && i < other.Count; ++i)
                _otherEdges.Add((other[i-1], other[i]));

            var rim = preview ? Gold : Cyan;
            Color core = preview ? new Color32(131,61,5,255) : new Color32(0,82,111,255);
            Color arrow = preview ? new Color32(255,230,122,255) : new Color32(131,248,255,255);
            float height = (preview ? .081f : .065f) * Cell;
            var up = Vector3.up * (.004f * Cell);
            Vector3 last = default, axis = default;
            float radius = 0;

            // A cross-section is shared by adjacent quads, including around bends.
            void Join(Vector3 point, Vector3 normal, float width)
            {
                void Band(float scale, Vector3 lift, Color color)
                {
                    var start = axis * (radius * scale);
                    var end = normal * (width * scale);
                    mesh.Quad(last + lift - start, last + lift + start, point + lift + end, point + lift - end, color);
                }
                Band(1, Vector3.zero, Inset);
                Band(.84f, up, rim);
                Band(.59f, up * 2, core);
                last = point;
                axis = normal;
                radius = width;
            }

            int count = 0;
            Vector3 prevOffset = default, endPoint = default;
            for (int i = 1; i < route.Count; ++i)
            {
                Vector2 a = route[i-1], b = route[i];
                if (a == b) continue;
                var forward = BattleProjection.ToWorld((b - a).normalized);
                var right = Vector3.Cross(Vector3.up, forward);
                bool reverse = _otherEdges.Contains((b,a));
                bool shared = reverse || _otherEdges.Contains((a,b));
                // Follow the live direction even if the same edge is traversed in reverse.
                var offset = shared ? right * ((preview && reverse ? -side : side) * .183f * Cell) : Vector3.zero;
                float halfWidth = (shared ? .173f : _gridVisible || preview ? .265f : .21f) * Cell;
                var start = BattleProjection.ToWorld(a, height);
                endPoint = BattleProjection.ToWorld(b, height);
                var mid = (start + endPoint) * .5f + offset;
                if (count == 0)
                {
                    last = start + offset;
                    axis = right;
                    radius = halfWidth;
                    if (!preview) RouteSeal(mesh, start, forward, Cyan, true);
                }
                else if (axis != right)
                {
                    // Round the corner within this tile, preserving the tangent on each edge.
                    var from = last;
                    var control = start + prevOffset + offset;
                    var before = axis;
                    float oldWidth = radius;
                    for (int k = 1; k < 6; k++)
                    {
                        float t = k / 6f;
                        var p = Vector3.Lerp(Vector3.Lerp(from, control, t), Vector3.Lerp(control, mid, t), t);
                        Join(p, Vector3.Lerp(before, right, t).normalized, Mathf.Lerp(oldWidth, halfWidth, t));
                    }
                }
                Join(mid, right, halfWidth);
                prevOffset = offset;

                // Leave room for the seals on the first and last tiles.
                var center = mid + up * 3;
                bool nearGate = i == 1 || i == route.Count - 1;
                if (nearGate && route.Count > 2) center += forward * (i == 1 ? .14f : -.14f) * Cell;
                float size = Mathf.Min((preview && nearGate ? .145f : .18f) * Cell, halfWidth * .71f);
                if (preview)
                {
                    RouteChevron(mesh, center - forward * (.103f * Cell), forward, size, arrow);
                    RouteChevron(mesh, center + forward * (.103f * Cell), forward, size, arrow);
                }
                else RouteChevron(mesh, center, forward, size, arrow);
                ++count;
            }
            if (count > 0)
            {
                Join(endPoint + prevOffset, axis, radius);
                if (!preview) RouteSeal(mesh, endPoint, Vector3.zero, Orange, false);
            }
            mesh.Flush();
            return count;
        }

        static void RouteChevron(BattleMesh mesh, Vector3 center, Vector3 forward, float size, Color color)
        {
            var side = Vector3.Cross(Vector3.up, forward) * size;
            var tip = center + forward * (.77f * size);
            var back = tip - forward * (.68f * size);
            var tail = center - forward * (.12f * size);
            var inner = tail - forward * (.68f * size);
            mesh.Quad(tip, tail + side, inner + side, back, color);
            mesh.Quad(tip, back, inner - side, tail - side, color);
        }

        void RouteSeal(BattleMesh mesh, Vector3 center, Vector3 forward, Color color, bool entry)
        {
            center.y = .096f * Cell;
            mesh.Ring(center, .448f * Cell, .105f * Cell, Inset, 2);
            center.y += .004f * Cell;
            mesh.Ring(center, .418f * Cell, .052f * Cell, color, 2);
            if (entry) RouteChevron(mesh, center, forward, .195f * Cell, color);
            else mesh.Ring(center, .218f * Cell, .055f * Cell, color, 2);
        }

        public void Highlight(CellData data, CellHighlight state)
        {
            if (state == CellHighlight.None && _highlight != data) return;
            _state = state;
            _highlight = state == CellHighlight.None ? null : data;
            DrawSelection();
        }

        public void Range(Vector2 position, float radius, float inner = 0)
        {
            if (_radius == radius && position == _rangePosition && inner == _inner) return;
            _inner = inner;
            _radius = radius;
            _rangePosition = position;
            DrawSelection();
        }

        void DrawSelection()
        {
            _selection.Clear();
            bool invalid = _state == CellHighlight.Blocked;
            var color = invalid ? Danger : _state == CellHighlight.Selected ? Gold : Green;
            if (_radius > 0)
            {
                var center = BattleProjection.ToWorld(_rangePosition, .061f * Cell);
                var edge = invalid ? Danger : (Color)new Color32(104, 255, 195, 255);
                var wash = invalid ? new Color32(235, 62, 66, 42) : new Color32(21, 204, 148, 72);
                // The wash sits under the road. Keep the actual range boundaries legible across it.
                _selection.Disc(center, _radius, wash);
                center.y = .104f * Cell;
                if (_inner > 0) _selection.Ring(center, _inner, .05f * Cell, Orange, 2, true);
                _selection.Ring(center, _radius, .044f * Cell, edge, 1, invalid);
                _selection.Ring(center, _radius - .044f * Cell, .017f * Cell,
                    invalid ? Danger : (Color)new Color32(5, 126, 104, 158), 1, invalid);
            }
            if (_highlight != null)
            {
                var c = BattleProjection.ToWorld(_highlight.Center, (invalid ? .36f : .075f) * Cell);
                if (_state != CellHighlight.Selected)
                    _selection.Rect(BattleProjection.ToWorld(_highlight.Center,.058f*Cell),
                        .92f*Cell,.92f*Cell,invalid ? new Color32(255,63,55,114) : new Color32(38,249,155,96));
                var x = Vector3.right * Cell; var z = Vector3.forward * Cell;
                for (int i = -1; i <= 1; i+=2)
                for (int j = -1; j <= 1; j+=2)
                {
                    var p = c + .43f * (i * x + j * z);
                    _selection.Stripe(p, p - x * (.21f * i), .052f * Cell, color);
                    _selection.Stripe(p, p - z * (.21f * j), .052f * Cell, color);
                }
                if (_state != CellHighlight.Selected)
                {
                    c += Vector3.up * Cell * .42f;
                    var a = (invalid ? x + z : x) * .17f;
                    var b = (invalid ? x - z : z) * .17f;
                    _selection.Stripe(c - a, c + a, .055f * Cell, color);
                    _selection.Stripe(c - b, c + b, .055f * Cell, color);
                }
            }
            _selection.Flush();
        }
    }
}
