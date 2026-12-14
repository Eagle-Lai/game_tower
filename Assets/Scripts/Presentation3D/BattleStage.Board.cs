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
        static readonly Color Orange = new Color32(255,122,41,255);
        static readonly Color Inset = new Color32(15,23,37,255);

        CellData _highlight;
        CellHighlight _state;
        float _radius;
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

        public int Route(Vector3[] path, bool preview)
        {
            BattleMesh mesh = preview ? _preview : _path;
            mesh.Clear();
            int count = 0;
            for (int i = 1; path != null && i < path.Length; ++i)
            {
                Vector2 a = path[i-1], b = path[i];
                var forward = BattleProjection.ToWorld((b - a).normalized) * Cell;
                if (forward.sqrMagnitude < .000001f) continue;
                var right = Vector3.Cross(Vector3.up, forward);
                var center = BattleProjection.ToWorld((a + b) * .5f, (preview ? .053f : .032f) * Cell);
                var color = preview ? Gold : (Color)new Color32(121,189,216,255);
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

        public void Range(Vector2 position, float radius)
        {
            if (_radius == radius && position == _rangePosition) return;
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
                _selection.Ring(center, _radius, .044f * Cell, edge, 1, invalid);
                _selection.Ring(center, _radius - .044f * Cell, .017f * Cell,
                    invalid ? Danger : (Color)new Color32(5, 126, 104, 158), 1, invalid);
            }
            if (_highlight != null)
            {
                var c = BattleProjection.ToWorld(_highlight.Center, (invalid ? .36f : .075f) * Cell);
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
