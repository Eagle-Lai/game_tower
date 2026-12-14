# 自由人塔防 · 固定俯视 3D 验收记录

> 以下为固定俯视 3D 改版阶段的历史验收记录。当前工程使用松风别苑界面和 v003 塔兽模型。查看[游戏内画面与图标](../ArtSource/UI/Songfeng/Review.html)、[最新测试记录](../ArtSource/UI/Songfeng/checks.json)与[启动说明](RUN.md)。

[运行及回退](RUN.md)　[画面对照](index.html)　[首关通关记录](L01.html)　[模型图鉴](../ArtSource/Battle3D/Gallery.html)　[分项台账](tasks.md)

**首关可玩并通关。** 1、2、3 倍均完成 2D 和 3D 的隔离对照。全部 30 关已实测加载、开波、退关及选关预览。750 回合完成配置核验，全战役没有逐波手动通关。Android 资源包与热更新程序集编译通过。真机性能、实际触屏和 HybridCLR 播放器加载未验证。


## 首关实战

[逐波查看阵型与购买时机](L01.html) · [99 步输入](L01-p31.json) · [完整记录第 2 局](r3-p30-31/unity-results.json) · [首轮失败记录](r3-pilot/unity-results.json)

首轮按初始方案在第 11 波失败，381 只中实际生成 352 只，生命已归零。未将中断计作通过。后续仅调整建造位置和升级顺序。最后以正式 D04 数值、初始 100 金和 10 生命，调用真实购买与升级入口。共建造 33 座、升级 66 次，实际花费 3,858 金。操作队列中波号是最早可执行的波次，资金不足时等待，跨波保留顺序。没有补款、修改关卡或启用胜负覆盖。

全程 25 波共 10,236 只，10,233 击杀、3 漏过、0 首领漏过。第 24 波漏 1 只蝙蝠，第 25 波漏 2 只鼠。结余 276 金，余数 0.975494384765625，剩 5/10 HP。第 23 波峰值最高，同时在场 110 只。正式五星结算后 L02 从未解锁变为已解锁。对同一局重复提交，通关次数维持 1，最高星和纪录没有重复增加。

| 波序 | 回合 ID | 整波结果 | 特例 |
|---|---:|---|---|
| 1 | 1 | 31 / 31 | 全部 Chicken |
| 3 | 3 | 43 / 43 | 首次出现 12 Larva |
| 5 | 5 | 231 / 231 | 118 Chicken、63 Larva、42 Crawler、8 Bat |
| 11 | 11 | 381 / 381 | 首次出现 38 Scarab |
| 25 | 405 | 726 / 726 | 277 Chicken、164 Larva、101 Crawler、88 Scarab、83 Bat、13 Rat |

任务书所列五个波次及另外 20 波均逐 ID 对过出场结果。逐波表的阵型以开波前交易完成后的快照为准，包含后续本波中途操作的记录。操作列表实际时刻与余额来自 Unity，离线筛选只用于选出待测顺序。

## 同一输入的完整对照

使用现有 BalancePlayModeVerifier 在编辑器手动仿真，固定 D04、随机种子 731 和游戏时间步长 1/60 秒。六局全部开启实际相机，各局使用不同的测试存档。全部回放从初始关卡开始，没有从后段续接。完整对照的 2D 为同一改版工程中的保留路径。改造之前拍摄及记录的短回放另列在下表。

| 倍速 | 2D 和 3D 结果 | 逐项比较 | 最大绝对差 | 首个分叉 |
|---|---|---:|---:|---|
| 1 倍 | 均为 25 波、5 星 | 163,058 项 | 0 | 无 |
| 2 倍 | 均为 25 波、5 星 | 163,058 项 | 0 | 无 |
| 3 倍 | 均为 25 波、5 星 | 163,058 项 | 0 | 无 |

每局 141,562 步，短测及完整比较的浮点容差均预设为 0.00001。按步号核对建造、升级、投资、路径、开波状态、自动开波计时、各敌人结果、血量、金币及零头、星级、解锁和重复提交。仅将全局递增的敌人序号归一至本局首个序号，排除每局随机生成的运行 ID、测试存储路径、视图专属元数据和机器运行耗时。未将关卡时长或每步计算耗时换算成渲染帧率。

- [回放请求](r3-matrix.json)、[六局原始数据](r3-matrix/unity-results.json)、[对照结果](r3-compare.json)和[比较器](r3-compare.cjs)。同一工作区中运行 `node .battle3d-progress/r3-compare.cjs r3-matrix` 可从留存输入和结果重算。
- `python -B .battle3d-progress/verify_evidence.py` 在本工程复查配置、资产指纹、关卡、六局数据和隔离包。仅验证已有证据，重新实跑请按[运行说明](RUN.md)使用隔离存档。
- 首轮 3 倍速回放有两处 HUD 同步问题。手动设速时屏幕显示 ×1，自动开波后按钮仍显示下一波。游戏时钟和探针均记录为实际 3 倍。密集区还出现数字叠压，[第 5 波](r3-matrix/run0-L1-W5-step8870.png) 和 [第 25 波](r3-matrix/run0-L1-W25-step140035.png) 保留为返工前的画面。


## 压力波与切关

- **L30 末波通过指定波次验证。** 从隔离测试阵型还原 75 座塔，直接由 WaveManager 运行第 25 波 Round ID 750，3 倍、11,289 步。2D 与 3D 都实际生成并消灭 726 只，含 277 Drake、164 SlugQueen、101 AdvancedHen、88 MossQueen、83 FlyingDemon 和 13 Zombie。峰值 53 只，在第 4,371 步，空中峰值 11。没有模拟前 24 波胜利，通关进度和星级仍为 0，这套测试阵型不代表可用正式收入购买。[2D 记录](r3-l30-2D/result.json) · [3D 记录](r3-l30-3D/result.json) · [实拍](r3-l30-3D/wave750-4371.png)
- **旧阵型续玩通过。** 从 2D 的九个等级外观进入第 2 波，开波 198 金。推进到 212 金后，3D 继续从同一个 198 金检查点开始。相同步骤得到 212 金。连续两次重试均恢复 198 金，上一波和重进均为 100 金，重开为 0 塔、100 金。[历史测试](r3-history/result.json) · [操作方法](r3-manual.json)
- **禁渲染连续验证已修复。** 旧工具在第一轮关闭相机后没有恢复，下一局无法从 Camera.main 建立 3D 视图。现在按局复位已启用的相机和 Canvas，保留旧快照局部姿态节点。两局均正确进入指定视图再抑制渲染，31 只生成后自然失败，退出未解锁。已改用原倍速事件同步回放标签。[失败](r3-suppression-pre/failure.txt) · [复验](r3-suppression-post/unity-results.json) · [3 倍速](r3-speed-event/run0-L1-W1-step504.png)
- **切换 10 关。** 初次混合会话每关退出后 3D 句柄、模型、覆盖层材质、网格、飘字和池计数均回到 0，事件监听数从 69 恢复为 42。首末关退出的编辑器已分配内存从 360,855,274 到 367,811,746 字节。该批次的旧 2D 预热包引用未回收，两个 2D 关卡后包记录从 9 到 17。下文记录复查处理。[10 次切换](r3-cleanup/result.json) · [第 30 关退出](r3-l30-cleanup.json)

独立打开默认 3D 的隔离会话，按 L01、14、18、28、30、08、22、23、24、26 连续测试。各次退出只保留 config 的 1 个包引用，前两次总句柄为 70，之后为 69。已分配内存首末值 397,241,029 和 393,551,509 字节。重试下一帧 91 地块和 9 座塔可见，池内隐藏怪与逻辑池数量一致。[纯 3D 切关](r3-cleanroom/result.json) · [跨帧复查](r3-history-frames/result.json)


## 第 4 轮修复与复查

3D 伤害文字在共享画布上按投影位置避开相邻数字，过滤重复显示，提高清晰度。计时取游戏时钟。开波提示移入安全区内的顶部留白。开波时 HUD 按真实状态同步倍速与按钮。3D 视图关闭时清理附加材质。高密度下多个实体沿同一条路径前进，轮廓可能互相遮挡，未修改碰撞或出怪间隔。

使用原计划和随机种子重放三倍速。第一轮 [两局](r4-matrix/unity-results.json) 及加描边后 [两局](r4-contrast/unity-results.json) 均通关。每组比较 163,058 项，最大差值 0，无分叉。对照 [首次结果](r4-compare.json) 与 [描边后](r4-compare-contrast.json)。下方在工程中复验时，也可用 `verify_evidence.py` 把各局与第 3 轮的同模式记录交叉比较。

2D 回退时先按关完成旧塔怪资源的类型检查和同步加载，按包去重持有预热引用，待池和塔清理后统一释放，保留常驻数据与图鉴的原有策略。清场也回收播放中的旧爆炸。开发构建读标记文件的做法见[运行卡](RUN.md)。

- [24 次同版与交替切换](r4-switch/result.json) 通过。旧版 14 次，新版 10 次。3 次进关立即退出，21 次开波后退出。24 次退关均为 0 模型句柄、0 旧塔怪缓存键、0 战斗池对象、0 活动特效、0 临时文字和覆盖材质。摄像机、背景恢复，事件监听为 42，全部包引用只余 config=1。常驻总句柄为 74 或 75。编辑器已分配内存首末为 359,178,939、674,299,520 字节。旧版首次同步加载多个家族会增加进关等待，该轮编辑器同步初始化最大约 972 毫秒。
- [一次性清理诊断](r4-unload.json) 通过。切关、重试后在隔离主菜单单独调用 Resources.UnloadUnusedAssets，等异步操作结束后回读。已有 82 张原怪物贴图从内存释放，已分配内存 679,916,632 → 299,992,573 字节，句柄仍为 74。该步骤并未加入逐关运行路径，设备端的实际驻留和加载时间仍待实测。
- [14 个旧档检查点](r4-history-final/result.json) 通过。2D 重试及退关再进恢复第 2 波 198 金，3D 再进 198 金，前进后 212 金。两次重试回到 198 金，上一波、再进、重开各为 100 金。最初的 [7 节点记录](r4-history/result.json) 因测试脚本提前结束，只覆盖旧版。修正测试步骤后复验全部 14 节点。
- [Boot 隔离试玩](r4-boot.json) 通过。从 Main 进入专用测试档，Boot 加载后在 Main 内实测。退出恢复原播放入口，测试上下文与所属标记清空。保留常规 Play 的原始入口。
- [四画幅 × 中英文](r4-frames/trace.txt) 通过。就绪提示均为一行，文本与提示条都在 HUD 底部和棋盘首行之间。复验开波前后 16 张，恢复 1280×720。可在[对照页](index.html)切换“新版 · 提示”和“新版 · 开波”。[模拟异形屏简中](r4-frames/safe-ChineseSimplified-ready.png) · [4∶3 英文](r4-frames/1024x768-English-wave.png)
- [双塔暂停与文字](r4-pause.json) 通过。按真实 HUD 按钮切至 3 倍并暂停，60 步冻结，恢复一帧后飘字剩余时长从 0.65 降至 0.60 秒。又采样 135 步，最多两组数字，无文字互叠或血条重叠。该数值只代表本次短测。
- [L30 末波复拍](r4-l30/wave750-4371.png) 的 [实测结果](r4-l30/result.json) 为 726/726，峰值 53。[退关复查](r4-l30/cleanup.json) 通过。
- **最终 3 倍速复测通过。** 在[最后一版](r4-final/unity-results.json)重放同一 99 步，2D 与 3D 各 141,562 步。每局仍为 5 星、5 HP、276 金。两者 [163,058 项实测](r4-compare-final.json) 相同。运行中做了[界面与时钟抽查](r4-live.json)，两种模式均为 3 倍、战斗中，提示已消失。[第 5 波](r4-final/run0-L1-W5-step8870.png) · [第 23 波](r4-final/run0-L1-W23-step118785.png) · [第 25 波](r4-final/run0-L1-W25-step140035.png)。1 倍及 2 倍的 25 波完整对照来自第 3 轮。
## 范围和方法

- 基线为 `5e70fec8171d42fa917ad96d3e557bb383adfa15` 加开工时原有工作区差异。Unity 2022.3.62f2，Android 目标，内置渲染管线。开工时状态见 [Unity 初检](unity-before.json)。未提交或推送。已存在的包管理、工程版本和 StreamingAssets 差异不计入本次改版。
- 原始画面取自改动前的同一工作区。[原版](before.json)与[改版](after.json)在隔离档实测。后续标为“2D 回退”的测试在新代码中关闭了 3D 表现。测试等级、操作、时间基准和统计分别留档，随机运行 ID 不作一致性比较。
- [关卡交叉核验](campaign-crosscheck.json)和[逐波明细](campaign.json)按实际 mapId 和 RoundList 顺序生成。附表 A、B 与当前使用键、空中入口、地图和末波 ID 一致。30 关共 600 普通、150 困难回合。所有回合按配置合计 307,080 个敌人。270 条塔配置映射到 9 个塔外观，3,180 条敌人记录涉及 16 家族、107 个参战外观，含 8 个飞行外观。
- 沿用原拼写，未参战的 BlackBear、BoarMounted、BullyRooster、GreenScorpion、LittleBunny、MossQueenMounted、PossessedWarg、PossessedWolf、ShardLizard、TreasureChest、WildGoat、WolfMounfed 原 Prefab 均保留。

## 实测记录

| 检查 | 结果与边界 | 复查 |
|---|---|---|
| EditMode | 通过。原始 78/78，新增 8 项后 86/86。最后一次 0 失败、0 跳过。含布塔预览 4、索敌与减速 18、塔节奏 7、波次检查点 35、历史持久化 7、声音和偏好持久化 7、新投影与表现 8 | [基线](baseline-tests.json) · [第 1 轮](final-r1-tests.json) · [第 2 轮](r2-tests.json) · [最终测试](r4-tests.json) |
| 改造前后的短回放 | 通过。L01、14、18、28、30 在 1 倍速各 240 帧，L01 另比 2 和 3 倍。步长 1/60 秒。离散无差异，首关短测容差 0.00001，观测最大差 0。3 倍首波生成并消灭 31 只 | [五关](replay-comparison.json) · [首关](L01-compare.json) |
| 初始经济与建造 | 通过。100 金、10 HP，32 + 44 后余 24，拒绝 30 金建造。中心 (3,6) 从 13 格试算至 15 格，落塔一致。唯一通路封堵被拒，未扣费。压在敌人所在格、截断剩余线路后重新寻路 | [交互](pointer-and-pause.json) · [2D 回退](rollback.json) |
| 升级、售出和重试 | 通过。升到三级，累计投资 100，满级拒绝，取消出售保留，再确认返 70 金并恢复 13 格通路。当前和上一波还原后均为 24 金、10 HP、2 塔 | [交易与重试](first3d-interactions.json) |
| 旧档 | 通过。隔离 2D 阵型用原 RestoreTower 写入三类各三级和波史，在 3D 恢复、继续和重试。没有读取个人存档 | [快照与脚本](legacy-test.json) |
| 30 关开波 | 通过。每关进入运行态，观察首波两只敌人后退出。4,411 格全部命中。各轮持有句柄 69 → 86 → 69，退出时模型和反馈已清除。位置缓存及编辑器内存有增长，不据此推断真机泄漏或无泄漏 | [01–10](trial-10.json) · [11–20](trial-20.json) · [21–30](trial-30.json) |
| 特例地图 | 通过。L14 核实 3 个障碍。L18 (0,0)、L28 (0,16) 分别起飞，地面改道不改变空中直线，抽测含 L30 的 FlyingDemon。这组用系统 Spawn 单独创建单位 | [L14](after-L14.png) · [L18](air-L18.png) · [L28](air-L28-start.png) · [航线记录](air-check.json) |
| 真实入口 | 通过。Boot 经 Main、主菜单、选关、简报进入 L01。确认退关、返回主菜单、再次进入。单一 GameFlow，进关 91 块，退出 0。直接 Main 的隔离路径也通过 | [按钮顺序](r2-boot.json) · [直接 Main](after.json) |
| 选关与图鉴 | 通过。新图为 1024 × 576，保留原路径、Sprite 契约和缺失时的程序绘图。三语言、30 详情、锁定入口、重复浏览、关闭引用归零。用项目已有头像补齐 86 处缺口，参战怪物 107 个均有独立头像，三种塔对比正常 | [选关](r2-select-final/verification.json) · [图鉴与工具审计](r2-codex.json) · [怪物](r2-monster.png) · [塔](r2-towers.png) |
| 不同画幅 | 16∶9、20∶9、4∶3 和模拟非对称安全区，各有 2D 与 3D 的 12 个状态。728 个格心拾取通过。混战通过还原 9 塔、额外生成地空单位检查，失败用无塔自然结算。两种表现都观察到原短时蓝字可叠到上排区域。异形屏和触点均为编辑器模拟 | [交互看图](index.html) · [逐帧](r2-verified/trace.txt) · [采样脚本](r2-scenes-code-v3.json) |

## 资产与运行时

[模型图鉴](../ArtSource/Battle3D/Gallery.html) 可按角色、家族和关卡筛选。[逐件表](../ArtSource/Battle3D/AssetIndex.csv) 记录参考图、首见波次、母版、哈希、尺寸、三角面、GUID、材质、包名和动作。[Unity 导入回读](all-import.json)含 118 件。地面 72 个三角面，塔 736–1,340，怪物 320–1,080，中位 732。一个怪物有 1–7 个可动网格，共用一种材质。每个部件一个材质槽，实际批次受设备与同屏单位影响。

Maya 2025 独立会话保存并导出可编辑的分件模型。采用 0 骨骼、Unity 程序化部件动画，未交付 Maya 烘焙动作片段。普通地块与 1 米校准件为独立模型。机械边框、障碍、空洞、装饰、门标与反馈由运行时网格生成。校准件 v002，其余 v001。[来源、授权与流程](../ArtSource/Battle3D/Discovery.md) · [复验方法](../ArtSource/Battle3D/README.md) · [首关阶段回退材料](L01-checkpoint.zip)。


从 118 份原生 .ma 逐面读回 555 个网格，合计 84,966 个三角面。检查根名、节点唯一性、面环首尾、每条边双向闭合、三角面面积、色板 UV 单元和面数均通过。按 512 × 512 与 16 × 16 色格换算，最小内缩为 6.4 像素。每个零件均可独立检查。该检查不排除组合件相互穿插。[网格结果](maya-topology.json) · [只读复查脚本](../ArtSource/Battle3D/verify_topology.py)

## Android 资源与代码

| 检查 | 结果 | 证据 |
|---|---|---|
| Android 资源构建 | 通过。YooAsset 3.0.6、ScriptableBuildPipeline、FreeTower / B3D-R2，隔离构建 137 秒，55 个文件 235,082,724 字节，含 20 个独立 3D 包 1,511,895 字节。此项仅为 3D 专包大小，整体体积还受 UI、Shader 与预览变化影响。本机旧版仅有模拟清单，完整发布包差额未测。30 张源 PNG 共从 404,637 增到 659,994 字节，详见[分项体积](package-size.json) | [构建记录](r2-yoo/result.txt) · [完整报告](r2-yoo/Bundles/Android/FreeTower/B3D-R2/FreeTower_B3D-R2.report) |
| 清单及加载 | 通过。2,286 条资源，269 个相关路径全部命中，保留大小写。55 包大小、MD5、CRC32 与 Embedded 副本一致。编辑器从 Android 包读回 118 个 Prefab、555 个网格和对应的材质引用，释放本轮 23 个包后剩余 0 | [清单](r2-manifest.json) · [校验](r2-bundle-audit.json) · [读包](r2-bundle-load.json) |
| 着色器和纹理 | 源 Shader 在 Windows 编辑器支持，模拟包画面通过。FT/BattleSurface 已为 GLES3 和 Vulkan 编译。Android 包中的变体在 Windows 上返回 isSupported=false。该值无法判定手机是否有粉色材质，设备项未测。色板与预览 Android 格式 RGB24 | [源材质检查](r2-textures.json) · [实包读回](r2-bundle-load.json) |
| HybridCLR | Android 热更新 DLL 编译通过。6 个程序集无 UnityEditor 依赖，包含 HotUpdateEntry 和 3D 运行时类型。工程缺少本地 libil2cpp/hybridclr 后端，没有目标设备。未生成和验证新 APK，未验证 IL2CPP 内真实加载。编辑器 Boot 走 UNITY_EDITOR 路径 | [编译](r2-hybrid/result.txt) · [程序集](r2-dll.json) |

第 4 轮已[复查资源依赖](r4-deps.json)。本轮仅有脚本逻辑变化，无新增序列化依赖，沿用第 2 轮 [B3D-R2 资源包](r2-yoo/)。原包包含 TMP 移动端 SDF 的 24 个变体。使用修改后的脚本重新[编译 Android 程序集](r4-hybrid/result.txt)，[6 个热更 DLL](r4-dll.json) 均无 UnityEditor 依赖。FTProject.Runtime 大小 540,160 字节，含 3D 类型、开发模式检测和文件标记路径。保留初版 [r2-hybrid](r2-hybrid/) 与新版 [r4-hybrid](r4-hybrid/)。没有覆盖 StreamingAssets 内已有的发布内容，没有连发布渠道或上传。复测播放器需要匹配当前 Unity 与 HybridCLR 的本地后端，隔离生成 AOT 元数据、热更程序集与内置包，再在授权的设备上验证启动、切关和 Shader。

## 工程改动及对其他工具的影响

下表路径相对工程根目录。新增 Unity 文件和文件夹包含对应 .meta。Unity 目录中新增 511 项、修改 55 项，共 566 项，含 262 个 .meta。各文件 SHA256 见[工程改动索引](changes.csv)。

| 路径 | 用途 |
|---|---|
| `Assets/Scripts/Presentation3D/` | BattleStage 管关内资源与映射，BattleProjection、BattlePointer 负责相机投影和触点。BattleModel 按权威状态更新部件。BattleMesh 负责棋盘附属网格、路标、血条与短效 |
| `Assets/Scripts/Game/{GameFlowManager,BoardView,CellView,PathArrowView}.cs`、`Camera/CameraController.cs` | 在 InitLevel 动态创建 BattleRoot 下的 Presentation3D，退出时清理。沿用 GameSceneLauncher 注入、逻辑根 XY、四向 A* 和原战斗时钟。没有重写 Boot 或 Main 场景 |
| `Assets/Scripts/{Enemy,Tower,UI}/` | 复用原塔怪的判定、事件和池，保留塔局部快照锚点。命中、地面反馈、血条和飘字连接 3D 视图。同步拖建、射程和菜单锚点。2D 沿用原有资源 |
| `Assets/Scripts/Core/Res/ResTable.cs`、`Assets/Art/Battle3D/`、`Assets/Prefabs/Battle3D/` | 独立 3D 资源键、模型、共享色板及 Shader。按关去重同步加载当关所需模型，资源缺失时记录错误并回退。退出配对释放 |
| `Assets/Editor/BattleModelBuilder.cs`、`Assets/Editor/Balance/`、`Assets/Tests/BalanceCombat/` | 单件生成、表现开关、隔离回放抑制及回归。关闭相机、Canvas 或表现层的模拟只用于核对数值 |
| `Assets/Editor/LevelPreview*.cs`、`Assets/_UIAssets/LevelPreviews/`、`Assets/Prefabs/UI/{LevelDetailView,MonsterCodexView}.prefab` | 统一预览投影，原预览路径保持不变，复用现有 Portraits。SelectLevelItemView 与 LevelMapPreviewGraphic 共用预览，缺图仍能绘制地图 |
| `ArtSource/Battle3D/`、`.battle3d-progress/` | Maya 母版、导出副本、预览与外部证据。位于 Assets 外，不参与玩家资源收集 |

旧生成器已查写入范围。SceneMainBuilder 会改写 Main，现有注入路径无须另手摆场景。BattlePrefabBuilder、MonsterPrefabBuilder、TowerPrefabConverter、EnemyDirectionPrefabBuilder 针对既有旧目录。没有为验证而覆盖现有场景或整批重跑旧生成器。原始配置、Luban 生成表、存档版本、音频和本地化资源均保留。

对[发布和场景检查清单](r2-production-before.json)中的 39 个文件做指纹对照。38 项未变。工程原有的 `Assets/Reporter/Editor/ReporterEditor.cs` 在脚本重载时自动刷新了 Git 忽略的 `Assets/StreamingAssets/build_info` 构建时间。这个文件的 .meta 是开工前已有差异。独立验证包均在工程根目录的证据文件夹内。Unity 还把 `ProjectSettings/TimeManager.asset` 从 CRLF 写成 LF。Git 规范化后与开工版一致，哈希同为 `558a017e1f50b2db73414a1abad3c033922774f8`，编辑器仍有脏标记，未强制保存或覆盖。

### 退出检查

[最终快照](r4-after.json)包括最后回放、重编程序集和跑完测试后的现场。编辑器未播放、编译或构建。Main 场景未修改，7 个根节点，未设置临时播放入口。手动仿真已关闭，时钟倍率和 timeScale 均恢复到 1，默认开启 3D，测试上下文清空，已载入的资源包为 0。GameView 为原 1280×720，未留下临时分辨率。

[原始基线与白盒](handoff-1.md)　[预览与资源包](handoff-2.md)　[回放与压力测试](handoff-3.md)　[界面、资源释放和最终构建](handoff-4.md)

## Android 真机性能

用户确认当前没有设备，以下各栏保留未测。目标 60 FPS，约 16.7 ms/帧。没有从编辑器手动模拟速度外推设备表现。

| 同设备 2D 和 3D 样本 | 设备、版本、画质、分辨率、时长 | 峰值在场数、FPS、CPU / GPU 帧时 P50 与 P95 | 批次、SetPass、可见三角面、GC Alloc | 峰值内存、加载耗时、退出残留 |
|---|---|---|---|---|
| 待机 | 未测 | 未测 | 未测 | 未测 |
| L01 第 5 波 | 未测 | 未测 | 未测 | 未测 |
| L01 第 25 波 | 未测 | 未测 | 未测 | 未测 |
| L30 第 25 波 | 未测 | 未测 | 未测 | 未测 |
| 3 倍密集波 | 未测 | 未测 | 未测 | 未测 |
| 跨关清场 | 未测 | 未测 | 未测 | 未测 |

后续同机使用一致回放，单列加载、暂停和战斗窗口，覆盖密集峰值前后。设备端还须验证触屏、多指、实际安全区、着色器表现及恢复后台。代码中的投影、反馈上限和共用材质无法替代该项实测。
