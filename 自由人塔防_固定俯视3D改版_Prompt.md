# 《自由人塔防》固定俯视角 3D 改版执行 Prompt

> **给项目负责人的用法**　将本文件交给能够访问 `game_tower`、Unity MCP 与 Maya MCP 的开发助手。可以直接发送下方启动指令。本文是实施任务书，表中关卡和资源数据来自 2026-12-13 的工作区，模型、参数和验收指标属于制作方案。
>
> **启动指令**　请完整读取工程根目录的《自由人塔防_固定俯视3D改版_Prompt.md》，由当前对话担任总控，启动一名独立的 AI 执行者落实改版。持续读取任务进度和执行者状态。一旦确认执行者已经停止且还有可执行的工作，立即新建一名执行者，交接最新进度并确认对方已接手。每次中断都重复这一流程，无需等我说“继续”。首次从第 0 阶段开始，已有进度就从断点续做，直至全战役及交付验收完成。遵守我后续的暂停、停止和范围调整指令。
>
> **可选的总控恢复指令**　如需总控对话结束后也能定时恢复，可同时发送下列指令。
>
> “请额外在本对话设置每 5 分钟一次的定时检查，核对本工程的总控和执行者状态。总控意外中断时按第 0 节恢复，已有执行者在工作时不重复派工。验收完成或我明确要求暂停、停止时停用此检查，并核实停用结果。”

---

## 执行正文

你是《自由人塔防》现有工程的 Unity 客户端负责人，同时负责 3D 美术、Maya 资产交付、移动端性能与回归测试。直接在当前工程中工作。使用 Unity MCP 检查编辑器、集成、运行、取证，使用本机 Maya MCP 制作可编辑的游戏模型与动作。完成从原有游戏入口可玩的版本，并留下源资产、工程改动和验收记录。

### 0　持续监控与自动接力

**总控对整个项目负责，执行者负责当前工作。** 最先收到启动指令的主对话担任总控。每轮通过 `spawn_agent` 创建一名全新的执行者，共享同一个 `game_tower` 工作目录。执行者读取本文件时只执行分配的工作，不再创建下一级总控或其他执行者。以下规则覆盖所有阶段，包括首次盘点、建模、联调、回归、打包和最终交付。

本节规定整个任务怎样接力。第 2 节的“第 0 阶段”指第一次工程盘点，接手时无需反复执行。

#### 0.1　用文件保存可恢复的进度

首次执行时先读工程规则、最新 Git 状态和已有记录。在工程根目录的 `.battle3d-progress/` 中保存以下记录，放在 `Assets` 和 `Library` 之外。仅首次运行且文件不存在时初始化。每次更新先读取最新内容，采用同目录临时文件写完再原子替换，异常退出后保留最近可用版本。

| 文件 | 谁负责写 | 必须能回答的问题 |
|---|---|---|
| `control.json` | 总控 | 当前项目状态是什么？总控、执行者 ID、派工轮次、当前任务 ID、上次检查时间、卡点与重试次数是什么？有定时检查时记录其 ID |
| `tasks.md` | 总控 | 将第 6、7 节及附表拆成有编号、依赖和验收条件的清单。哪些已验证，哪些在做、待做、受阻或需返工？证据在哪里？ |
| `handoff-<轮次>.md` | 当轮执行者 | 最后验证通过的步骤、工作中的文件和资产、最后一次实质进展时间、长任务句柄与日志、失败原因、尝试过的方法、下一条具体动作及预期结果是什么？ |

每个资产、关卡和必要测试均应能定位到具体清单项。开始一项工作时写入计划动作，在耗时编译、Maya 导出、批量导入或构建前保存操作对象、目标路径和可查询的任务标识，返回后立即补记结果。每完成一个可验证步骤、发生错误、准备交接或上下文即将耗尽时更新交接文件。禁止等到会话结束才保存。总控的例行检查时间和执行者的实质进展时间分别记录。

#### 0.2　检查、判断和换人

1. **启动或恢复。** 总控重读控制记录、任务清单、最新交接文件和用户最新指令，查询现有执行者及仍在运行的作业。首次运行直接派工。恢复时先核实已有工作，禁止重新初始化进度或无条件从头开工。
2. **持续检查。** 总控使用 `wait_agent` 等待状态变化，建议每 60 秒超时一次。收到消息、结束或失败事件立即处理，不等满一分钟。每次唤醒使用 `list_agents` 核实执行者是否仍在运行，同时读取最新进度、相关工具作业与日志。总控保持检查循环，不因已派工、收到阶段报告或执行者发了最终答复就结束整个任务。
3. **确认停止。** 若执行者已正常结束、异常退出、失败、达到上下文或运行限制，立即核对实际产物。只要清单里还有可执行项，就在本轮巡检中新建下一名执行者。即使上一名执行者称“已完成”，也要以全项目验收结果为准。总控不等待用户再次催促，不仅留言让旧执行者继续。
4. **排除误判。** 如果仍显示运行中但连续 3 次检查无进展，先用 `send_message` 询问当前动作和阻塞，检查 Unity 编译、测试 ID、Maya 导出、构建日志或进程。长任务在推进时继续等。若再检查 2 次仍无响应且确认卡死，可通过 `interrupt_agent` 停止本任务的旧执行者，确认其停止并核实遗留操作后再换人。不能单凭文件时间或聊天沉默强制终止进程。禁止关闭用户的 Unity、Maya 或其他程序。
5. **一次只交给一人。** 总控在派工前独占更新控制记录，重读旧执行者状态，生成新轮次并标为“交接中”。每轮只创建一个新执行者。记录真实 ID、确认归属后才放行工程写入，随后核对接手回执。创建超时先查询是否已创建，防止重复派工。每次写入工程或调用修改型 MCP 前，执行者核对自己的轮次与当前归属，失去归属立即停止写入。旧执行者退出但构建或导出仍在运行时，新执行者接管查询与验收，禁止重复执行同一操作。
6. **异常恢复。** 前任没有交接记录时，从最近有效记录、Git 差异、未跟踪文件、Unity 场景和控制台、Maya 会话与目标文件恢复现场。若同一问题连续两轮无进展，下一轮改用不同方案，或先处理其他可执行项，保留阻塞项。所有工作都依赖外部条件时写明具体原因、已尝试操作和恢复条件。对可自动恢复的依赖继续低频检查，恢复后立即派工。确需用户决定或授权时只请求必要信息，不用重复创建执行者绕过限制。

#### 0.3　每次新建执行者时发送的指令

> 你是 `game_tower` 固定俯视 3D 改版的第〈轮次〉位执行者，本轮任务是〈任务编号与验收条件〉。重读工程规则、本 Prompt、`.battle3d-progress/control.json`、`tasks.md`、〈上轮交接文件〉与〈证据路径〉，核实最新工程、Unity、Maya 和遗留作业状态。向总控回复接手的任务编号、最后一个可信检查点和下一步动作，然后直接继续工作。已验收且依赖未变的工作直接复用，半成品先检查再补齐。优先执行〈下一条具体动作〉，同步写入本轮交接文件，并将证据和剩余工作报告给总控。不得清空已有进展、自建总控或并发操作同一场景。

派工前填入真实信息。首次派工时写明无上轮记录。总控核实接手回执及首个实际动作，随后继续监控。如果接手者也停止，重新执行第 0.2 节，直至满足下列结束条件。

#### 0.4　结束条件与总控自身中断

- **完成。** 总控逐项核实第 6、7 节的交付物和证据，核对 30 关、750 回合、9 个塔外观、107 个参战怪物外观及必要回归、构建和真机验证。按执行时最新配置修正数量。只有全部必需项通过，或用户明确接受对应范围调整，才标记“已完成”。未测、失败或仍受阻的必需项保持未完成。停止派工，保存最终状态，停用本任务的定时检查并核实，向用户交付结果。
- **用户控制。** 用户明确暂停、取消或停止时立即停止自动接力，通知执行者安全停下，保留进度，停用本任务的定时检查。未经明确恢复指令不得重启。暂时需要用户输入时保留待办和恢复点，不能将其标记为完成。
- **总控恢复。** 主对话运行时持续监控。只有用户同时发送定时检查指令时，才使用本机 `automation_update` 为本对话创建或复用一条心跳检查，写入本文件路径、接力规则和停止条件，核验启用状态并记录 ID。每次唤醒先查用户最新要求和控制记录，恢复总控职责，避免另起一套监控。若跨会话无法查询原执行者，先交叉核对作业状态和最近交接记录，无法确定写入是否安全时仅开展只读检查。若触发器不可用或创建失败，明确报告覆盖范围，继续本轮可执行的工作。单独的 Markdown 无法在总控退出、设备离线或平台服务不可用时自行唤醒。

### 1　改版目标与边界

**玩家打开同一关，仍能用熟悉的手势改变怪物路线。** 开局从固定高位看到有厚度的方格平台、清晰的入口与出口。怪物沿地面转弯，空中单位从上方越过，影子标明投影落点。点格或拖动时能预见改道，选择一座塔能看清真实覆盖范围、等级、攻击方向与目标。第 3 倍速遇到密集波时仍能看出哪条路即将漏怪。

- **已确定**　固定俯视角。棋盘、塔、怪物使用有体积的真实 3D 网格，战斗反馈使用 3D 空间中的网格、粒子、轨迹及地面效果。禁止用面向镜头的整张角色贴图、倾斜旧平面、视频或渲染序列代替主体。UI、文字、图标、局部粒子可继续使用 2D。
- **默认实现建议**　沿用横屏与正交相机。初始俯角 65°（从水平向下量），水平偏航及滚转为 0°，整盘居中。保留已有平移和缩放能力，锁定方向和俯仰，不引入绕转或自由视角。交付时固定一组验证过的角度。所有尺寸、色彩扩展、面数和性能预算以实测修正。
- **保持玩法**　自由布塔、四向 A*、不能完全封路、战斗中改道、地空分流、三类塔各三级、升级与出售、关卡经济、波次、计时、暂停、续玩、当前波与上一波重试、结算与解锁维持现行行为。立体高度服务于辨识和动画。禁止新增高低差判定、分层建造、遮挡伤害、物理命中或重新配平。
- **控制改动**　保留主菜单、选关、图鉴、战斗 HUD、设置、热更新、音频、本地化、存档及测试基础设施。保留可复现的原版用于对照。上线构建不同时加载两套重资产。不要新建独立游戏工程或用演示场景代替原入口。不要升级 Unity、切换渲染管线、安装无关插件或导入外部整包。

### 2　第 0 阶段 · 核对当前工程并建立对照

1. 工作目录应为 `C:\Users\78296\Downloads\_project\game_tower`。读适用的 AGENTS.md 和当前 Git 状态。**每次改动前先读取即将修改的文件、节点、Prefab 或场景的最新内容**，包括未提交改动、关联 `.meta` 和编辑器未保存状态。若期间发生变化，重新比对后再改。保留用户已有差异，避免批量重建、重置或清理。优先用工程文件及专用 MCP。确需 computer-use 时先询问用户，获同意后继续，用户明确允许超过 10 秒无响应时自行接管。
2. Unity MCP 调用 `unity_bridge_ping`、`unity_bridge_mainthread_ping`、`unity_editor_get_state`、`unity_scene_list`、`unity_hierarchy_list`、`unity_console_logs`。必要时通过只读 `unity_eval` 查询 `Application.dataPath`、当前构建目标和脚本宏。编译或重载时等待恢复。确认实例路径，检查场景是否有未保存内容。保留用户场景与当前工作状态。
3. 逐项核实下表。文中 `Scripts/`、`Editor/`、`Tests/` 都相对 `Assets/`。工程变化时以现行源码、序列化引用、运行结果和配置链为准，先更新清单。不要依据历史品牌手册的工程路径、旧版注释或孤立配置字段改架构。

| 检查对象 | 调研时的工程事实 | 实施要求 |
|---|---|---|
| 运行环境 | Unity 2022.3.62f2，Android，Built-in RP，UGUI、TMP，1920×1080 参考画布。`Packages/manifest.json` 引用 HybridCLR v8.14.1、YooAsset 3.0.6 | 复核 `ProjectSettings`、`FTProject.Runtime.asmdef`。运行时代码进原程序集，工具进 Editor 程序集，禁止运行时依赖 UnityEditor |
| 启动 | `EditorBuildSettings.asset` 启用 `Boot.unity`，`Main.unity` 未启用。`AOTAssembly/BootLoader.cs` → `HotUpdateEntry.EnterMainScene` → `ResLoader.LoadSceneAsync("Assets/Scenes/Main.unity")` | 保留真实 Boot 入口。不要为了运行方便将 Main 改成首场景。验证编辑器直进 Main 和 Boot 加载两条路径 |
| Main 场景 | 根节点 `Camera、EventSystem、Launcher、UICanvas、BattleRoot、GameFlow、GameSceneLauncher`。`BattleRoot` 下有 `Background、BoardRoot、PathRoot、TowerRoot、EnemyRoot` | `GameSceneLauncher.Awake` 向 `GameFlowManager` 注入引用。本次场景中 GameFlow 的部分空字段由该流程补齐。核实注入和 `Validate`，避免重复创建管理器 |
| 资源 | Android 宏 `USE_YOOASSET`、`FT_HOTUPDATE`，包 `FreeTower`，`Assets/BundleCollectorSetting.asset` 中 `EnableAddressable=0` | 保留 `ResLoader → ResTable → ResAddress.EditorPath` 和 `Editor/YooAsset/FTBundlePackRule.cs` 的分包关系，验证实际加载路径、大小写、依赖、着色器和构建清单 |
| 配置 | `Luban/Config/Datas/Levels/L01…L30`、`Global.xlsx`、`WaveTuning.xlsx` → `Assets/Gen`、`Assets/ConfigJson` → `Scripts/Data/Configs.cs` | 不手改生成表或生成类。实际地图用 `mapId`，格长用 `Configs.Global.CellSize`，相机由 `GameFlowManager.SetupCamera` 驱动。不要照搬 SceneInfo 的旧相机字段 |
| 现有资产 | `Assets/Prefabs/Tower` 有 9 个塔 Prefab，`Assets/Prefabs/Enemy` 与 `MonsterCatalog.cs` 对应 119 个怪物、16 家族。现有美术主要在 `_UIAssets`、`Art/Generated`，未发现可直接复用的常见 3D 模型源文件 | 先检查最新资源和复用授权。复用原项目角色设计、色板、图标与声音。保留图鉴依赖的头像、旧图集和资源名 |
| 存档 | `Data/LevelLayout.cs` 的 `layout/campaign`、格式版本 1，`Core/Manager/SaveManager.cs` 的 `MaxStars=5` | 隔离测试存档。保留原始进度、累计投资、金币余数、统计、波次历史和结算口径。禁止改为旧手册的三星规则 |

4. 从 `tbsceneinfo.RoundList` 按顺序查 `tbrounddata.EnemyIndexs` → `tbenemylist.EnemyIndexs` → `tbenemydata.id`，按 `resName` 去重并对照 Prefab、图鉴和 `MonsterCatalog`。关内波序与 Round ID 分开记录。根据 `tbtowerinfo` 的 `levelId/type/level` 加载当关塔配置。核查 `tbbulletdata`、`tblevelrules` 与 `tbwavetuning` 的实际使用。输出缺失、重复、大小写冲突、使用关卡与首次出现波次。
5. 先在原版记录 L01、L14、L18、L28、L30 的代表画面、输入操作、路径序列与战斗统计，再改代码。使用 `SaveManager.IsTestStorage` 确认隔离生效。在同一版本配置、操作脚本、时钟步长、倍速、随机条件下建立回放。启动失败时保留日志，独立推进不受阻的资产和测试工作。区分“配置推算”“原版实测”“改版实测”。

### 3　技术路线 · 保留一套逻辑，新增 3D 表现

优先在 `Assets/Scripts/Presentation3D/` 增加职责清晰的投影、战场视图、塔和怪物视图、特效池。下述类名均为建议新增项。现有业务对象拥有唯一的权威状态，视图通过绑定与事件消费它。以关卡为单位选择 2D 或 3D 表现，在开发构建中可切回原版对照。切换时先完整退出关卡再进。首关通过后逐关启用，完成后默认走 3D。

#### 3.1　坐标契约与相机

`Game/Board.cs` 的 `BoardGeometry` 用左上角原点，列向右，行向下。`GameFlowManager.InitLevel` 将整盘中心放在逻辑原点。`BaseEnemy.Position` 与 `BaseTower.Position` 都从 `transform.position` 取 XY。`EnemyGrid`、路径进度、射程、AOE、测试也消费 XY。**不能直接把这些根物体从 (x,y,0) 改成 (x,0,y)**，否则第二个逻辑坐标会丢失。

建议让原逻辑根继续按 XY 移动，在 `BattleRoot` 下增加同级、单位缩放、无旋转的 `Presentation3D`，含 `Board、Paths、Towers、Enemies、Fx、Overlays`。逻辑根与可见模型一对一绑定，视图不继承旧根的镜像、缩放和 Z 轴旋转。3D 模式屏蔽旧 Sprite、方向动画和旧特效，避免隐藏对象仍在逐帧更新。可用精简逻辑 Prefab 保留必要组件、引用和旧快照锚点。禁止两套管理器、重复扣款、重复索敌或双份敌人。

```text
s = Configs.Global.CellSize
origin = (-cols*s/2, rows*s/2)
p = BoardGeometry.CellCenter(row, col, s, origin)
  = origin + ((col+0.5)*s, -(row+0.5)*s)
ToWorld(p, height) = (p.x, height, p.y)
ToLogic(world)     = (world.x, world.z)
Direction(dx, dy)  = (dx, 0, dy)
```

- 统一在 `BattleProjection` 实现正反变换。以上为地表 Y=0、根变换为单位矩阵时的约定。若支持额外根变换，成对使用 `TransformPoint/InverseTransformPoint` 并同步射线平面。所有高度以格长为比例，飞行、起伏和死亡动作只作用于视图。禁止散落硬编码交换 Y/Z 或把已有世界半径再乘一次格长。
- `Camera/CameraController.cs` 保留 `FitBoard、SetDisplayArea` 入口，调整 `Awake、ApplyBoardFit、RefitOnScreenChange、ClampToBoard`、平移、缩放、漏怪震动与坐标换算。相机位于棋盘上方偏 −Z，朝 +Z 俯视，屏幕右方为 +X，上方为 +Z。震动取相机 right/up 小偏移，结束恢复，不能改变俯角或累计漂移。
- 接入 `Core/UI/TacticalForgeLayout.FitBattleDisplay` 与安全区。用棋盘四角、边框、最高塔、飞行物及血条的包围点投影到相机 right/up，求带余量的最大跨度。正交半高至少为 `max(投影宽/(2×aspect×可用宽比例), 投影高/(2×可用高比例))`，再将投影中心对齐 HUD 可用矩形中心。避免对安全区重复扣边。校正近远裁剪面。平移用屏幕前后两点与地表的交点差，缩放围绕触点，保留边界限制。
- `BoardView.ScreenToCell` 与 `TowerPlacement.ScreenToWorld` 共用一条拾取路径。先处理 UI 和手势归属，用 `Camera.ScreenPointToRay` 和地表平面求交，命中点转回 XY 后交给 `BoardGeometry.WorldToCell`。平行、反向、界外与取消均拒绝，松手不得沿用上一个有效格。禁止用旧 `-camera.z` 深度，禁止让角色、塔顶、特效或装饰的碰撞体决定落格。
- 首个自动测试用 L01、格长 1。格 (0,0) 对应 (−6,0,3)，(3,6) 对应 (0,0,0)，入口 (3,0) 对应 (−6,0,0)，出口 (3,12) 对应 (6,0,0)。逐格测试“中心 → 世界 → 屏幕 → 格子”完全一致。补测格线两侧、右下外沿、非单位格长与偏移原点。

#### 3.2　棋盘、路径与布塔交互

| 改造位置 | 必须保留 | 3D 实现和检查点 |
|---|---|---|
| `Game/BoardView.cs、CellView.cs` | `Build/Clear/GetCell/GetView`、`CellData`、SpawnCell、EndCell、高亮接口 | 分离格子数据与 Sprite 初始化。共用地块网格和材质，静态底板可合批，高亮独立。沿用当前 0.94 格的面板占比作为起点。高亮不改变可建性 |
| `Game/BackgroundParallax.cs` 和 Main 的 Background | 保留菜单及原模式背景 | 当前场景 Background 是 SpriteRenderer。检查实际挂载和生成器差异，3D 模式换为棋盘下方的低对比底景，禁止 XY 视差脚本驱动 XZ 场景 |
| `AStarWrapper/AStarManager.cs、AStarWrapper.cs、Point.cs` | 四邻接顺序、Point.Center、临时墙回滚、路径缓存、刷新事件 | 保留 `CurrentPathWorld/PreviewPathWorld` 原有 XY 打包格式。仅在绘制时投影。禁止把原数组原地改成 XZ，禁止换 NavMesh |
| `Game/PathArrowView.cs` | `MapInitFinish、RefreshPathEvent、PreviewPathEvent`，正式路径与试放路径独立，相同路径不重复 | 在地面绘制有方向的短箭头带。正式线与试放线用不同节奏、明暗及形状区分。只在路径变化时更新，调整微小高度或深度偏移消除闪烁 |
| `Tower/TowerPlacement.cs` | 空格点选、选塔、连续预览、取消、失败提示、升级后重选 | 幽灵模型仅表现，不运行塔逻辑、音效或计时。落格、范围圈、预览线与实际建造共用同一坐标。透明或抖动材质单独配置，避免污染实塔共享材质 |
| `UI/HudView.cs、TowerDragButton.cs、TowerBuildMenu.cs、TowerActionMenu.cs` | 点空格开三塔菜单，点 HUD 塔按钮后再选格，长按或移动触发拖建，点已有塔升级、出售确认、详情 | 审核现有 0.25 秒及 30 像素判定。触摸按 fingerId 仲裁，双指缩放、UI 弹窗、点击取消或拖出棋盘均不能误建。保留 PC 鼠标及 Esc/右键行为 |
| `Tower/RangeIndicatorView.cs、SlowAuraView.cs` | `TowerConfig.RadiusWorld` 和光环真实半径 | XZ 地面圆环投影到屏幕自然呈椭圆。修正 `TowerActionMenu.UpdateRangeBackdrop` 以单一直径画正圆的问题，避免 UI 再叠一圈错误范围。菜单锚点取落点或模型锚点，安全区内避让 |

棋盘保持方格。`.` 为可建可走地面，`S/E` 为可走不可建的入口与出口，`#` 为不可走不可建障碍，`X` 为空洞，`P` 为可走不可建装饰。当前战役表只出现 `. S E #`，另外两种通过测试地图覆盖。入口可用外扩的分流光门，出口用内收的防护核心，障碍用有厚度的封闭格，装饰不要制造虚假的挡路感。独立空出生点只显示轻量提示，不能篡改地面格属性。

**预览与落子要分别验证。** `ComputePathWithExtraWall` 只做试算，失败撤销临时墙，预览不能发正式刷新、扣钱、改写路径或让场上敌人改道。最终通过 `TowerManager.TryBuild` 重新检查格位、占用、可达性、资金与资源。成功后沿用 `RequestRefresh、CombatSystem.RerouteEnemiesThrough、ProcessRefresh`。覆盖直接压在怪物所在格、截断其剩余路径、撤掉预览和卖塔恢复通路。升级失败应保留旧塔、返还金币并清掉临时视图。

#### 3.3　战斗与生命周期

1. **时序。** `Game/GameFlowManager.cs` 负责进退关、波次与结算，`Round/WaveManager.cs` 展开出怪时间轴，`Core/Combat/CombatSystem.cs` 按现有顺序推进敌人、更新 `EnemyGrid`、推进塔并处理路径刷新。维持 `Core/GameClock.cs` 的 1×、2×、3×、暂停、后台和手动模拟。视图在逻辑更新后同步。不要用模型帧率、Root Motion、碰撞、粒子回调或动画事件决定移动、伤害、死亡及奖励。
2. **塔。** `Tower/BaseTower.cs` 同时定义 `BaseTower` 与 `TowerManager`。保留 `ConsumeCadence、PickBestTarget、TickSlowAura、Fire、DetonateAt、TryUpgrade、Sell、RefundOf`。当前普通塔为可对空单体，优先选空中目标，再按目标模式排序。火力塔为地面范围伤害，不能波及空中单位。减速塔周期性影响范围内允许的地空目标，弱效果不能延长更强减速。读 `CanAttackAir、AirDamageScale、TargetMode、RadiusWorld、BulletConfig.AoeRadius` 等实际配置，禁止按颜色或模型猜规则。
3. **命中。** 当前 `Fire` 直接结算单体或范围伤害。捕获命中前的目标位置、投影点和表现锚点，用只读事件触发 3D 闪光、短轨迹、冲击环、受击亮边及声音。即使目标本帧死亡并被复用，视觉终点也不得跳到新目标。不要把配置中已有的飞行速度字段转成额外等待时间。保留 `GameAudio` 原有触发，确保音效只播一次。
4. **敌人。** 在 `Enemy/EnemyManager.Spawn`、`BaseEnemy.Init/SetPath/MoveAlongPath/RefreshPath/OnRecycle` 等处接入模型。地面跟随原路径，`IsFlying` 单位由有效 `AirSpawnRow/Col` 或 S 直飞 E，改道不影响飞行。逻辑位置加视觉高度得到飞行模型位置，投影仍在地面。由实际位移转换朝向，零位移保持上一次有效朝向，转弯时只平滑模型角度。保留 `BodyRadius、Scale` 的原业务含义，避免重复应用旧 Prefab 比例或把负 X 翻转传给模型。角色战斗身份来自配置，不能把所有有翼物种设为飞行。
5. **动画与反馈。** 原 `EnemyDirectionalVisual`、`EnemyDirectionalProfile`、`HpBar/Fill`、Sprite 闪白和 `TowerFireFx` 有 2D 依赖。3D 视图单独处理材质受击、行走或飞行、减速、死亡、漏怪与回收，原方向 Animator 不可覆盖 3D Controller。`UI/FloatingTextManager.cs` 当前使用 World Space Canvas，改为统一的屏幕投影层或面向相机的合批文字。血条取 `HpAnchor`，飘字取受击位置，保持水平、可读、节流、非交互。不为每个单位创建独立 Canvas。照顾空中单位与密集敌群，优先显示受伤及濒危单位。
6. **对象池。** 当前 `EnemyManager` 按 `ResName` 分池，构造实参 `prewarm: 0`、`maxSize: 512`。这不是同时在场数。优先让模型与逻辑实例一同复用，或以实例及生成序号明确绑定。复用时重置材质属性、动作时间、朝向、缩放、血条、阴影、闪白、透明度、受击状态、拖尾和粒子。回收时解除订阅并停用。一般死亡按原延时回收，漏怪与强制清场遵守原分支。避免重复 Release、池满后游离对象和跨关累计引用。
7. **重置。** `TeardownLevel` 及 `ApplyWaveCheckpoint` 都要清理旧幽灵、选择、路径预览、投影、飘字和瞬态特效。进关、退出、重开、重试本波、返回上一波、读档均只重建一次视图。确认 `GameFlowManager.InitLevel` 中棋盘构建与存档恢复可能早于新资源预热完成，明确就绪时机。切关时作废旧异步回调，禁止上一关模型晚到后出现在新关。

#### 3.4　旧存档兼容与资源加载

- `LevelLayoutStore` 通过 `row/col/type/level` 还原塔，并保存 `investedGold/hasInvested`、`goldCarry`、HP、波次游标、时间与 `LevelRunMetrics`。保留批量还原免扣款、卖出按投入上限以及旧记录兜底。`GameFlowManager.BuildWaveHistoryContentSignature` 对多张原表做签名。纯外观映射放到单独的表现配置，避免为了换模型改动签名数据。
- `Data/SaveData.cs` 的 `TowerSnapshot` 还保存攻击、搜索、反馈、光环计时及局部姿态。旧塔存在 `barbette/Img_gun/BarrelPoint` 层级，`BaseTower.RestoreCheckpointState` 会对比 `barrelPoseSaved` 和旧节点是否存在。优先保留兼容用空节点与原姿态读写，3D 用 `lastDirection` 等推导自身朝向。旧 XY 姿态禁止直接套到 3D 模型。若引入迁移，写双向测试并保留原记录，不能用删档、跳过合法性校验或升版本清库来解决。
- 推荐将带 3D 视图引用的映射表或映射函数放在 `Presentation3D` 下。`Tower_Normal0` 可映射为 `B3D_Tower_Normal0`，`Enemy_Chicken` 可映射为 `B3D_Enemy_Chicken`。旧逻辑名对配置、存档和图鉴保持稳定。`MonsterCatalog.cs` 为生成文件，禁止直接改名或手改生成内容。通过 `ResTable` 的独立注册方法加入新资源，避免同名、未登记、错误大小写和整套模型随单个公共表被加载。
- 建议 `Assets/Art/Battle3D/{Models,Materials,Textures,Animations,Shaders,Fx}/`、`Assets/Prefabs/Battle3D/{Board,Towers,Enemies,Fx}/`。这两棵父目录已在收集范围内。检查 `FTBundlePackRule.ResolveBundle` 对未登记资源的目录继承和 `misc_` 兜底。按公共棋盘、塔型、敌人家族分包，确认跨包材质复用、Shader 变体及未引用资源情况，不得默认为自动正确归包。
- `GameFlowManager.PreloadLevelResources` 已枚举九塔及当关敌人，`YooAssetResLoader.PreloadCo` 会取得包引用。按当关去重补入 3D 表现键，补齐新资源就绪、失效、退出和释放配对，核对 `ResBundle.Persistent` 与跨关池对象。释放前确保无活跃或缓存实例依赖，防止重复加引用。旧模式不预热整套 3D，3D 模式避免额外加载整套旧动画图集。
- 开发期允许在缺少资源时明确标记占位并报告关卡、逻辑名和路径，进入原模式时整关一致。正式验收要求所有参战键可解析且无占位。缺失关键资源时在进关前报告并安全回退，禁止因漏加载跳过出怪、吞金币或假报胜利。

### 4　美术制作单 · 固定镜头下的科幻微缩战场

先看 `BrandKit/00_Guidelines/BrandGuide_自由人塔防.md`、`Assets/_UIAssets/Tower/{Normal,Power,retard}`、`_UIAssets/Monsters/<家族>/<名称>`、`_UIAssets/UI/TacticalForge/Portraits`、`Art/Generated` 与对应 Prefab。以原画的剪影、脸部和主色识别角色。让带少量磨边的深色机械平台与圆润、夸张的动物群形成前后层次。每个模型在最终相机下检查顶面、斜侧面、转角、轮廓及动作，禁止仅凭 Maya 近景通过。

**视觉层次。** 背景用深空蓝黑 `#080B12`，地面为低对比钢灰，方格接缝细且稳定。科技青 `#35E0FF` 标示能源和可交互点，冰蓝 `#7DE8FF` 用于减速，金 `#FFC94D` 用于等级与选择，橙 `#FF7A29` 表达范围爆发，红 `#FF4D5E` 表达危险。可建用绿色边角和加号，禁建用红叉和断线，选中用金色轮廓。品牌六边形只作装饰。灯光建议一盏倾斜主光、环境填充、少量自发光、地面接触阴影。普通小怪优先廉价投影，避免每个单位都投实时阴影。光晕不能吞没路标或血条。

#### 4.1　棋盘与塔

先做 1 格标尺、普通面板、边条、角件、底座侧壁、入口、出口、障碍、空洞边、装饰格、独立空中出生提示。地表顶面 Y=0，厚度向下生长，模块按格拼接。关卡由原始字符表自动装配，不手摆 30 套场景。控制投影遮挡，最高装饰集中在外沿，紧邻地图边缘不得截断首末格。

塔基建议占 0.72–0.86 格，主体高 0.55–0.90 格。等级由顶视轮廓、模块数量和灯带共同表达，同类可共用母版、UV 与材质。每级有明确 Prefab 映射，避免仅靠放大。以下为原有逻辑名与建议造型。

| 资源键 | 一级 | 二级 | 三级 | 反馈 |
|---|---|---|---|---|
| `Tower_Normal0/1/2` | 交叉四足、铜环、单个红色发光头 | 双联金色模块、加宽环座 | 双联深红模块、分段外框和三枚顶灯 | 快速转向，短促亮点与细能量线，向空中目标连接到正确高度 |
| `Tower_Power0/1/2` | 低矮深灰方座、橙色核心 | 增加两侧装甲与铜色环带 | 外围四角立柱、强化核心和分层顶盖 | 蓄亮与瞬时地面冲击环，读得出范围，不让空中怪出现受击假象 |
| `Tower_Retard0/1/2` | 八边座、悬浮单晶 | 主晶旁增加小晶簇和内环 | 多切面高亮晶簇、分段外环 | 按现有脉冲节奏扩散冰蓝波纹，持续显示克制的地面边界 |

运行时建议以 `Root → Base、YawPivot、FxOrigin、UiAnchor` 表达锚点，减速塔另设 `CrystalPivot、AuraOrigin`。根枢轴为格心地面，旋转件枢轴对准自身中心。Unity 可见模型局部 +Z 为正面，用 `LookRotation` 或等效方式从逻辑方向求 Y 轴旋转，保留原转速语义。活动件层级与模型网格解耦，Unity Prefab 显式绑定并校验，禁止运行时按每帧字符串查找。

#### 4.2　首关六种怪物

普通地面主体初始目标宽约 0.35–0.58 格，重点怪允许扩大至约 0.75 格。飞行投影与实体分离，起始悬高可试 0.65–0.9 格，检查跨越塔时的遮挡。尺寸针对最终屏幕效果，只校准一次。造型共有 `Root / Visual / HitAnchor / HpAnchor / ShadowAnchor`，根位于足底投影中心，动画只作用于可见子层。

| 资源键 | L01 首次出现 | 模型特征与动作 |
|---|---:|---|
| `Enemy_Chicken` | 第 1 波 | 对照奶白褐斑圆身体、大眼、黄色冠与橙脚。顶视可见鸡冠和翅尖，迈步交替、轻点头 |
| `Enemy_Larva` | 第 3 波 | 金褐色圆节与浅色斑，头尾有明确大小差。沿脊柱依次收伸，不能整块滑动 |
| `Enemy_Crawler` | 第 5 波 | 与 Larva 共用分节结构，改用深色厚甲与浅色背刺，转角时保持头尾可辨 |
| `Enemy_Bat` | 第 5 波 | 棕色膜翼、大耳与浅色小脸。双翼错开身体轮廓，振翅、轻微起伏，地面投影与真实路线一致 |
| `Enemy_Scarab` | 第 11 波 | 明亮橙眼、深棕甲壳、多足分组运动。密集出现时通过背甲和足部节奏与幼虫区分 |
| `Enemy_Rat` | 第 25 波 | 灰褐毛束、大圆耳、尖鼻、细长尾。低姿态跑动，尾部延迟跟随，避免穿过自身或长时间侵入邻格 |

完整战役按附表覆盖全部参战键。按身体结构共享拓扑、骨架、动作和材质图集，可用换装、不同头部、背甲、配色、轮廓及饰件制作变体。`MonsterCatalog.Families` 可用于核对资源包。骨架按解剖结构分组，例如 Rats 家族中的 Ghost、FlyingDemon 需独立运动方案。`IsFlying`、首领标识和奖励都以实际配置为准。每个外观记录原始参考、复用来源、模型版本及区分特征。

#### 4.3　特效和动作

- 必备反馈包括建造落位、升级、出售、选中、禁建、路径试算、攻击、命中、范围爆发、减速脉冲、受击、击杀、漏怪、出生与出口。使用地面网格环、短轨迹、少量粒子和对象池。不同层的环和路标使用受控深度偏移。峰值时先削减重复粒子、阴影和装饰，不丢失关键规则提示。
- 每种身体结构至少有待机、移动或飞行、受击、死亡和回收复位方案。小单位可用简化骨骼、部件动画或着色器，动作循环无跳变。动画与粒子只应用一次倍速，暂停冻结，恢复不补播。禁用 Root Motion。损伤、减速和死亡可以叠加显示，结束后要彻底恢复。
- 一次攻击只走原有事件链。视图可以合并重复视觉反馈但不能改变命中计数。短时特效有并发上限和超限降级，血条、投影及路径不能因画面繁忙失效。用运动中的真机尺寸画面检查表现。

### 5　Maya MCP 制作与 Unity 交付

**先隔离场景。** 调研时本机 Maya 2025 可查询，打开的是其他工程的文件。执行时必须重新确认。禁止将其修改、清空、另存为本项目、从中导出或借用模型。优先使用独立的目标工程 Maya 会话或确认空白的专用实例，准确限定 `instance_id`。如果无法安全区分实例，先继续 Unity 白盒和测试工作，报告缺少的条件。不要强制关闭或覆盖用户场景。

1. 读取本机 `maya-mcp/SKILL.md`。内容生产前按网关要求读取 `gateway://docs/agent-workflows`，对工程既有资源、可用插件和可复用资产做有限检索，记录授权、输出权、格式兼容性及真实 MCP 验证结果。没有适配资源时说明原因，据原画原创建模。不要擅自把工程文件外传。
2. 调用 `search({dcc_type:"maya",query:"get_session_info"})`，匹配 `maya_scene__get_session_info`，将返回的完整 `tool_slug` 交给 `call` 且 `arguments` 为空对象。检查嵌套返回的 `success/error/isError` 及 `context.scene_file、scene_modified、up_axis、maya_version`。重启后重新搜索，禁止写死实例前缀。
3. 限定实例，按需要用 `search(kind="skill") → load_skill → search(kind="tool")`，跟随 `next_step`，用 `describe` 或现行 schema 确认参数。优先 `maya-scene、maya-primitives、maya-mesh-ops、maya-uv-ops、maya-materials、maya-rigging、maya-animation、maya-scene-audit、maya-geometry`。本机 Maya MCP 配置禁用任意脚本执行，使用已注册专用能力。不要更改权限或额外开放端口。写入前核对完整 DAG 路径和选择，超时先回读，避免重复生成。
4. **先走通一轮。** 制作带方向标志的 1 米校准块、普通地块、`Tower_Normal0`、`Enemy_Chicken`。确认场景单位和 Y-up，以 Maya 厘米制时 100 cm 对应 Unity 1 单位、当前格长 1 为起点。以导入后 Renderer.bounds、方向标志、脚底高度和实际画面验收。修正统一导出或导入预设，禁止每个 Prefab 手工补负缩放或重复 0.01 缩放。
5. **源文件与网格。** 建议将 `ArtSource/Battle3D/<类别>/<资产名>/v001/` 放在工程根目录、Assets 之外，保存分版本 `.ma`、导出记录、预览与源贴图。逐件检查变换、枢轴、层级、重复名、法线、硬软边、非流形、退化面、UV 接缝、图集边距、蒙皮权重与动作范围。保留可编辑母版，对导出副本清理。绑定后避免直接冻结骨骼变换。Unity 内保持稳定导入路径和 GUID，避免每版增加一套重复资源。
6. **导出。** 按 `maya_scene__save_scene` 现行签名保存专用源场景。确认需要导出的完整根、网格和必要骨架，回读选区再调用 `maya_geometry__export_fbx`。调研时该工具默认整场导出、烘焙动画并带相机和灯光。以下是静态件的 `arguments` 示例，实际调用前换成已核对的新绝对路径，并以当前 `describe` 为准。

```json
{
  "path": "<专用导出目录>/B3D_Tile_Ground.fbx",
  "selected_only": true,
  "up_axis": "y",
  "bake_animation": false,
  "cameras": false,
  "lights": false,
  "constraints": false,
  "embed_media": false,
  "smoothing_groups": true,
  "triangulate": true
}
```

7. 动画件包含所需变形骨架，按动作表设置 `bake_animation、start_frame、end_frame、step`。记录真实帧率、片段名称和起止帧，检查约束烘焙结果。导出后确认文件非空、节点清单无夹带、动作可复现。动态模型不得因层级优化丢失挂点。单个动作失败时保留源文件与诊断，继续独立资产。
8. **Unity 回读。** 核对目标路径最新版本，导入 FBX 和贴图，配置静态件无动画、非人形怪物按需要用 Generic 或部件动画，核查法线、切线、压缩、材质槽、轴向与循环。用 Built-in 兼容材质重建外观，优先共享材质与图集。组装 Unity Prefab，绑定锚点、模型和动画，验证存盘后重新加载仍无丢失引用。Maya 视窗好看不能代替游戏相机和 Android 画面验收。

**每个资产交付记录**　原逻辑名、家族、使用关卡、母版或变体、Maya 源文件及版本、FBX 路径、Unity GUID 和 Prefab、实际尺寸与枢轴、三角面数、骨骼数、材质槽、纹理与压缩、动作片段、资源包、截图、验证结果及待修项。首轮四件走通后再批量扩展。

### 6　按阶段推进与验收

每阶段先读最新状态，完成一个可运行增量，编译、回读、测试、留证，再推进下一阶段。不要只交规划、建模脚本或截图。首关完成后记录一个可回退的交付点，不需要为常规步骤等待新批准。出现失败先修复或隔离原因，独立工作继续，最后逐项标出尚未验证的内容。

| 阶段 | 交付物 | 通过条件 |
|---|---|---|
| 0　原版对照 | 工程与资源盘点、隔离存档、操作序列、基线截图与结果 | 明确原有失败和当前差异，能重复进入并退出同一测试关 |
| 1　可玩白盒 | 固定相机、地块和路标、投影与点选、三塔占位、地空怪、功能开关 | L01 从原入口进入，可建、改道、升级、出售、重试。L14 验证障碍，L28 验证独立空中入口。回到 2D 后原操作仍可用 |
| 2　首关成品 | Maya 样件往返通过，三类塔共九个等级外观、六种 L01 敌人、棋盘、动作、音画反馈、HUD 和预览图 | L01 真实 25 波覆盖，胜负与续玩可回放。附关键画面、与基线对比及资源清单，主体无白盒占位 |
| 3　全关迁移 | 按附表补齐其余 101 个参战外观键，复用同名资产，批量审查 30 关和 750 回合配置 | 每关可加载、开始和退出。全部引用可解析，特例关和高压波有渲染证据，12 个未参战项保留原引用并单列 |
| 4　交付验证 | 自动测试、隔离回放、打包加载、移动端采样、清理与回退说明 | 真实 Boot 路径可进可玩，必要结果可复查。无目标真机或构建依赖时明确缺口，不声称已完成真机验收 |

#### 6.1　测试清单

- **逻辑回归。** 查阅并运行 `Tests/BalanceCombat` 下的 `PlacementPathPreviewTests、CombatTargetingAndSlowTests、TowerCadenceTests、WaveRestartCheckpointTests、WaveHistoryPersistenceTests`，同时跑 `Tests/BalanceRating` 现有持久化测试。可用 `unity_test_list → unity_test_run → unity_test_get_results`，等待结束并保存失败堆栈。补充格子投影、触摸、空地混合、模型池、资源键完整性、旧存档兼容的 EditMode 或 PlayMode 测试。保留原断言，不得通过删测试或跳过校验实现通过。
- **相同输入对照。** 利用 `Editor/Balance/BalancePlayModeVerifier.cs` 的隔离回放及 `GameClock.BeginManualSimulation/StepManualFrame`。固定操作次序，在同一倍速、同一步长分别回放改造前后，核对每波路径、建造结果、塔等级与投入、预期和成功生成数、击杀、漏怪、首领漏怪、金币及余数、HP、计时、自动下一波、胜负、最高星及解锁。离散值相同，浮点误差提前声明容差并报告最大差值。发现分叉时定位首次不同的逻辑帧。不同倍速各自与原版对应倍速对照。
- **测试工具适配。** `Editor/Balance/IsolatedBalancePresentation.cs` 经反射处理旧 Sprite 字段并关闭相机与 Canvas。检查旧字段及新视图的禁用路径，不让反射失效或把去掉显示的模拟速度当渲染帧率。`Editor/LevelPreviewCapture.cs` 目前按 XY 正交相机、SpriteRenderer 及 1024×576 输出检查。迁移为复用 3D 棋盘和同款镜头的隔离拍摄，保留 `Core/Res/LevelPreviewCatalog.cs` 路径与 Sprite 导入契约。重验 30 张选关图、`LevelPreviewVerifier`、`LevelMapPreviewGraphic`、怪物图鉴与塔图鉴。检查 `SceneMainBuilder、BattlePrefabBuilder、MonsterPrefabBuilder、TowerPrefabConverter、EnemyDirectionPrefabBuilder` 等工具的写入范围，防止下次生成覆盖 3D 内容。
- **首关实操。** 初始配置 L01 为 100 金、10 HP。新开局在可建位置各放 1 座一级普通塔和火力塔，按当前 32+44 费用应余 24 金。再试一级减速塔（30 金）应拒绝且不扣款。另开隔离测试，在主路中间 (3,6) 预览再落塔，确认正式路线等于预览。第三组覆盖阻断唯一通路、升级三档、满级、金币不足、出售取消与确认。不同用例独立复位，禁止靠改正式配置凑条件。
- **波次抽查。** L01 第 1 波 31 只 Chicken。第 3 波加入 Larva。第 5 波 118 Chicken、63 Larva、42 Crawler、8 Bat，共 231。第 11 波首见 Scarab。第 25 波 Round ID 405，共 726，其中 83 Bat、13 Rat。按原始数据核对整波生成，若玩家提前失败需单列中途停止。L18 的飞行入口为 (0,0)，L28 为 (0,16)，L30 第 25 波包含 FlyingDemon。检查转角、飞越、改道和出口叠在边缘时的可读性。
- **兼容与清场。** 用隔离副本加载改版前已建九种等级塔的阵型数据和波次历史，执行继续、返回上一波、重试当前波、退出再进、重开和通关结算。验证没有重复金钱或重复结算。连续 10 次切换不同关卡并检查隐藏模型、池容量、特效、材质实例、事件订阅、句柄、引用计数及内存趋势。
- **实际画面。** 至少测 16:9、约 20:9、4:3 横屏和异形安全区。用 Unity MCP 的 `unity_capture_game_view` 或可靠渲染输出记录同一画面的原版与新版。每组覆盖全盘、边缘点击、合法与非法拖建、三塔三级同框、地空混战、受击与光环、暂停恢复、重试及结算。检查顶行不被 HUD 遮挡，前排塔不遮住后排落点，血条、文字和菜单不互相压盖。
- **构建。** 验证编辑器模拟包与实际 `FreeTower` 构建、HybridCLR 加载、Boot → Main、进关、回菜单、再进关。单独检查丢失脚本、粉色材质、Shader 变体、贴图格式、包体增量和依赖。构建输出先放隔离目录，禁止覆盖正在使用的发布包、连接发布渠道或擅自上传资源。

#### 6.2　移动端预算与性能证据

工程 `AOTAssembly/FrameRatePolicy.cs` 目标为 60 FPS，每帧约 16.7 ms。以下是第一轮制作预算，必须通过实际采样修正。普通小怪建议 400–1,200 三角面，特殊大体型 1,500–3,000，塔 800–2,500，普通格面 12–80。常用模型尽量一个材质槽，优先共享 512–1024 图集。常见小怪使用简化动画，避免透明体大面积重叠。优先优化密集角色和特效，禁止牺牲游戏判定或偷偷减少出怪。

用同一设备、分辨率、画质与回放，分别采集待机、L01 第 5 波、L01 和 L30 第 25 波、3× 密集波及跨关清场。每个样本记录设备、构建类型、采样时长、峰值在场数、CPU/GPU 帧时间中位数及 P95、帧率、批次、SetPass、可见三角面、GC Alloc、峰值内存、切关后残留与加载时间。密集波截取峰值前后，避免把加载或暂停时间混进战斗平均值。先比较原版，再决定影子质量、模型简化和粒子上限。目标为平稳 60 FPS，稳态新表现代码避免每帧托管分配。没有实测值的项标“未测”并注明具体原因。

### 7　最终交付与回退

1. 交付能在当前工程内运行的代码、场景接线、Prefab、材质、动作、模型、各自的 `.meta` 和可编辑 Maya 源文件。列出新增和修改路径、原因及对现有工具的影响。保留原关卡、音频、本地化和图鉴依赖。不要替用户提交或推送。
2. 提供一页运行说明，含从 Boot 到首关的操作、测试存档进入与退出、3D 模式开关位置、如何无损返回原版、Maya 单件重新导出与 Unity 复验步骤。回退时不改玩家数据，验证原版加载和重试正常。
3. 提供资源对应表和测试报告，明确已完成的关卡、塔与敌人覆盖数、复用关系、截图和性能数据。每条结果给出通过、失败或未测及证据路径。按“首关是否可玩、全战役是否覆盖、真机是否通过”分别报告，不得用第一阶段替代整体完成。
4. 按第 0 节持续保存进度和交接记录。每轮结束时总控核实最新交付物、更新清单并接续未完成项。若发现本附表与当前工程不同，列出差异和重新生成依据，不改动正式数据去迎合表格。

### 附表 A　逐关模型与地图核对清单

调研基线为 30 关 × 25 回合，共 750 回合，其中普通 600、困难 150。共有 270 条塔配置、9 个塔外观键，3,180 条敌人配置对应 107 个参战外观键，含 8 个飞行外观键。当前每关 5 个地面外观、1 个空中外观。表中省略 `Enemy_` 前缀，名称大小写必须保留。尺寸为列×行，坐标为从 0 开始的 (行,列)，空中入口为 S 表示沿用地面起点。末波列为第 25 波的 Round ID，不能用关号推算。

| 关卡 | 尺寸 | 障碍数 | 空中入口 | 地面模型 | 空中模型 | 末波 ID |
|---|---:|---:|---|---|---|---:|
| L01 | 13×7 | 0 | S | Chicken、Larva、Crawler、Scarab、Rat | Bat | 405 |
| L02 | 16×9 | 0 | S | Chick、Caterpillar、Hen、PurpleScarab、Pig | EvilEye | 2405 |
| L03 | 17×9 | 0 | S | Duck、MeatBug、Goose、Ox、Bull | MohawkBat | 415 |
| L04 | 16×9 | 0 | S | Rooster、CaveCaterpillar、Turkey、Cow、Bear | DreadEye | 420 |
| L05 | 17×9 | 0 | S | Larva、Bunny、DarkBunny、Ram、Wolf | Wasp | 425 |
| L06 | 16×9 | 0 | S | Chick、Piggy、Hog、Boar、RoyalBoar | Bat | 430 |
| L07 | 16×9 | 0 | S | Rat、MeatBug、CaveRat、Porcupine、RatKing | Ghost | 435 |
| L08 | 16×9 | 0 | S | Caterpillar、Pug、Husky、Watchdog、Cerberus | MosquitoParasite | 440 |
| L09 | 16×9 | 0 | S | Larva、Sheep、Goat、Burro、Horse | EvilEye | 445 |
| L10 | 16×9 | 0 | S | Crawler、GreenParasite、FancyParasite、IceParasite、VolcanoParasite | Wasp | 450 |
| L11 | 16×9 | 0 | S | Chicken、Monkey、Pony、Donkey、Ogre | MohawkBat | 455 |
| L12 | 16×9 | 0 | S | Hen、SlugQueen、Gobbler、ForestTurkey、Troll | DreadEye | 460 |
| L13 | 16×9 | 0 | S | Larva、CaveRat、CrystalLizard、InfectedRat、Juggernaut | FlyingDemon | 465 |
| L14 | 17×9 | 3 | S | CaveCaterpillar、Swine、Porky、MinerBoar、PirateBoar | Bat | 470 |
| L15 | 16×9 | 3 | S | Crawler、Wolf、WolfHound、Warg、Tiger | EvilEye | 475 |
| L16 | 16×9 | 2 | S | Larva、Panther、Lion、SabretoothTiger、BattlePanther | Wasp | 480 |
| L17 | 17×9 | 3 | S | Scarab、Caterpillar、PurpleScarab、ScarabMounted、BugQueen | MosquitoParasite | 485 |
| L18 | 17×9 | 3 | 0,0 | Chick、Ox、Cow、Sheep、BullMounted | MohawkBat | 490 |
| L19 | 16×9 | 3 | S | Pig、MeatBug、Hog、BlackBoar、Butcher | Ghost | 495 |
| L20 | 17×9 | 1 | 0,0 | Larva、Husky、Watchdog、BlackWolf、Nightmare | DreadEye | 500 |
| L21 | 17×9 | 3 | 0,0 | Crawler、Bunny、DarkBunny、Porcupine、Mimic | Bat | 525 |
| L22 | 17×9 | 3 | 0,0 | Rat、CaveRat、SlugQueen、BlueScorpion、RedScorpion | FlyingDemon | 550 |
| L23 | 17×9 | 0 | 0,0 | Chick、WinterWolfTypeA、WinterWolfTypeB、WinterBoar、WinterOgre | EvilEye | 575 |
| L24 | 17×9 | 3 | S | Larva、IceParasite、MechanicalParasiteTypeA、MechanicalParasiteTypeB、Dreadnought | Wasp | 600 |
| L25 | 17×9 | 4 | S | Caterpillar、Turkey、Goat、WildRooster、BearMounted | MosquitoParasite | 625 |
| L26 | 17×9 | 4 | S | MeatBug、PossessedRat、PossessedWatchdog、PossessedBlackBoar、PossessedBlackBear | Ghost | 650 |
| L27 | 17×9 | 2 | S | Chicken、Horse、Pony、Donkey、Maneater | MohawkBat | 675 |
| L28 | 17×9 | 0 | 0,16 | CaveCaterpillar、Monkey、Mimic、MimicChest、Punisher | DreadEye | 700 |
| L29 | 17×9 | 0 | 0,0 | Larva、WhiteWolf、WinterWarg、WinterBear、Cannibal | Bat | 725 |
| L30 | 17×9 | 3 | S | SlugQueen、Drake、AdvancedHen、MossQueen、Zombie | FlyingDemon | 750 |

### 附表 B　按家族核对生产范围

以下为参战资源的现有家族。建议优先制作首关六种，再补能覆盖高频波次和不同身体结构的母版，随后按关卡完成变体。每个参战键都要有可区分的外观与验证结果。107 个键可以共享合适的网格、材质和动画，不能将它们全部指向同一占位模型。

| MonsterCatalog 家族 | 参战数 | 需有 3D 映射的名称 |
|---|---:|---|
| Apes | 1 | Monkey |
| Bats | 4 | Bat、DreadEye、EvilEye、MohawkBat |
| Birds | 12 | AdvancedHen、Chick、Chicken、Drake、Duck、ForestTurkey、Gobbler、Goose、Hen、Rooster、Turkey、WildRooster |
| Bunnies | 2 | Bunny、DarkBunny |
| Cattle | 8 | Bull、Burro、Cow、Donkey、Goat、Ox、Ram、Sheep |
| Dogs | 17 | Bear、BlackWolf、Cerberus、Husky、Nightmare、PossessedBlackBear、PossessedWatchdog、Pug、Warg、Watchdog、WhiteWolf、WinterBear、WinterWarg、WinterWolfTypeA、WinterWolfTypeB、Wolf、WolfHound |
| Felines | 5 | BattlePanther、Lion、Panther、SabretoothTiger、Tiger |
| Giants | 10 | Butcher、Cannibal、Dreadnought、Juggernaut、Maneater、Ogre、Punisher、Troll、WinterOgre、Zombie |
| Horses | 2 | Horse、Pony |
| Inanimate | 2 | Mimic、MimicChest |
| Insects | 11 | BugQueen、Caterpillar、CaveCaterpillar、Crawler、Larva、MeatBug、MossQueen、PurpleScarab、Scarab、SlugQueen、Wasp |
| Mounts | 3 | BearMounted、BullMounted、ScarabMounted |
| Parasites | 7 | FancyParasite、GreenParasite、IceParasite、MechanicalParasiteTypeA、MechanicalParasiteTypeB、MosquitoParasite、VolcanoParasite |
| Pigs | 12 | BlackBoar、Boar、Hog、MinerBoar、Pig、Piggy、PirateBoar、Porky、PossessedBlackBoar、RoyalBoar、Swine、WinterBoar |
| Rats | 9 | CaveRat、CrystalLizard、FlyingDemon、Ghost、InfectedRat、Porcupine、PossessedRat、Rat、RatKing |
| Scorpions | 2 | BlueScorpion、RedScorpion |

**其余 12 个现有 Prefab**　BlackBear、BoarMounted、BullyRooster、GreenScorpion、LittleBunny、MossQueenMounted、PossessedWarg、PossessedWolf、ShardLizard、TreasureChest、WildGoat、WolfMounfed。当前战役表未引用。保留文件和原始拼写，尤其 `WolfMounfed`。若新关卡、工具或其他运行路径开始使用，应重新纳入制作清单。

**开始执行**　主对话先按第 0 节建立或恢复监控与接力。执行者从首个未验收且可执行的步骤继续，依次完成首关与全战役。总控核实全部必需项后再结束任务。
