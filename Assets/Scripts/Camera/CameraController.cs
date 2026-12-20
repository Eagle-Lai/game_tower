using UnityEngine;

namespace FTProject
{
    /// <summary>Fixed orthographic view with logical XY input in both presentation modes.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        /// <summary>默认相机 z（正交下只影响裁剪与换算深度）</summary>
        public const float DefaultZ = -10f;

        [Header("3D 战场")]
        [InspectorName("战场俯角 (°)"), Range(BattleProjection.MinPitch, BattleProjection.MaxPitch)]
        [Tooltip("相对水平面的俯视角。运行中调节会重新取景。保存角度后重新生成关卡预览即可同步缩略图。")]
        [SerializeField] private float battlePitch = BattleProjection.DefaultPitch;
        public float BattlePitch
        {
            get => Mathf.Clamp(battlePitch, BattleProjection.MinPitch, BattleProjection.MaxPitch);
            set => battlePitch = Mathf.Clamp(value, BattleProjection.MinPitch, BattleProjection.MaxPitch);
        }
        private float _fittedPitch;

        [Header("缩放")]
        [Tooltip("滚轮缩放速度")]
        public float zoomSpeed = 2f;
        [Tooltip("相对自适应尺寸的最大放大倍数")]
        public float maxZoomInFactor = 2.5f;
        [Tooltip("相对自适应尺寸的最大缩小倍数")]
        public float maxZoomOutFactor = 2f;

        /// <summary>
        /// 全局唯一实例（供战斗侧触发"漏怪"震动）。
        /// 【为什么允许为 null 调用】场景没相机时不应该让"漏怪扣血"这种核心逻辑崩掉，
        /// 调用方统一写成 if (CameraController.Instance != null)。
        /// </summary>
        public static CameraController Instance { get; private set; }

        [Header("平移（M4-2）")]
        [Tooltip("中键拖拽的灵敏度（1 = 跟手）")]
        public float panDragFactor = 1f;
        [Tooltip("键盘（WASD / 方向键）平移速度系数，会按当前缩放折算")]
        public float panKeySpeed = 1.2f;
        [Tooltip("鼠标贴到屏幕边缘时自动平移。放置/选中塔时会自动禁用，避免误触")]
        public bool enableEdgeScroll = true;
        [Tooltip("边缘触发带宽度（像素）")]
        public float edgeBandPx = 18f;

        [Header("触屏手势（真机：双指缩放 ≈ 滚轮 / 长按拖动 ≈ 中键）")]
        [Tooltip("总开关。关掉后真机上就只剩键盘（等于完全无法操作视角）")]
        public bool enableTouchGestures = true;
        [Tooltip("双指捏合灵敏度：1 = 两指距离变化多少，视野就跟着变化多少")]
        public float pinchZoomSpeed = 1f;
        [Tooltip("单指按住多久后进入拖动视角（秒）。取 0.25 与 HUD 塔按钮长按拖拽保持一致")]
        public float longPressPanDelay = 0.25f;
        [Tooltip("长按成立前允许的手指抖动（像素）。超过即认为是指针拖动，本次不接管")]
        public float longPressPanSlopPx = 14f;

        [Header("棋盘取景留白（单位：格，2026-10-16 多分辨率适配）")]
        [Tooltip("棋盘底边留白（格）——为底部 HUD 建造栏/倍速按钮让位")]
        public float bottomMarginCells = 2f;
        [Tooltip("棋盘顶边留白（格）——为顶部 HUD 芯片让位")]
        public float topMarginCells = 1f;
        [Tooltip("棋盘左右留白（格）")]
        public float sideMarginCells = 1f;
        [Tooltip("是否把屏幕安全区（刘海/挖孔）内缩计入取景留白")]
        public bool fitSafeArea = true;

        private Camera _cam;
        private float _near, _far;
        private Vector2 _middleStart;
        private bool _middleDrag, _blockedPinch;
        private bool _spatial;
        // 需要保存取景或固定布局的玩法由其控制器决定何时读取手势。
        internal bool ManualView { get; set; }

        public void EndBattleView()
        {
            if (!_spatial) return;
            _hasFit = _spatial = false;
            ResetTouchGesture();
            _touchConsumed = false;
            _shakeOffset = Vector3.zero;
            _shakeTimer = 0;
            transform.SetPositionAndRotation(new Vector3(0, 0, DefaultZ), Quaternion.identity);
            _cam.nearClipPlane = _near;
            _cam.farClipPlane = _far;
        }
        private float _fitSize = 5f;
        private Vector2 _boardCenter = Vector2.zero;

        // ---- 多分辨率适配（2026-10-16）----
        /// <summary>最近一次 FitBoard 的棋盘参数（分辨率/安全区变化时重算用）</summary>
        private int _boardRows;
        private int _boardCols;
        private float _boardCellSize;
        /// <summary>取景归位点（含底边留白偏移后的相机位置；空格键/重算回位用）</summary>
        private Vector3 _homePos;
        /// <summary>平移夹取框（棋盘 + 四周留白；视口大于框时锁定框中心）</summary>
        private float _frameMinX, _frameMaxX, _frameMinY, _frameMaxY;
        private bool _hasFit;
        private int _lastPixW = -1, _lastPixH = -1;
        private Rect _lastSafeArea;
        private Rect _displayArea = new Rect(0f, 0f, 1f, 1f);
        private bool _centeredHudFit;

        /// <summary>UI content area in full-screen normalized coordinates; never changes the camera pixel rect.</summary>
        public void SetDisplayArea(Rect area, bool centeredHudFit = false)
        {
            area=Rect.MinMaxRect(Mathf.Clamp01(area.xMin),Mathf.Clamp01(area.yMin),Mathf.Clamp01(area.xMax),Mathf.Clamp01(area.yMax));
            if(area.width<.1f || area.height<.1f || (area==_displayArea && centeredHudFit==_centeredHudFit))return;
            _displayArea=area;
            _centeredHudFit=centeredHudFit;
            ApplyBoardFit();
        }

        // ---- 触屏视角手势（2026-11-06）----
        /// <summary>单指手势所处的阶段；双指缩放单独占一个阶段，任何阶段都能抢占。</summary>
        /// <remarks>名字不能叫 TouchPhase —— 会和 UnityEngine.TouchPhase 撞名，导致 switch 里比较失败。</remarks>
        private enum TouchGesturePhase
        {
            None,      // 空闲：等待下一次按下
            Pressing,  // 已按下，正在等长按计时成立
            Panning,   // 长按成立，手指移动即平移视角
            Pinching,  // 双指缩放中（独占，直到所有手指抬起）
            Locked     // 本序列已被普通点按/拖塔占用，本次不再接管
        }

        private TouchGesturePhase _touchPhase = TouchGesturePhase.None;
        /// <summary>正在跟踪的手指 id（多指时 GetTouch(0) 的下标会变，必须按 id 找）</summary>
        private int _touchFingerId = -1;
        private Vector2 _touchStartPos;
        private Vector2 _touchLastPos;
        private float _touchPressTime;
        /// <summary>进入拖动后累计移动的像素数（用于判断"真的动过镜头"）</summary>
        private float _touchPanMovedPx;
        /// <summary>上一帧两指间距（捏合缩放的基准）</summary>
        private float _pinchPrevDist;
        /// <summary>本次触摸序列是否已被视角手势实际占用（供 TowerPlacement 跳过点选）</summary>
        private bool _touchConsumed;

        /// <summary>拖动累计超过该像素数才认为"真的平移过视角"，松手就不再当点按。</summary>
        private const float TouchPanConsumePx = 4f;

        // ---- 屏幕震动（M2-W5）----
        private Vector3 _shakeOffset;
        private float _shakeTimer;
        private float _shakeAmplitude;
        private float _shakeDuration;

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            _cam.orthographic = true;
            _cam.transform.position = new Vector3(0f, 0f, DefaultZ);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// 屏幕震动的**唯一**入口：怪物走到终点（漏怪）。
        ///
        /// 【2026-10-30 用户定规】关卡内只有"怪到达终点"允许让场景抖动，
        /// 其余任何事件（开火、爆炸、命中、失败结算……）一律不得震动。
        /// 因此这里不再保留通用的 <c>Shake</c> 接口：方法名本身就是白名单，
        /// 谁想加抖动都必须显式改这里的 API，避免又被顺手加回"打击反馈"。
        ///
        /// 【为什么不叠加而是取更强的一次】连续漏怪时如果每次都叠加，
        /// 相机振幅会迅速累积到看不清操作 —— 震动是反馈，不该变成惩罚。
        /// 【为什么在 LateUpdate 施加偏移】Update 里 FitBoard / 缩放改的是"真实位置"，
        /// 偏移必须最后叠加，否则会被它们覆盖掉（或者反过来污染真实位置）。
        /// </summary>
        public void ShakeOnEnemyLeak(float amplitude, float durationSec)
        {
            if (amplitude <= 0f || durationSec <= 0f)
            {
                return;
            }
            _shakeAmplitude = Mathf.Max(_shakeAmplitude, amplitude);
            _shakeDuration = Mathf.Max(_shakeDuration, durationSec);
            _shakeTimer = Mathf.Max(_shakeTimer, durationSec);
        }

        private void LateUpdate()
        {
            if (ManualView) return;
            if (GameClock.IsStopped) return;
            // 先把上一帧的偏移减掉，还原出"真实位置"
            Vector3 basePos = transform.position - _shakeOffset;

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= GameClock.RealDeltaTime;
                if (_shakeTimer <= 0f)
                {
                    _shakeTimer = 0f;
                    _shakeAmplitude = 0f;
                    _shakeDuration = 0f;
                    _shakeOffset = Vector3.zero;
                }
                else
                {
                    float k = _shakeDuration > 0.0001f ? _shakeTimer / _shakeDuration : 0f;
                    Vector2 r = Random.insideUnitCircle * (_shakeAmplitude * k);
                    _shakeOffset = transform.right * r.x + transform.up * r.y;
                }
            }
            else
            {
                _shakeOffset = Vector3.zero;
            }

            transform.position = basePos + _shakeOffset;
        }

        /// <summary>
        /// 让整块棋盘完整落入视野（含 HUD 避让与安全区留白，2026-10-16 重写）。
        ///
        /// 留白策略（单位 = 格）：
        ///   · 底边 bottomMarginCells（默认 2）——为底部 HUD（建造栏下缘 49 / 上缘 177 @1080 基准）让位；
        ///   · 顶边 topMarginCells（默认 1）——为顶部 HUD 芯片让位；
        ///   · 左右 sideMarginCells（默认 1）+（可选）屏幕安全区内缩。
        /// 相机不再居中于棋盘，而是**下移**若干，使底边留白恰好等于 bottomMarginCells。
        ///
        /// 【为什么底边要比顶边大】按 16:9 的"屏幕像素预算"算平：
        ///   顶部 HUD ≤86px、底部 HUD ≤177px（1080 设计基准）；
        ///   棋盘高 9 格 + 底 2 格 + 顶 1 格 = 12 格 ≈ 1080px（每格 90px）→ 底 180 / 顶 90，
        ///   正好包住两头 HUD 且不浪费视野（旧版四边各 1 格时，建造栏会压住棋盘底行约 80% 行高）。
        /// </summary>
        /// <param name="rows">行数</param>
        /// <param name="cols">列数</param>
        /// <param name="cellSize">格子边长（世界单位）</param>
        /// <param name="boardCenter">棋盘几何中心的世界坐标</param>
        public void FitBoard(int rows, int cols, float cellSize, Vector2 boardCenter)
        {
            if (_cam == null)
            {
                _cam = GetComponent<Camera>();
            }
            if (!_spatial && BattleStage.Active)
            {
                _near = _cam.nearClipPlane;
                _far = _cam.farClipPlane;
                _spatial = true;
            }
            _boardRows = rows;
            _boardCols = cols;
            _boardCellSize = cellSize;
            _boardCenter = boardCenter;
            _hasFit = true;
            ApplyBoardFit();
        }

        /// <summary>按当前屏幕比例/安全区重算取景（FitBoard 与运行期分辨率变化共用）。</summary>
        private void ApplyBoardFit()
        {
            if (_cam == null || !_hasFit || _boardRows <= 0 || _boardCols <= 0)
            {
                return;
            }

            if (_spatial)
            {
                var area = _displayArea;
                if (!_centeredHudFit && fitSafeArea && Screen.width > 0 && Screen.height > 0)
                {
                    Rect safe = Screen.safeArea;
                    area = Rect.MinMaxRect(safe.xMin / Screen.width, safe.yMin / Screen.height,
                                           safe.xMax / Screen.width, safe.yMax / Screen.height);
                    if (area.height < .1f || area.width < .1f) area = new Rect(0, 0, 1, 1);
                }
                _fittedPitch = BattlePitch;
                _homePos = BattleProjection.Fit(_cam, _boardRows, _boardCols, _boardCellSize, _boardCenter, area, _fittedPitch);
                _fitSize = _cam.orthographicSize;
                transform.position = _homePos;
                _shakeOffset = Vector3.zero;
                _shakeTimer = _shakeAmplitude = _shakeDuration = 0;
                _lastPixW = _cam.pixelWidth;
                _lastPixH = _cam.pixelHeight;
                _lastSafeArea = Screen.safeArea;
                return;
            }

            float halfHBoard = _boardRows * _boardCellSize * 0.5f;
            float halfWBoard = _boardCols * _boardCellSize * 0.5f;

            float padB = Mathf.Max(0f, bottomMarginCells) * _boardCellSize;
            float padT = Mathf.Max(0f, topMarginCells) * _boardCellSize;
            float padL = Mathf.Max(0f, sideMarginCells) * _boardCellSize;
            float padR = padL;
            // The compact HUD already reserves its pixel gutters. Do not count old cell margins twice.
            if (_centeredHudFit) padB=padT=padL=padR=_boardCellSize*.12f;

            float aspect = _cam.aspect > 0.0001f ? _cam.aspect : (16f / 9f);
            // 正交尺寸是"半高"，所以要同时满足高度与宽度（宽度需按宽高比折算）
            float ortho = Mathf.Max(halfHBoard + 0.5f * (padB + padT),
                                    (halfWBoard + Mathf.Max(padL, padR)) / aspect);

            // 安全区（刘海/挖孔）内缩换算成世界单位。像素↔世界换算依赖 ortho，
            // 先估一版再折算一次即可收敛（留白变化 → 视野变化很小，一遍足够）。
            bool useUiArea = _centeredHudFit || _displayArea != new Rect(0f, 0f, 1f, 1f);
            if (!useUiArea && fitSafeArea && Screen.width > 0 && Screen.height > 0 && _cam.pixelHeight > 0)
            {
                Rect sa = Screen.safeArea;
                float pxPerUnit = _cam.pixelHeight / (2f * ortho);
                if (pxPerUnit > 0.0001f)
                {
                    padL += sa.xMin / pxPerUnit;
                    padR += (Screen.width - sa.xMax) / pxPerUnit;
                    padB += sa.yMin / pxPerUnit;
                    padT += (Screen.height - sa.yMax) / pxPerUnit;
                    ortho = Mathf.Max(halfHBoard + 0.5f * (padB + padT),
                                      (halfWBoard + Mathf.Max(padL, padR)) / aspect);
                }
            }

            if(useUiArea)
                ortho=Mathf.Max((halfHBoard+.5f*(padB+padT))/_displayArea.height,
                    (halfWBoard+.5f*(padL+padR))/(aspect*_displayArea.width));
            _fitSize = ortho;
            _cam.orthographicSize = ortho;

            // 相机位置：底边留白精确 = padB（顶边余量 = 2·ortho − 棋盘高 − padB ≥ padT 恒成立）
            float camY = (_boardCenter.y - halfHBoard) - padB + ortho;
            _homePos = new Vector3(_boardCenter.x, camY, DefaultZ);
            if(useUiArea)
                _homePos=new Vector3(_boardCenter.x+.5f*(padR-padL)-(_displayArea.center.x-.5f)*2f*ortho*aspect,
                    _boardCenter.y+.5f*(padT-padB)-(_displayArea.center.y-.5f)*2f*ortho,DefaultZ);

            // 平移夹取框 = 棋盘 + 四周留白（取景归位时视口恰好贴合该框 → 锁定中心）
            _frameMinX = _boardCenter.x - halfWBoard - padL;
            _frameMaxX = _boardCenter.x + halfWBoard + padR;
            _frameMinY = (_boardCenter.y - halfHBoard) - padB;
            _frameMaxY = (_boardCenter.y + halfHBoard) + padT;
            if(useUiArea)
            {
                // Panning/home clamping uses the enlarged frame, including the UI reservation.
                _frameMinX=Mathf.Min(_frameMinX,_homePos.x-ortho*aspect);
                _frameMaxX=Mathf.Max(_frameMaxX,_homePos.x+ortho*aspect);
                _frameMinY=Mathf.Min(_frameMinY,_homePos.y-ortho);
                _frameMaxY=Mathf.Max(_frameMaxY,_homePos.y+ortho);
            }

            transform.position = _homePos;
            // 归位时清掉震动状态：否则上一关结束前触发的震动会带进新关卡，
            // 表现为"刚进关画面还在抖"。偏移必须清，计时与幅度也要清，
            // 不然 LateUpdate 会在下一帧按旧幅度重新生成偏移。
            _shakeOffset = Vector3.zero;
            _shakeTimer = 0f;
            _shakeAmplitude = 0f;
            _shakeDuration = 0f;

            _lastPixW = _cam.pixelWidth;
            _lastPixH = _cam.pixelHeight;
            _lastSafeArea = Screen.safeArea;
        }

        private void Update()
        {
            if (ManualView) return;
            if (_spatial && _hasFit && !Mathf.Approximately(_fittedPitch, BattlePitch))
            {
                // Old damage labels have screen bounds in the previous view plane.
                FloatingTextManager.ClearAll();
                ApplyBoardFit();
            }
            RefitOnScreenChange();
            // 触屏手势放在最前：真机上滚轮恒 0、中键不存在，下面两条鼠标路径自动空转，
            // 两套输入不会叠加；编辑器里 touchCount 恒 0，也不会被触屏逻辑干扰。
            var placement = TowerPlacement.Instance;
            Navigate(placement && (placement.IsPlacing || placement.BuildCell != null || placement.SelectedTower),
                placement && placement.Dragging, false);
        }

        /// <summary>
        /// 分辨率 / 安全区变化时重算取景（2026-10-16）：折叠屏展开、分屏、编辑器切 Game View
        /// 比例等场景下，旧实现只在建关时算一次，比例变了不会重算（棋盘按旧比例取景）。
        /// 只在数值变化时触发，常态零开销；重算会复位视图（缩放/平移回到自适应档）。
        /// </summary>
        private void RefitOnScreenChange()
        {
            if (_cam == null || !_hasFit)
            {
                return;
            }
            if (_cam.pixelWidth == _lastPixW && _cam.pixelHeight == _lastPixH
                && Screen.safeArea == _lastSafeArea)
            {
                return;
            }
            ApplyBoardFit();
            Debug.Log(string.Format(
                "[Camera] 屏幕/安全区变化（{0}×{1}），重算棋盘取景 ortho={2:F2}",
                _cam.pixelWidth, _cam.pixelHeight, _fitSize));
        }

        /// <summary>
        /// 平移：中键拖拽 / WASD·方向键 / 鼠标贴屏幕边缘。
        ///
        /// 【为什么用中键而不是右键】右键已经被 TowerPlacement 用作"取消放置 / 取消选中"。
        ///
        /// 【为什么速度要乘 orthographicSize】放大之后，同样的像素拖拽对应的世界距离更小。
        /// 按视口高度折算，才能做到"不管缩放多少，推起来手感一致"。
        /// </summary>
        private void HandlePan(bool allowEdge)
        {
            if (_cam == null) return;

            float dt = Time.unscaledDeltaTime;
            float speed = _cam.orthographicSize * panKeySpeed;
            Vector3 delta = Vector3.zero;

            // ① 键盘
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
            {
                delta += new Vector3(h, v, 0f).normalized * (speed * dt);
            }

            // ② 中键拖拽
            if (Input.GetMouseButtonDown(2))
            {
                _middleDrag = true;
                _middleStart = Input.mousePosition;
            }
            if (_spatial && _middleDrag && Input.GetMouseButton(2))
            {
                DragBoard(_middleStart, Input.mousePosition);
                _middleStart = Input.mousePosition;
            }
            else if (_middleDrag && Input.GetMouseButton(2))
            {
                delta += new Vector3(-Input.GetAxisRaw("Mouse X"), -Input.GetAxisRaw("Mouse Y"), 0f)
                         * (_cam.orthographicSize * 0.05f * panDragFactor);
            }

            // ③ 边缘自动平移（放置/选中塔时禁用，否则拖塔到边缘会把镜头一起带走）
            // 【2026-11-06】真机上 Input.mousePosition = 第一根手指的位置：
            // 手持时拇指本来就贴在屏幕边缘，边缘滚屏会一直偷偷推镜头，还会和长按拖动抢控制权。
            // 边缘滚屏是鼠标语义，触屏有手指拖动就够了 —— 有手指按着时整条关掉。
            if (allowEdge && enableEdgeScroll && Input.touchCount == 0 && !IsInteractingWithTower())
            {
                Vector3 m = Input.mousePosition;
                if (m.x >= 0f && m.x <= Screen.width && m.y >= 0f && m.y <= Screen.height)
                {
                    Vector2 dir = Vector2.zero;
                    if (m.x < edgeBandPx) dir.x -= 1f;
                    else if (m.x > Screen.width - edgeBandPx) dir.x += 1f;
                    if (m.y < edgeBandPx) dir.y -= 1f;
                    else if (m.y > Screen.height - edgeBandPx) dir.y += 1f;
                    if (dir.sqrMagnitude > 0.01f)
                    {
                        delta += (Vector3)(dir.normalized * (speed * dt));
                    }
                }
            }

            if (delta.sqrMagnitude <= 0f)
            {
                return;
            }
            transform.position = ClampToBoard(transform.position - _shakeOffset + transform.rotation * delta) + _shakeOffset;
        }

        private static bool IsInteractingWithTower()
        {
            TowerPlacement tp = TowerPlacement.Instance;
            return tp != null && (tp.IsPlacing || tp.SelectedTower != null);
        }

        // ------------------------------------------------------------------
        // 触屏视角手势（2026-11-06）
        // ------------------------------------------------------------------

        /// <summary>本次触摸序列是否已经被视角手势（双指缩放 / 长按拖动）占用。</summary>
        /// <remarks>
        /// 给 TowerPlacement 用：真机上"长按拖视角"和"点塔/点空地开建造圆盘"共用同一根手指，
        /// 没有这个标记的话，长按的第一帧就会顺手选中塔并弹出圆盘，然后镜头一拖菜单挂在原地。
        /// 只有**真的动过镜头**才算占用 —— 按久了不动再抬起，仍然算一次正常点按。
        /// </remarks>
        public bool IsTouchViewGestureConsumed => _touchConsumed || _middleDrag || Input.GetMouseButton(2);

        // 可存档玩法保存地面位移和倍率，取景、投影和手势仍由主相机处理。
        internal void SetView(Vector3 center, float zoom)
        {
            if (!_hasFit) return;
            if (_fittedPitch != BattlePitch || _lastPixW != _cam.pixelWidth ||
                _lastPixH != _cam.pixelHeight || _lastSafeArea != Screen.safeArea) ApplyBoardFit();
            _cam.orthographicSize = Mathf.Clamp(_fitSize / Mathf.Max(.01f, zoom), MinSize, MaxSize);
            transform.position = ClampToBoard(_homePos + center);
        }

        internal bool NavigateView(ref Vector3 center, ref float zoom, bool overUI, bool placing, bool dragging)
        {
            if (!_hasFit) return false;
            SetView(center, zoom);
            Navigate(placing, dragging, overUI);
            zoom = _fitSize / _cam.orthographicSize;
            center = transform.position - _homePos;
            return _touchConsumed || _middleDrag;
        }

        private void Navigate(bool placing, bool dragging, bool overUI)
        {
            // 暂停布阵时仍可移动镜头找到屏幕外的塔。弹窗与切后台期间不接管输入。
            if (!_hasFit || SharedBattleControls.HasModal || !ManualView && GameClock.InBackground)
            {
                _middleDrag = false;
                ResetTouchGesture();
                return;
            }
            var contact = BattlePointer.Contact;
            if (contact.down || contact.count == 0 && !contact.held && !contact.up)
            {
                ResetTouchGesture();
                _touchConsumed = false;
            }
            overUI |= BattlePointer.OverUI(contact.position);
            if (overUI || dragging || !Input.GetMouseButton(2)) _middleDrag = false;
            if (contact.count == 0) _blockedPinch = false;
            if (contact.count > 0 && overUI) _blockedPinch = true;
            if (contact.count >= 2 && enableTouchGestures)
            {
                _blockedPinch |= contact.count != 2 || BattlePointer.OverUI(Input.GetTouch(1).position);
                _touchConsumed = true;
                if (!_blockedPinch) HandlePinchZoom();
                return;
            }
            if (dragging || overUI || !contact.valid)
            {
                ResetTouchGesture();
                return;
            }
            if (contact.count == 1 && enableTouchGestures || contact.count == 0)
            {
                if (contact.down)
                {
                    _touchPhase = placing
                        ? TouchGesturePhase.Locked : TouchGesturePhase.Pressing;
                    _touchFingerId = contact.finger;
                    _touchStartPos = contact.position;
                    _touchPressTime = Time.unscaledTime;
                }
                if (!contact.valid || placing || contact.finger != _touchFingerId)
                    _touchPhase = TouchGesturePhase.Locked;
                if (_touchPhase == TouchGesturePhase.Pressing)
                {
                    if ((contact.position - _touchStartPos).sqrMagnitude > longPressPanSlopPx * longPressPanSlopPx)
                        _touchPhase = TouchGesturePhase.Locked;
                    else if (Time.unscaledTime - _touchPressTime >= longPressPanDelay)
                    {
                        _touchPhase = TouchGesturePhase.Panning;
                        _touchLastPos = contact.position;
                    }
                }
                if (_touchPhase == TouchGesturePhase.Panning)
                {
                    Vector2 delta = contact.position - _touchLastPos;
                    _touchPanMovedPx += delta.magnitude;
                    if (_touchPanMovedPx >= TouchPanConsumePx) _touchConsumed = true;
                    if (_touchConsumed && delta.sqrMagnitude > 0) DragBoard(_touchLastPos, contact.position);
                    _touchLastPos = contact.position;
                }
                if (contact.up) ResetTouchGesture();
            }
            else ResetTouchGesture();
            HandleZoom(overUI);
            HandlePan(!placing && !contact.held);
        }

        private void HandlePinchZoom()
        {
            Touch a = Input.GetTouch(0);
            Touch b = Input.GetTouch(1);

            if (_touchPhase != TouchGesturePhase.Pinching)
            {
                // 任何阶段（包括正在长按拖动）被第二根手指抢占：停止平移，进入缩放独占
                _touchPhase = TouchGesturePhase.Pinching;
                _pinchPrevDist = 0f;
                _touchConsumed = true;   // 双指落下即视为视角操作，抬手后不再当点按
            }

            float dist = Vector2.Distance(a.position, b.position);
            if (dist < 1f)
            {
                return;
            }
            if (_pinchPrevDist < 1f)
            {
                _pinchPrevDist = dist;   // 第一帧只记基准，避免落下瞬间跳变
                return;
            }

            float ratio = dist / _pinchPrevDist;
            _pinchPrevDist = dist;
            if (ratio <= 0f || Mathf.Abs(ratio - 1f) < 0.0005f)
            {
                return;
            }

            float next = Mathf.Clamp(
                _cam.orthographicSize / Mathf.Pow(ratio, Mathf.Max(0.05f, pinchZoomSpeed)), MinSize, MaxSize);
            if (Mathf.Approximately(next, _cam.orthographicSize))
            {
                return;
            }
            ZoomAt(next, (a.position + b.position) * .5f);
        }

        private void ResetTouchGesture()
        {
            _touchPhase = TouchGesturePhase.None;
            _touchFingerId = -1;
            _pinchPrevDist = 0f;
            _touchPanMovedPx = 0f;
            // 注意：_touchConsumed 故意不在这里清 —— 抬手那一帧 TowerPlacement 还要读它，
            // 顺序上谁先 Update 不确定；改到下一次按下（TouchGesturePhase.None）时重置。
        }

        private float MinSize => _fitSize / Mathf.Max(1.01f, maxZoomOutFactor);
        private float MaxSize => _fitSize * Mathf.Max(1.01f, maxZoomInFactor);

        private void ZoomAt(float next, Vector2 screen)
        {
            bool hit = BattleProjection.Pick(_cam, screen, _spatial, out Vector2 before);
            _cam.orthographicSize = next;
            Vector3 delta = Vector3.zero;
            if (_spatial && hit && BattleProjection.Pick(_cam, screen, true, out Vector2 after))
                delta = BattleProjection.ToWorld(before - after);
            transform.position = ClampToBoard(transform.position - _shakeOffset + delta) + _shakeOffset;
        }

        private void DragBoard(Vector2 from, Vector2 to)
        {
            if (!BattleProjection.Pick(_cam, from, true, out var start) ||
                !BattleProjection.Pick(_cam, to, true, out var end)) return;
            var offset = BattleProjection.ToWorld(start - end) * panDragFactor;
            transform.position = ClampToBoard(transform.position - _shakeOffset + offset) + _shakeOffset;
        }

        private Vector3 ClampToBoard(Vector3 pos)
        {
            if (_cam == null || !_hasFit)
            {
                return pos;
            }
            if (_spatial)
            {
                // Clamp on the ground plane so saved X/Z and immediate drags use identical bounds.
                float travel = Mathf.Max(0, 1 - _cam.orthographicSize / _fitSize) * _boardCellSize * .5f;
                float dx = (_boardCols + 2) * travel, dz = (_boardRows + 2) * travel;
                var d = pos - _homePos;
                return _homePos + new Vector3(Mathf.Clamp(d.x, -dx, dx), 0, Mathf.Clamp(d.z, -dz, dz));
            }
            float halfH = _cam.orthographicSize;
            float halfW = halfH * _cam.aspect;

            float cx = (_frameMaxX - _frameMinX) > 2f * halfW
                ? Mathf.Clamp(pos.x, _frameMinX + halfW, _frameMaxX - halfW)
                : 0.5f * (_frameMinX + _frameMaxX);
            float cy = (_frameMaxY - _frameMinY) > 2f * halfH
                ? Mathf.Clamp(pos.y, _frameMinY + halfH, _frameMaxY - halfH)
                : 0.5f * (_frameMinY + _frameMaxY);
            return new Vector3(cx, cy, DefaultZ);
        }

        private void HandleZoom(bool overUI)
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) < 0.0001f)
            {
                if (Input.GetKeyDown(KeyCode.Space))
                {
                    // 一键回到自适应视野（归位点 = FitBoard 算出的 _homePos，含底边留白偏移）
                    _cam.orthographicSize = _fitSize;
                    _shakeOffset = Vector3.zero;
                    transform.position = ClampToBoard(_homePos);
                }
                return;
            }

            if (overUI || BattlePointer.OverUI(Input.mousePosition)) return;
            float next = Mathf.Clamp(_cam.orthographicSize - scroll * zoomSpeed, MinSize, MaxSize);
            ZoomAt(next, Input.mousePosition);
        }

        /// <summary>屏幕坐标 → 世界坐标（z 取相机所在深度平面）</summary>
        public Vector3 ScreenToWorld(Vector2 screenPos)
        {
            return BattleProjection.Pick(_cam, screenPos, _spatial, out var hit) ? (Vector3)hit : Vector3.zero;
        }

        /// <summary>世界坐标 → 屏幕坐标</summary>
        public Vector3 WorldToScreen(Vector3 world)
        {
            return _cam.WorldToScreenPoint(_spatial ? BattleProjection.ToWorld(world) : world);
        }
    }
}
