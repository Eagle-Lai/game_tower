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

        // One mesh for the board. Build only on entry, never on pointer movement.
        internal void ShowBuildGrid(bool visible)
        {
            var board = BoardView.Instance;
            if (!board || !board.IsBuilt) return;
            ShowBuildGrid(visible, board.Rows, board.Cols, board.Origin, board);
        }

        internal void ShowBuildGrid(bool visible, int rows, int cols, Vector2 corner, BoardView board = null)
        {
            if (_gridVisible == visible || _disposed) return;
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
                for (int row = 0; board && row < rows; row++)
                for (int col = 0; col < cols; col++)
                {
                    var cell = board.GetCell(row,col);
                    if (cell.IsBuildable && !cell.HasTower) continue;
                    _grid.Rect(BattleProjection.ToWorld(cell.Center,.021f*Cell),
                        .96f*Cell,.96f*Cell,new Color32(163,49,40,76));
                }
            }
            _grid.Flush();
            if (board) Route(AStarManager.Instance?.CurrentPathWorld, false);
        }

        public int Route(Vector3[] path, bool preview) => DrawRoute(path, preview);

        int DrawRoute(System.Collections.Generic.IReadOnlyList<Vector3> path, bool preview)
        {
            BattleMesh mesh = preview ? _preview : _path;
            mesh.Clear();
            int count = 0;
            for (int i = 1; path != null && i < path.Count; ++i)
            {
                Vector2 a = path[i-1], b = path[i];
                var forward = BattleProjection.ToWorld((b - a).normalized) * Cell;
                if (forward.sqrMagnitude < .000001f) continue;
                var right = Vector3.Cross(Vector3.up, forward);
                var center = BattleProjection.ToWorld((a + b) * .5f, (preview ? .053f : .032f) * Cell);
                var color = preview ? Gold : _gridVisible ? Cyan : (Color)new Color32(121,189,216,255);
                if (_gridVisible && !preview)
                {
                    var start = center - forward * .5f;
                    var end = center + forward * .5f;
                    mesh.Stripe(start, end, .145f*Cell, Inset);
                    mesh.Stripe(start + Vector3.up*(.004f*Cell), end + Vector3.up*(.004f*Cell), .075f*Cell, Cyan);
                    center += Vector3.up * (.009f*Cell);
                }
                for (int j = 0; j <= (preview ? 1 : 0); ++j)
                {
                    var tip = center + forward * (.12f - j * .20f);
                    for (int k = -1; k <= 1; k += 2)
                        mesh.Stripe(tip, tip - forward * .15f + right * (k * .115f), .052f * Cell, color);
                }
                count++;
            }
            mesh.Flush();
            return count;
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
                _selection.Disc(center, _radius, wash);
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
