using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SimpleJSON;
using UnityEditor;
using UnityEngine;

namespace FTProject.EditorTools
{
    /// <summary>从分关工作簿读取地图。写入时只改棋盘和备注，并重新导出整个地图表。</summary>
    public class LevelMapEditorWindow : EditorWindow
    {
        private const int MaxCols = 26;
        private const int MaxRows = 14;
        private const float CellPx = 34f;

        private const string ExportRelPath = "Library/LevelMapEditor/levelmap_export.json";
        private const string LocalJsonRelPath = "Assets/ConfigJson/tblevelmap.json";
        private static string Root => Directory.GetParent(Application.dataPath).FullName;
        private string _loadedMap;

        /// <summary>可绘制的字符与含义（顺序即工具栏顺序）</summary>
        private static readonly char[] Palette = { '.', '#', 'X', 'P', 'S', 'E' };
        private static readonly string[] PaletteTip =
        {
            "空地（可建造、可通行）", "障碍（不可通行、不可建造）", "空洞（同障碍，语义上表示坑）",
            "装饰地砖（可通行、不可建造）", "起点（每张图必须恰好一个）", "终点（每张图必须恰好一个）"
        };

        private int _levelId = 1;
        private int _cols = 16;
        private int _rows = 9;
        private char[,] _cells;
        private char _brush = '.';
        private string _status = "";
        private bool _statusIsError;
        private string _desc = "";
        private Vector2 _scroll;
        private Vector2 _statusScroll;

        /// <summary>逐步执行日志（用 ASCII 标记，避免 HelpBox 字体缺字形变豆腐块）</summary>
        private readonly List<string> _log = new List<string>();
        private bool _logHasError;

        private void OnEnable()
        {
            LoadLevel(_levelId);
        }

        [MenuItem("Tools/塔防/地图编辑器（可视化刷格子）", false, 20)]
        public static void Open()
        {
            LevelMapEditorWindow w = GetWindow<LevelMapEditorWindow>("关卡地图编辑器");
            w.minSize = new Vector2(760f, 560f);
        }

        private void OnGUI()
        {
            EnsureCells();
            DrawToolbar();
            EditorGUILayout.Space();
            DrawGrid();
            EditorGUILayout.Space();
            DrawActions();
            EditorGUILayout.Space();
            DrawStatus();
        }

        // ------------------------------------------------------------------
        // 工具栏
        // ------------------------------------------------------------------

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            GUILayout.Label("关卡", EditorStyles.label, GUILayout.Width(34f));
            int newLevel = EditorGUILayout.IntField(_levelId, GUILayout.Width(40f));
            if (newLevel != _levelId && newLevel >= 1)
            {
                _levelId = newLevel;
                LoadLevel(_levelId);
            }

            GUILayout.Label("列", EditorStyles.label, GUILayout.Width(24f));
            int nc = EditorGUILayout.IntField(_cols, GUILayout.Width(36f));
            GUILayout.Label("行", EditorStyles.label, GUILayout.Width(24f));
            int nr = EditorGUILayout.IntField(_rows, GUILayout.Width(36f));
            if ((nc != _cols || nr != _rows) && nc > 0 && nr > 0 && nc <= MaxCols && nr <= MaxRows)
            {
                Resize(nc, nr);
            }

            if (GUILayout.Button("重新载入本关", EditorStyles.toolbarButton, GUILayout.Width(100f)))
            {
                LoadLevel(_levelId);
            }
            if (GUILayout.Button("清空为全空地", EditorStyles.toolbarButton, GUILayout.Width(100f)))
            {
                Fill('.');
                SetStatus("已清空（记得补上 S 与 E）", false);
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            // 画笔
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("画笔：", GUILayout.Width(44f));
            for (int i = 0; i < Palette.Length; i++)
            {
                bool on = _brush == Palette[i];
                Color old = GUI.backgroundColor;
                if (on) GUI.backgroundColor = new Color(0.5f, 0.9f, 0.5f);
                if (GUILayout.Button(new GUIContent(Palette[i].ToString(), PaletteTip[i]),
                        EditorStyles.miniButton, GUILayout.Width(40f)))
                {
                    _brush = Palette[i];
                }
                GUI.backgroundColor = old;
            }
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            _desc = EditorGUILayout.TextField("备注", _desc);
        }

        // ------------------------------------------------------------------
        // 网格
        // ------------------------------------------------------------------

        private void DrawGrid()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
            Rect area = GUILayoutUtility.GetRect(_cols * CellPx + 4f, _rows * CellPx + 4f, GUILayout.ExpandWidth(false));

            if (Event.current.type == EventType.Repaint)
            {
                for (int r = 0; r < _rows; r++)
                {
                    for (int c = 0; c < _cols; c++)
                    {
                        Rect cell = new Rect(area.x + c * CellPx, area.y + r * CellPx, CellPx - 1f, CellPx - 1f);
                        EditorGUI.DrawRect(cell, ColorOf(_cells[r, c]));
                        GUI.Label(cell, _cells[r, c].ToString(), CenteredLabel());
                    }
                }
            }

            HandlePaint(area);
            EditorGUILayout.EndScrollView();
        }

        private static GUIStyle _centered;

        private static GUIStyle CenteredLabel()
        {
            if (_centered == null)
            {
                _centered = new GUIStyle(EditorStyles.boldLabel);
                _centered.alignment = TextAnchor.MiddleCenter;
                _centered.normal.textColor = Color.black;
            }
            return _centered;
        }

        private static Color ColorOf(char ch)
        {
            switch (ch)
            {
                case '#': return new Color(0.28f, 0.28f, 0.33f);
                case 'X': return new Color(0.15f, 0.15f, 0.18f);
                case 'P': return new Color(0.55f, 0.52f, 0.42f);
                case 'S': return new Color(0.35f, 0.85f, 0.42f);
                case 'E': return new Color(0.90f, 0.38f, 0.38f);
                default: return new Color(0.86f, 0.86f, 0.86f);
            }
        }

        /// <summary>
        /// 点/拖上色。
        /// 【要点】按住鼠标拖拽要能连续刷 —— 所以用 MouseDown/MouseDrag 两个事件，
        /// 只看 MouseDown 的话必须一格一格点，16×9 的图会点到手酸。
        /// </summary>
        private void HandlePaint(Rect area)
        {
            Event e = Event.current;
            if (e == null)
            {
                return;
            }
            if (e.type != EventType.MouseDown && e.type != EventType.MouseDrag)
            {
                return;
            }
            if (!area.Contains(e.mousePosition))
            {
                return;
            }

            int c = Mathf.FloorToInt((e.mousePosition.x - area.x) / CellPx);
            int r = Mathf.FloorToInt((e.mousePosition.y - area.y) / CellPx);
            if (r < 0 || r >= _rows || c < 0 || c >= _cols)
            {
                return;
            }

            if (e.button == 1)
            {
                _cells[r, c] = '.';        // 右键 = 擦除，比"切回空地把笔"快得多
            }
            else
            {
                // S / E 全图唯一：先清掉旧的，避免出现两个起点导致 A* 取到哪个都不确定
                if (_brush == 'S' || _brush == 'E')
                {
                    for (int rr = 0; rr < _rows; rr++)
                    {
                        for (int cc = 0; cc < _cols; cc++)
                        {
                            if (_cells[rr, cc] == _brush)
                            {
                                _cells[rr, cc] = '.';
                            }
                        }
                    }
                }
                _cells[r, c] = _brush;
            }

            e.Use();
            Repaint();
        }

        // ------------------------------------------------------------------
        // 操作
        // ------------------------------------------------------------------

        private void DrawActions()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("校验连通性", GUILayout.Height(26f)))
            {
                ValidateAndReport();
            }
            if (GUILayout.Button("导出到文件", GUILayout.Height(26f)))
            {
                ExportAndReport();
            }
            if (GUILayout.Button("复制 cells 字符串", GUILayout.Height(26f)))
            {
                EditorGUIUtility.systemCopyBuffer = BuildCellsString();
                SetStatus("cells 字符串已复制到剪贴板（可直接粘进 Excel 的 cells 列）", false);
            }

            // 主操作：一次点完"写表 + 重导 + 回读"
            Color old = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.55f, 0.85f, 0.55f);
            using (new EditorGUI.DisabledScope(_loadedMap == null))
            if (GUILayout.Button("一键写入 xlsx（写表 + 重导 + 回读）", GUILayout.Height(26f)))
            {
                OneClickWrite();
            }
            GUI.backgroundColor = old;
            EditorGUILayout.EndHorizontal();
        }

        private void DrawStatus()
        {
            if (string.IsNullOrEmpty(_status))
            {
                return;
            }
            MessageType t = _statusIsError ? MessageType.Error : MessageType.Info;
            _statusScroll = EditorGUILayout.BeginScrollView(_statusScroll, GUILayout.MaxHeight(170f));
            EditorGUILayout.HelpBox(_status, t);
            EditorGUILayout.EndScrollView();
        }

        private void SetStatus(string msg, bool isError)
        {
            _status = msg;
            _statusIsError = isError;
            Repaint();
        }

        // ------------------------------------------------------------------
        // ★ 一键写入：读页面 → 写 xlsx → 地图表重导 → 回读校验
        // ------------------------------------------------------------------

        private void OneClickWrite()
        {
            LogReset();
            LogSkip("一键写入开始：读页面 → 写 xlsx → 地图表重导 → 回读");

            // ── ① 页面数据自检。不合格就直接停，一个文件都不碰
            int buildable, pathLen;
            List<string> problems = CollectProblems(out buildable, out pathLen);
            if (problems.Count > 0)
            {
                LogErr("页面数据未通过自检，已中止（没有改动任何文件）：");
                for (int i = 0; i < problems.Count; i++)
                {
                    _log.Add("      · " + problems[i]);
                }
                FlushStatus(true);
                return;
            }
            LogOk(string.Format("页面数据自检通过：{0}×{1}，可建造格 {2}，最短路径 {3} 格",
                _cols, _rows, buildable, pathLen));

            try
            {
                if (BalanceWorkbenchProcess.Running && BalanceWorkbenchProcess.IsMutation)
                    throw new System.InvalidOperationException("数值工作台正在应用配置，请等任务结束。");
                if (string.IsNullOrEmpty(_loadedMap))
                    throw new InvalidDataException("未载入有效的源表，请先重新载入本关。");
                string dir = Path.Combine(Root, "Library/LevelMapEditor", "L" + _levelId.ToString("00") +
                    "-" + System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff"));
                var tx = new ConfigTransaction(Root, dir);
                var data = new EditorConfigTables(tx, only: "tblevelmap");
                var candidate = data.Tables.Clone();
                JSONNode row = Map(candidate["tblevelmap"], _levelId);
                if (row.ToString() != _loadedMap)
                    throw new IOException("这张地图在载入后已被修改。请先导出当前草稿，再重新载入本关。");

                row["cols"] = _cols;
                row["rows"] = _rows;
                row["desc"] = _desc ?? "";
                row["cells"] = new JSONArray();
                foreach (string line in BuildCellLines()) row["cells"].Add(line);
                int ar = row["airSpawnRow"].AsInt, ac = row["airSpawnCol"].AsInt;
                if (ar >= _rows || ac >= _cols)
                    throw new InvalidDataException("新棋盘尺寸会使空中出生点越界，请调整尺寸或先修改源表的空中出生点。");
                string sceneFile = "Luban/Config/Datas/Levels/L" + _levelId.ToString("00") + "/SceneInfo.xlsx";
                byte[] sceneBytes = tx.Read(sceneFile);
                if (sceneBytes == null) LogWarn("缺少本关的 SceneInfo.xlsx，请确认场景登记。");
                else
                {
                    var scene = new EditorWorkbook(sceneFile, sceneBytes);
                    if (!scene.Rows.Any(r => scene.Get(r, "id") == _levelId.ToString() &&
                                             scene.Get(r, "mapId") == row["id"].Value))
                        LogWarn("SceneInfo 未引用当前地图，请确认本关 mapId。");
                }
                new cfg.TBLevelMap(candidate["tblevelmap"]);
                data.StageChanges(candidate, true);
                data.StageJson(candidate);
                tx.Commit(() =>
                {
                    var saved = JSON.Parse(File.ReadAllText(Path.Combine(Root, LocalJsonRelPath)));
                    if (Map(saved, _levelId).ToString() != row.ToString())
                        throw new InvalidDataException("地图 JSON 回读不一致");
                });
                _loadedMap = row.ToString();
                LogOk("已写入 LevelMap.xlsx，地图表回读一致。备份记录 " + tx.Journal);
                AssetDatabase.ImportAsset(LocalJsonRelPath, ImportAssetOptions.ForceUpdate);
            }
            catch (System.Exception ex) { LogErr(ex.Message); }
            FlushStatus(true);
        }

        private static JSONNode Map(JSONNode rows, int level)
        {
            var row = rows.Children.SingleOrDefault(n => n["levelId"].AsInt == level);
            if (row == null) throw new InvalidDataException("没有登记第 " + level + " 关的 LevelMap.xlsx");
            return row;
        }

        // ------------------------------------------------------------------
        // 数据
        // ------------------------------------------------------------------

        /// <summary>保证 _cells 存在且尺寸与 _cols/_rows 一致（第一次打开、或载入失败时兜底）。</summary>
        private void EnsureCells()
        {
            if (_cells == null || _cells.GetLength(0) != _rows || _cells.GetLength(1) != _cols)
            {
                Resize(_cols, _rows);
            }
        }

        private void Resize(int cols, int rows)
        {
            char[,] next = new char[rows, cols];
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    next[r, c] = (_cells != null && r < _rows && c < _cols) ? _cells[r, c] : '.';
                }
            }
            _cols = cols;
            _rows = rows;
            _cells = next;
        }

        private void Fill(char ch)
        {
            for (int r = 0; r < _rows; r++)
            {
                for (int c = 0; c < _cols; c++)
                {
                    _cells[r, c] = ch;
                }
            }
        }

        private void LoadLevel(int levelId)
        {
            _loadedMap = null;
            try
            {
                var data = new EditorConfigTables(new ConfigTransaction(Root, null), only: "tblevelmap");
                var row = Map(data.Tables["tblevelmap"], levelId);
                int cols = row["cols"].AsInt, rows = row["rows"].AsInt;
                if (cols < 1 || rows < 1 || cols > MaxCols || rows > MaxRows || row["cells"].Count != rows)
                    throw new InvalidDataException("地图尺寸或行数无效");
                var next = new char[rows, cols];
                for (int r = 0; r < rows; r++)
                {
                    string line = row["cells"][r].Value;
                    if (line.Length != cols) throw new InvalidDataException("第 " + (r + 1) + " 行长度与列数不符");
                    for (int c = 0; c < cols; c++) next[r, c] = line[c];
                }
                _cols = cols;
                _rows = rows;
                _cells = next;
                _desc = row["desc"].Value;
                _loadedMap = row.ToString();
                SetStatus($"已从 LevelMap.xlsx 载入关卡 {levelId}（{cols}×{rows}）", false);
            }
            catch (System.Exception ex)
            {
                _desc = "";
                _cells = new char[_rows, _cols];
                Fill('.');
                SetStatus("地图载入失败，已禁用写表。" + ex.Message, true);
            }
        }

        private string[] BuildCellLines()
        {
            string[] lines = new string[_rows];
            StringBuilder sb = new StringBuilder(_cols);
            for (int r = 0; r < _rows; r++)
            {
                sb.Length = 0;
                for (int c = 0; c < _cols; c++)
                {
                    sb.Append(_cells[r, c]);
                }
                lines[r] = sb.ToString();
            }
            return lines;
        }

        /// <summary>xlsx 里 cells 列的格式：(list#sep=|),string —— 用 | 分隔每一行</summary>
        private string BuildCellsString()
        {
            return string.Join("|", BuildCellLines());
        }

        // ------------------------------------------------------------------
        // 校验
        // ------------------------------------------------------------------

        private void ValidateAndReport()
        {
            LogReset();
            int buildable, pathLen;
            List<string> problems = CollectProblems(out buildable, out pathLen);

            if (problems.Count > 0)
            {
                LogErr("校验未通过：");
                for (int i = 0; i < problems.Count; i++)
                {
                    _log.Add("      · " + problems[i]);
                }
            }
            else
            {
                LogOk(string.Format("校验通过：棋盘 {0}×{1}，可建造格 {2}，最短路径 {3} 格",
                    _cols, _rows, buildable, pathLen));
            }
            FlushStatus(false);
        }

        /// <summary>
        /// 收集页面数据的全部问题（顺带返回可建造格数与最短路径）。
        /// </summary>
        private List<string> CollectProblems(out int buildable, out int pathLen)
        {
            List<string> problems = new List<string>();
            int sCount = 0, eCount = 0;
            buildable = 0;

            for (int r = 0; r < _rows; r++)
            {
                for (int c = 0; c < _cols; c++)
                {
                    char ch = _cells[r, c];
                    if (ch == 'S') sCount++;
                    else if (ch == 'E') eCount++;
                    else if (ch == '.') buildable++;
                    else if (!Palette.Contains(ch)) problems.Add($"第 {r + 1} 行第 {c + 1} 列含未知格子 {ch}");
                }
            }

            pathLen = -1;
            if (sCount != 1) problems.Add(string.Format("起点 S 有 {0} 个（必须恰好 1 个）", sCount));
            if (eCount != 1) problems.Add(string.Format("终点 E 有 {0} 个（必须恰好 1 个）", eCount));

            if (sCount == 1 && eCount == 1)
            {
                pathLen = BfsPathLength();
                if (pathLen < 0)
                {
                    problems.Add("S 到 E 不可达 —— 障碍把路封死了（这是最致命的一条，进关会直接卡住）");
                }
            }
            return problems;
        }

        /// <summary>BFS 求最短路径长度（障碍与空洞不可通行）。不可达返回 -1。</summary>
        private int BfsPathLength()
        {
            int sr = -1, sc = -1, er = -1, ec = -1;
            for (int r = 0; r < _rows; r++)
            {
                for (int c = 0; c < _cols; c++)
                {
                    if (_cells[r, c] == 'S') { sr = r; sc = c; }
                    else if (_cells[r, c] == 'E') { er = r; ec = c; }
                }
            }
            if (sr < 0 || er < 0)
            {
                return -1;
            }

            int[,] dist = new int[_rows, _cols];
            for (int r = 0; r < _rows; r++)
            {
                for (int c = 0; c < _cols; c++)
                {
                    dist[r, c] = -1;
                }
            }
            Queue<int> q = new Queue<int>();
            dist[sr, sc] = 0;
            q.Enqueue(sr * _cols + sc);
            int[] dr = { 1, -1, 0, 0 };
            int[] dc = { 0, 0, 1, -1 };
            while (q.Count > 0)
            {
                int cur = q.Dequeue();
                int r = cur / _cols;
                int c = cur % _cols;
                if (r == er && c == ec)
                {
                    return dist[r, c];
                }
                for (int k = 0; k < 4; k++)
                {
                    int nr = r + dr[k];
                    int nc = c + dc[k];
                    if (nr < 0 || nr >= _rows || nc < 0 || nc >= _cols)
                    {
                        continue;
                    }
                    if (dist[nr, nc] >= 0)
                    {
                        continue;
                    }
                    char ch = _cells[nr, nc];
                    if (ch == '#' || ch == 'X')
                    {
                        continue;
                    }
                    dist[nr, nc] = dist[r, c] + 1;
                    q.Enqueue(nr * _cols + nc);
                }
            }
            return -1;
        }

        // ------------------------------------------------------------------
        // 导出当前棋盘草稿
        // ------------------------------------------------------------------

        private void ExportAndReport()
        {
            LogReset();
            string err;
            if (WriteExportFile(out err))
            {
                LogOk("已读取页面数据并导出到 " + ExportRelPath);
                LogSkip("草稿仅供单独保存，一键写入直接读取当前棋盘。");
            }
            else
            {
                LogErr(err);
            }
            FlushStatus(false);
        }

        private bool WriteExportFile(out string error)
        {
            try
            {
                var draft = new JSONObject();
                draft["levelId"] = _levelId;
                draft["cols"] = _cols;
                draft["rows"] = _rows;
                draft["desc"] = _desc ?? "";
                draft["cells"] = new JSONArray();
                foreach (string line in BuildCellLines()) draft["cells"].Add(line);
                ConfigTransaction.Replace(Path.Combine(Root, ExportRelPath), ConfigTransaction.Utf8.GetBytes(draft.ToString(2)));
                error = null;
                return true;
            }
            catch (System.Exception ex) { error = "导出失败 " + ex.Message; return false; }
        }

        // ------------------------------------------------------------------
        // 状态日志
        // ------------------------------------------------------------------

        private void LogReset()
        {
            _log.Clear();
            _logHasError = false;
        }

        private void LogOk(string msg) { _log.Add("[OK] " + msg); }
        private void LogSkip(string msg) { if (!string.IsNullOrEmpty(msg)) _log.Add("[--] " + msg); }

        private void LogWarn(string msg)
        {
            _log.Add("[! ] " + msg);
        }

        private void LogErr(string msg)
        {
            _log.Add("[X ] " + msg);
            _logHasError = true;
        }

        private void FlushStatus(bool alsoLogConsole)
        {
            _status = string.Join("\n", _log.ToArray());
            _statusIsError = _logHasError;
            if (alsoLogConsole)
            {
                UnityEngine.Debug.Log("[地图编辑器] 一键写入日志：\n" + _status);
            }
            Repaint();
        }
    }
}
