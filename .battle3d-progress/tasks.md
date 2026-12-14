# 固定俯视 3D 验收台账
[ ] 待办， [~] 进行， [x] 已核实， [!] 受阻，[R] 返工。实测须在巡检记录中给出证据。配置统计与画面/运行验收分开。
## 总任务与依赖
- [x] S0.1 原始 Git、Unity MCP、未保存状态、入口和资源/存档核对
- [x] S0.2 配置链、地图、全波计数、家族、大小写及依赖检查（依赖 0.1）
- [x] S0.3 原版实测，测试存档、L01/14/18/28/30 画面、操作、路径、统计、重复进退（依赖 0.1）
- [x] S0.4 既有五组 BalanceCombat 和 BalanceRating 全部测试，保存失败堆栈（依赖 0.1）
- [x] S1.1 固定正交、适配、平移缩放、震动、拾取/取消、全格测试（依赖 0.3）
- [x] S1.2 3D 开关、棋盘 .SE#XP、路标、塔怪/投影、预览与交互（依赖 1.1）
- [x] S1.3 首关建造/改道/升级/出售/重试、14 障碍、28 空中、2D 回退实测（依赖 1.2）
- [x] S2.1 隔离 Maya、原画核对、校准方块/地块/Normal0/Chicken 四件源文件与 FBX 往返（依赖 0.1）
- [x] S2.2 棋盘边角、基座、入口、出口、障碍、空洞、装饰、空入口、9 塔和 L01 六怪，检查锚点/动作/尺寸（依赖 2.1）
- [x] S2.3 资源分包、预热释放、池、血条与文字、建升售/选中及禁建/路径/攻击命中/爆发减速/伤亡漏怪/出生出口反馈、暂停、检查点与退出清场（依赖 1.2）
- [x] S2.4 首关 25 波、胜负续玩、代表图、预览图、回退点（依赖 1.3、2.2、2.3）
- [x] S3.1 余下外观与原画对应、3D Prefab、动作与模型元数据（依赖 2.1、2.2）
- [x] S3.2 30 关加载开始退出、750 回合、特例与密集渲染、12 未用保留（依赖 3.1）
- [x] S4.1 原测试回归、新增投影、触摸、地空、模型池、资源键、旧档兼容测试（依赖 1.2）
- [x] S4.2 固定输入 1/2/3 倍、逐波离散值、浮点差异和首次分叉、禁渲染隔离（依赖 0.3、2.3）
- [x] S4.3 预览工具、30 张图、Verifier、图鉴、生成工具写入保护（依赖 1.2）
- [x] S4.4 首关 32+44 余24拒30、(3,6)、封路、压怪/剩余路径、满级、退售确认/取消（依赖 1.2）
- [x] S4.5 首关 W1/3/5/11/25、L18/28 航线、L30 W25 实际生成（依赖 2.3）
- [x] S4.6 九塔旧阵型、波史、连续重试/退出重开、结算防重、切关十次残留（依赖 2.3）
- [x] S4.7 16:9 / 20:9 / 4:3 / 异形安全区的全盘、边缘、拖建、九塔、地空、受击、暂停重试、结算图（依赖 2.3）
- [!] S4.8 直入 Main、Boot、模拟包、隔离 FreeTower 实包/HybridCLR、依赖及增量（依赖 3.1）
- [!] S4.9 同设备原版/新版待机、L01 W5/25、L30 W25、3×、切关 CPU/GPU P50/P95、帧率/批次/SetPass/面数/GC/内存/加载（依赖 4.8）
- [x] S7.1 文件与影响、源资产、逐件映射、证据报告、运行/隔离/回退/再导出说明（依赖各阶段）
- [x] S4.10 优化 3D 顶部短时提示避开首行，检查开发构建切回原版的方法（依赖 4.7）
## S3.2 每关均需验证上列运行与预览条件
- [x] L01 / map 1 / 13×7 / 25 波 / 末波 405 / 空入口 -1,-1 / Chicken Larva Crawler Bat Scarab Rat
- [x] L02 / map 2 / 16×9 / 25 波 / 末波 2405 / 空入口 -1,-1 / Chick Caterpillar Hen EvilEye PurpleScarab Pig
- [x] L03 / map 3 / 17×9 / 25 波 / 末波 415 / 空入口 -1,-1 / Duck MeatBug Goose MohawkBat Ox Bull
- [x] L04 / map 4 / 16×9 / 25 波 / 末波 420 / 空入口 -1,-1 / Rooster CaveCaterpillar Turkey DreadEye Cow Bear
- [x] L05 / map 5 / 17×9 / 25 波 / 末波 425 / 空入口 -1,-1 / Larva Bunny DarkBunny Wasp Ram Wolf
- [x] L06 / map 6 / 16×9 / 25 波 / 末波 430 / 空入口 -1,-1 / Bat Chick Piggy Hog Boar RoyalBoar
- [x] L07 / map 7 / 16×9 / 25 波 / 末波 435 / 空入口 -1,-1 / Rat MeatBug CaveRat Ghost Porcupine RatKing
- [x] L08 / map 8 / 16×9 / 25 波 / 末波 440 / 空入口 -1,-1 / Caterpillar Pug Husky MosquitoParasite Watchdog Cerberus
- [x] L09 / map 9 / 16×9 / 25 波 / 末波 445 / 空入口 -1,-1 / Larva EvilEye Sheep Goat Burro Horse
- [x] L10 / map 10 / 16×9 / 25 波 / 末波 450 / 空入口 -1,-1 / Crawler Wasp GreenParasite FancyParasite IceParasite VolcanoParasite
- [x] L11 / map 11 / 16×9 / 25 波 / 末波 455 / 空入口 -1,-1 / Chicken MohawkBat Monkey Pony Donkey Ogre
- [x] L12 / map 12 / 16×9 / 25 波 / 末波 460 / 空入口 -1,-1 / Hen DreadEye SlugQueen Gobbler ForestTurkey Troll
- [x] L13 / map 13 / 16×9 / 25 波 / 末波 465 / 空入口 -1,-1 / Larva CaveRat CrystalLizard FlyingDemon InfectedRat Juggernaut
- [x] L14 / map 14 / 17×9 / 25 波 / 末波 470 / 空入口 -1,-1 / Bat CaveCaterpillar Swine Porky MinerBoar PirateBoar
- [x] L15 / map 15 / 16×9 / 25 波 / 末波 475 / 空入口 -1,-1 / Crawler EvilEye Wolf WolfHound Warg Tiger
- [x] L16 / map 16 / 16×9 / 25 波 / 末波 480 / 空入口 -1,-1 / Larva Wasp Panther Lion SabretoothTiger BattlePanther
- [x] L17 / map 17 / 17×9 / 25 波 / 末波 485 / 空入口 -1,-1 / Scarab Caterpillar PurpleScarab MosquitoParasite ScarabMounted BugQueen
- [x] L18 / map 18 / 17×9 / 25 波 / 末波 490 / 空入口 0,0 / Chick MohawkBat Ox Cow Sheep BullMounted
- [x] L19 / map 19 / 16×9 / 25 波 / 末波 495 / 空入口 -1,-1 / Pig MeatBug Hog Ghost BlackBoar Butcher
- [x] L20 / map 20 / 17×9 / 25 波 / 末波 500 / 空入口 0,0 / Larva DreadEye Husky Watchdog BlackWolf Nightmare
- [x] L21 / map 21 / 17×9 / 25 波 / 末波 525 / 空入口 0,0 / Crawler Bat Bunny DarkBunny Porcupine Mimic
- [x] L22 / map 22 / 17×9 / 25 波 / 末波 550 / 空入口 0,0 / Rat CaveRat SlugQueen FlyingDemon BlueScorpion RedScorpion
- [x] L23 / map 23 / 17×9 / 25 波 / 末波 575 / 空入口 0,0 / Chick EvilEye WinterWolfTypeA WinterWolfTypeB WinterBoar WinterOgre
- [x] L24 / map 24 / 17×9 / 25 波 / 末波 600 / 空入口 -1,-1 / Larva Wasp IceParasite MechanicalParasiteTypeA MechanicalParasiteTypeB Dreadnought
- [x] L25 / map 25 / 17×9 / 25 波 / 末波 625 / 空入口 -1,-1 / Caterpillar Turkey MosquitoParasite Goat WildRooster BearMounted
- [x] L26 / map 26 / 17×9 / 25 波 / 末波 650 / 空入口 -1,-1 / MeatBug Ghost PossessedRat PossessedWatchdog PossessedBlackBoar PossessedBlackBear
- [x] L27 / map 27 / 17×9 / 25 波 / 末波 675 / 空入口 -1,-1 / Chicken MohawkBat Horse Pony Donkey Maneater
- [x] L28 / map 28 / 17×9 / 25 波 / 末波 700 / 空入口 0,16 / CaveCaterpillar DreadEye Monkey Mimic MimicChest Punisher
- [x] L29 / map 29 / 17×9 / 25 波 / 末波 725 / 空入口 0,0 / Larva Bat WhiteWolf WinterWarg WinterBear Cannibal
- [x] L30 / map 30 / 17×9 / 25 波 / 末波 750 / 空入口 -1,-1 / SlugQueen FlyingDemon Drake AdvancedHen MossQueen Zombie
## S2.2 / S3.1 每件需源文件、导出、Prefab、动作和回读证据。下列数字为配置初见波
- [x] Tower_Normal0 全关
- [x] Tower_Normal1 全关
- [x] Tower_Normal2 全关
- [x] Tower_Power0 全关
- [x] Tower_Power1 全关
- [x] Tower_Power2 全关
- [x] Tower_Retard0 全关
- [x] Tower_Retard1 全关
- [x] Tower_Retard2 全关
- [x] Enemy_AdvancedHen Birds L30/W5
- [x] Enemy_Bat Bats L01/W5, L06/W5, L14/W5, L21/W5, L29/W5
- [x] Enemy_BattlePanther Felines L16/W25
- [x] Enemy_Bear Dogs L04/W25
- [x] Enemy_BearMounted Mounts L25/W25
- [x] Enemy_BlackBoar Pigs L19/W11
- [x] Enemy_BlackWolf Dogs L20/W11
- [x] Enemy_BlueScorpion Scorpions L22/W11
- [x] Enemy_Boar Pigs L06/W11
- [x] Enemy_BugQueen Insects L17/W25
- [x] Enemy_Bull Cattle L03/W25
- [x] Enemy_BullMounted Mounts L18/W25
- [x] Enemy_Bunny Bunnies L05/W1, L21/W1
- [x] Enemy_Burro Cattle L09/W11
- [x] Enemy_Butcher Giants L19/W25
- [x] Enemy_Cannibal Giants L29/W25
- [x] Enemy_Caterpillar Insects L02/W3, L08/W3, L17/W3, L25/W3
- [x] Enemy_CaveCaterpillar Insects L04/W3, L14/W3, L28/W3
- [x] Enemy_CaveRat Rats L07/W5, L13/W1, L22/W5
- [x] Enemy_Cerberus Dogs L08/W25
- [x] Enemy_Chick Birds L02/W1, L06/W3, L18/W3, L23/W3
- [x] Enemy_Chicken Birds L01/W1, L11/W3, L27/W3
- [x] Enemy_Cow Cattle L04/W11, L18/W1
- [x] Enemy_Crawler Insects L01/W5, L10/W3, L15/W3, L21/W3
- [x] Enemy_CrystalLizard Rats L13/W5
- [x] Enemy_DarkBunny Bunnies L05/W5, L21/W5
- [x] Enemy_Donkey Cattle L11/W11, L27/W11
- [x] Enemy_Drake Birds L30/W1
- [x] Enemy_DreadEye Bats L04/W5, L12/W5, L20/W5, L28/W5
- [x] Enemy_Dreadnought Giants L24/W25
- [x] Enemy_Duck Birds L03/W1
- [x] Enemy_EvilEye Bats L02/W5, L09/W5, L15/W5, L23/W5
- [x] Enemy_FancyParasite Parasites L10/W5
- [x] Enemy_FlyingDemon Rats L13/W5, L22/W5, L30/W5
- [x] Enemy_ForestTurkey Birds L12/W11
- [x] Enemy_Ghost Rats L07/W5, L19/W5, L26/W5
- [x] Enemy_Goat Cattle L09/W5, L25/W11
- [x] Enemy_Gobbler Birds L12/W5
- [x] Enemy_Goose Birds L03/W5
- [x] Enemy_GreenParasite Parasites L10/W1
- [x] Enemy_Hen Birds L02/W5, L12/W1
- [x] Enemy_Hog Pigs L06/W5, L19/W5
- [x] Enemy_Horse Horses L09/W25, L27/W5
- [x] Enemy_Husky Dogs L08/W5, L20/W1
- [x] Enemy_IceParasite Parasites L10/W11, L24/W11
- [x] Enemy_InfectedRat Rats L13/W11
- [x] Enemy_Juggernaut Giants L13/W25
- [x] Enemy_Larva Insects L01/W3, L05/W3, L09/W3, L13/W3, L16/W3, L20/W3, L24/W3, L29/W3
- [x] Enemy_Lion Felines L16/W5
- [x] Enemy_Maneater Giants L27/W25
- [x] Enemy_MeatBug Insects L03/W3, L07/W3, L19/W3, L26/W3
- [x] Enemy_MechanicalParasiteTypeA Parasites L24/W1
- [x] Enemy_MechanicalParasiteTypeB Parasites L24/W5
- [x] Enemy_Mimic Inanimate L21/W25, L28/W11
- [x] Enemy_MimicChest Inanimate L28/W5
- [x] Enemy_MinerBoar Pigs L14/W11
- [x] Enemy_MohawkBat Bats L03/W5, L11/W5, L18/W5, L27/W5
- [x] Enemy_Monkey Apes L11/W1, L28/W1
- [x] Enemy_MosquitoParasite Parasites L08/W5, L17/W5, L25/W5
- [x] Enemy_MossQueen Insects L30/W11
- [x] Enemy_Nightmare Dogs L20/W25
- [x] Enemy_Ogre Giants L11/W25
- [x] Enemy_Ox Cattle L03/W11, L18/W11
- [x] Enemy_Panther Felines L16/W1
- [x] Enemy_Pig Pigs L02/W25, L19/W1
- [x] Enemy_Piggy Pigs L06/W1
- [x] Enemy_PirateBoar Pigs L14/W25
- [x] Enemy_Pony Horses L11/W5, L27/W1
- [x] Enemy_Porcupine Rats L07/W11, L21/W11
- [x] Enemy_Porky Pigs L14/W5
- [x] Enemy_PossessedBlackBear Dogs L26/W25
- [x] Enemy_PossessedBlackBoar Pigs L26/W11
- [x] Enemy_PossessedRat Rats L26/W1
- [x] Enemy_PossessedWatchdog Dogs L26/W5
- [x] Enemy_Pug Dogs L08/W1
- [x] Enemy_Punisher Giants L28/W25
- [x] Enemy_PurpleScarab Insects L02/W11, L17/W5
- [x] Enemy_Ram Cattle L05/W11
- [x] Enemy_Rat Rats L01/W25, L07/W1, L22/W1
- [x] Enemy_RatKing Rats L07/W25
- [x] Enemy_RedScorpion Scorpions L22/W25
- [x] Enemy_Rooster Birds L04/W1
- [x] Enemy_RoyalBoar Pigs L06/W25
- [x] Enemy_SabretoothTiger Felines L16/W11
- [x] Enemy_Scarab Insects L01/W11, L17/W1
- [x] Enemy_ScarabMounted Mounts L17/W11
- [x] Enemy_Sheep Cattle L09/W1, L18/W5
- [x] Enemy_SlugQueen Insects L12/W3, L22/W3, L30/W3
- [x] Enemy_Swine Pigs L14/W1
- [x] Enemy_Tiger Felines L15/W25
- [x] Enemy_Troll Giants L12/W25
- [x] Enemy_Turkey Birds L04/W5, L25/W1
- [x] Enemy_VolcanoParasite Parasites L10/W25
- [x] Enemy_Warg Dogs L15/W11
- [x] Enemy_Wasp Insects L05/W5, L10/W5, L16/W5, L24/W5
- [x] Enemy_Watchdog Dogs L08/W11, L20/W5
- [x] Enemy_WhiteWolf Dogs L29/W1
- [x] Enemy_WildRooster Birds L25/W5
- [x] Enemy_WinterBear Dogs L29/W11
- [x] Enemy_WinterBoar Pigs L23/W11
- [x] Enemy_WinterOgre Giants L23/W25
- [x] Enemy_WinterWarg Dogs L29/W5
- [x] Enemy_WinterWolfTypeA Dogs L23/W1
- [x] Enemy_WinterWolfTypeB Dogs L23/W5
- [x] Enemy_Wolf Dogs L05/W25, L15/W1
- [x] Enemy_WolfHound Dogs L15/W5
- [x] Enemy_Zombie Giants L30/W25

未参战（保留） BlackBear, BoarMounted, BullyRooster, GreenScorpion, LittleBunny, MossQueenMounted, PossessedWarg, PossessedWolf, ShardLizard, TreasureChest, WildGoat, WolfMounfed

## 巡检与证据
2026-12-13T20:57:51+08:00 基于当前 ConfigJson 展开，待工程和运行核实。
2026-12-13T20:58:22+08:00 第1轮放行 /root/battle_r1 负责工程写入，先核实原版和隔离存档，再接入 3D。
2026-12-13T20:59:26+08:00 第1轮已回执，Unity 原状态存于 unity-before.json。控制端独立核查 Maya 2025，已开实例属于其他工程，仅做了 session_info 只读查询。adb devices -l 为空。
2026-12-13T21:00:24+08:00 原版 EditMode 运行 63bae324-b9d1-4a76-aa05-27e179718960 已核 78/78，baseline-tests.json。S2.1 计划新建只含空组的 ArtSource/Battle3D/Battle3D_Stage.ma 启动独立 Maya，按文件路径和 ID 核验。
2026-12-13T21:01:07+08:00 PID 45712 已启动。正在核对独立实例。原版隔离标识 battle3d-before-01。
2026-12-13T21:02:06+08:00 Maya 专用实例 c44bd1b9 确认空组和默认相机，首次载入标脏，先用 save_scene 保存到 Session.ma。before.json 含 8 次实测，before-L01/14/18/28/30.png 齐备；campaign.json 全配置链。
2026-12-13T21:03:31+08:00 专用实例已保存 Session.ma 标记为 clean，样件以原生 Maya ASCII 网格数据制备，导出前做拓扑、方向、UV 检查。
2026-12-13T21:04:43+08:00 S2.1 Pilot.json 四件 Geometry.ma 校验面数 48/72/900/650。开始 c44bd1b9 逐件打开、选根并回读，另存 <name>.ma 与 <name>.fbx，记录对应 export.json。
2026-12-13T21:05:22+08:00 B3D_Meter Maya bounds 100×100×100 cm，选根导出 24528 bytes。余下三件 g8:32。
2026-12-13T21:06:20+08:00 Pilot 四件已保存 .ma/.fbx/export.json，FBX 共 156624 字节，待 Unity 复验。已按原项目 Portraits 逐组核对 107 款的配色、轮廓和装饰。
2026-12-13T21:08:01+08:00 四件通过 Unity 读回（pilot.png / pilot-import.json），校准箭头接缝需上抬，保留 v001，重做 v002。首关其余 13 件制作，First.json。
2026-12-13T21:08:22+08:00 S2.2 导出前核对 Geometry.ma SHA-256，专用 Maya c44bd1b9 当前作业 g8:42，每件确认选区与尺寸并记录 export.json。
2026-12-13T21:08:45+08:00 g8:42 确认先前样件场景新近标脏，未强制打开。已复核 Chicken 各节点并另存 Viewport.ma 保留视窗修改，继续 g8:45。
2026-12-13T21:10:12+08:00 g8:45 14/14 新导出已核。新增 42 件 Flock.json，修正坐骑装饰函数可见域后检查无误。准备按该清单逐一选择导出到 Enemies/<name>/v001/，每件独立保存验收信息。
2026-12-13T21:13:11+08:00 现有 107 个敌人、9 个塔、校准块、普通地块的原生 Geometry.ma 已按当前清单逐一核对，无缺名。敌人 320–1080 三角面，塔 736–1340。Maya 实际导出按 export.json 计。
2026-12-13T21:13:41+08:00 g8:50 完成，Flock 42/42。Herd.json 59 件继续在 c44bd1b9 按 Enemies/<name>/v001/ 逐项核实并选根导出。
2026-12-13T21:14:55+08:00 g8:59 10 件成功，Bear 的 Tail 为空网格导致 Maya 读取失败，确认专用实例未脏。另三件有相同空节点，一起修复。其余 45 件使用原已核清单继续。首关 17 项已核 L01-import.json。
2026-12-13T21:15:31+08:00 复核首关 first3d-deck.png。熊类 4 件未导出的空 Tail 已补充实体，Herd.json 同步更新，并为网格生成增加非空断言。
2026-12-13T21:16:27+08:00 已读 first3d-L01.png，校验 before.json 与 first3d.json 首样，路径 15 格相同，4000ms 时均 24 金、10 HP、15 只。已提议适度减小高密度普通怪遮挡。
2026-12-13T21:18:07+08:00 已核 first3d-interactions.json、first3d-nine.png、legacy-test.json、rollback.json 和 L01-checkpoint.zip（不包含用户基线改动）。1/2/3 倍 4 秒指标除随机 runId 相同，首波 510 步后 31/31，122 金 10 HP。S4.9 已询问测试机，等待期间继续编辑器和构建实测。
2026-12-13T21:18:41+08:00 g8:65 45/45 通过，专用 Maya 实例继续选区导出 Herd.json 修复后的 Bear、BearMounted、WinterBear、PossessedBlackBear。用户已确认 Android 暂无设备，保留真机项未测。
2026-12-13T21:19:30+08:00 g8:78 四件修复完成。最终 118 个有效模型源及导出成功，哈希、大小、实例与选区验证一致，FBX 共 6,721,136 字节。verify_art.py --l01 全部 17 件通过。
2026-12-13T21:19:58+08:00 执行者移交空闲窗口。仅在临时 PreviewScene 中使用 118 个 Prefab 渲染逐件对照，写入 ArtSource 对应版本目录 Preview.png。
2026-12-13T21:20:05+08:00 118/118 Preview.png 渲染完成，临时场景已关闭，Main 仍为未修改状态。窗口归还。
2026-12-13T21:21:42+08:00 资产核对 118/118 通过，证据 all-import.json、ArtSource/Battle3D/AssetIndex.csv 及 Gallery.html，对照对应 Preview.png（65°/29°）。未参战 12 件保留。美术项验收范围为静态导出与接线，动画及实战另测。
2026-12-13T21:23:31+08:00 revised-tests.json 86 项全部通过（原有 78 项和新增 8 项）。trial-10/20/30.json 逐关进入、开波 20 步、退出，4411/4411 格可逆，30 关各启用 16 个战场键，进关句柄 69→86，退出 69。预览图和高压波另验。
2026-12-13T21:25:26+08:00 已核 replay-comparison.json 五关 240 逻辑步无分叉；pointer-and-pause.json、first3d-interactions.json 包含暂停恢复、UI/边缘、合法非法预览、建升售重试与路由；air-check.json 为隔离额外地空生成，非自然波回放。
2026-12-13T21:26:44+08:00 第 1 轮已退出，核对 final-r1-tests.json 86/86，无未保存场景或遗留任务。第 2 轮准备适配预览工具、覆盖屏幕比例、Boot 及隔离包。
2026-12-13T21:27:09+08:00 第二轮 /root/battle_r2 确认归属并放行工程写入。
2026-12-13T21:29:38+08:00 执行者 2 已确认接手。控制进程以当前配置离线推算 L01 策略候选，node 81444，未改动配置或运行时。只按 Unity 回放判定结果。
2026-12-13T21:30:51+08:00 第二轮已在 Unity 中预拍 L18，已查左上空中出生提示、入口出口与 3 个障碍。离线候选按原表价格、攻略顺序模拟，等待实际 25 波。
2026-12-13T21:31:19+08:00 离线筛选首关候选布阵，保持 1/60s 和原始经济，优化器 g8:128。验证时只允许 TryBuild 与 TryUpgrade，不能改正式数值。
2026-12-13T21:32:26+08:00 控制已将 L01 候选操作序列落在 L01-candidate.json（按原始经济推算，未实测）。ArtSource/Battle3D/README.md 已记录重导、复验和动作实现。
2026-12-13T21:34:39+08:00 当前三棵游戏新增目录合计 260 个资产及目录的 .meta 均存在、GUID 无重复。已确认预览 meta 增量为 Unity 平台字段，名称/路径维持。
2026-12-13T21:37:17+08:00 Boot 经菜单选关、确认退出并再入通过。r2-boot.json 进关 91 块，单一 GameFlow，r2-select-grid/verification.json + r2-codex.json 验证 30 详情及 107 头像。4:3 待复验。
2026-12-13T21:38:57+08:00 campaign-crosscheck.json 对照附表 A/B、关卡表、trial-10/20/30 运行结果与 r2-select-grid 逐张核验。关卡勾选仅表示关卡装载、初波开打、退出清场、格检测与预览，750 波为配置审计。
2026-12-13T21:39:29+08:00 首轮 96 张实机分辨率的 Unity GameView 存于 r2-screens 和 r2-screens-extra，采样间隔过短导致上一次错误提示尚未消失。复拍后再验收。开始整理交付导航和图像比对页。
2026-12-13T21:41:54+08:00 生成 RUN.md。r2-verified 重新通过 HUD 开始按钮截取命中帧。异形安全区为编辑器模拟，全部设备字段保留未测。
2026-12-13T21:42:50+08:00 S4.7 已核四组画幅 × 两种表现 × 12 操作的 96 个不同截图路径，见 r2-verified/trace.txt。728 个格心无漏判。局部共用全屏结算图一致符合预期。index.html 已提供对照和 30 关入口。两种视图均有顶部短时提示，待复核。
2026-12-13T21:45:17+08:00 生成 REPORT.md 阶段记录、changes.csv 含大小和 SHA256、index.html 按 4 画幅切换 12 组状态并链接 30 关地图。Node 校验 126/126 图片链接。当前构建进入 shader 优化。
2026-12-13T21:46:10+08:00 S4.8 B3D-R2 实包 result.txt success=True。等待包清单、依赖、热更程序集核查。已备 dispatch-3.md，未派工。
2026-12-13T21:46:45+08:00 独立按 B3D-R2 report 核验 55 个包的大小、MD5、CRC32 与 Embedded 副本，全部相符，见 r2-bundle-audit.json。20 个 battle3d 专包 1,511,895 字节，另有共享 Shader 等变化。
2026-12-13T21:49:23+08:00 实包核验 r2-manifest.json、r2-bundle-load.json 与 r2-dll.json 已读，118 预制体、555 部件回读无错误，释放 23 包后剩余 0。Android 变体在 Windows 不支持，实际设备视觉未验。
2026-12-13T21:50:29+08:00 S4.3 复验 r2-select-final/verification.json + 4:3 与宽屏图通过，已对最新 30 图交叉核验。S4.7 画幅齐备，短时提示另列修正。
2026-12-13T21:52:11+08:00 确认第 2 轮已退出，核读 r2-after、r2-tests、r2-verified、r2-bundles 和 r2-select-final。无运行作业，86 项通过。第 3 轮按 dispatch-3.md 续验。
2026-12-13T21:52:31+08:00 已确认 /root/battle_r3 归属，放行第 3 轮。
2026-12-13T21:53:09+08:00 第 3 轮回执已核，Main 7 根干净，确认无上轮遗留作业。先按 101 条付费策略验证，浮点误差限 0.00001。
2026-12-13T21:56:19+08:00 r3-pilot 首测整局自然失败 W11，首次 W9 Crawler，W11 Scarab 漏 5。原始记录留档。离线估算补上护甲与对空系数，运行 g8:238 寻找合法操作顺序。
2026-12-13T21:57:16+08:00 试跑 V2、V3 仍停 W11。离线重算 L01-p12.json，已交执行者使用，后程 g8:244 寻优，未改游戏。
2026-12-13T21:59:23+08:00 p12 已通过 W11 至 W19，W20 漏 Bat，本轮重点为后半段空中，离线重算 g8:260。
2026-12-13T22:01:20+08:00 V5 通过 20 波但于 W21 漏 Bat 失败，新增离线对比 g8:277。
2026-12-13T22:03:41+08:00 g8:293 离线后半程调序，准备 L01-p27.json。
2026-12-13T22:06:20+08:00 记录 P27、28 首次漏减为 W11 ×1。P30、31 待跑，g8:309 对比放塔位置。
2026-12-13T22:07:33+08:00 P31 首次 W14 满血。另备 P36 在原经济和 A* 下延长路线。
2026-12-13T22:07:57+08:00 P31 调整减速已满血过 W20，后程 g8:320 已结束，留 P40 备选。
2026-12-13T22:08:44+08:00 已核 r3-p30-31/unity-results.json 第 2 局 L01-p31.json 获胜，25 波共 10,236 生成，10,233 击杀，漏 3，余 5 HP、276 金。L02 解锁，五星，重复结算后通关仍为 1。后续按该输入六组对照。
2026-12-13T22:09:34+08:00 总控依 tbrounddata→tbenemylist→tbenemydata 与完整 10,236 条 enemyOutcomes 逐 ID 重算，25 波全匹配。99 次购买升塔按表价无负余额，开波路径与塔位互不重叠。R4 需优化密集飘字，真实 Clock 3、标签暂为 1。
2026-12-13T22:11:02+08:00 L01.html 首关 25 波实测阵型、路径、交易、波末统计和出怪数可互动查看。
2026-12-13T22:11:38+08:00 3× 两局通关，独立检查 metrics 除 runId 完全一致，10,236 条 outcome 仅跨局递增的 spawnSerial 相差常数 10,236；逐事件步号、位置、扣血、击杀完全一致。
2026-12-13T22:13:43+08:00 R3 同输入 2×、3× 完整回放通过，等待 1×。总控已重新核验 3D 分包和源文件增量 package-size.json。r2-yoo 的旧版本只有模拟清单，完整包差额暂不可比。
2026-12-13T22:15:07+08:00 六局均胜。已用独立 verify_evidence.py 重验首关三组完全一致、30 关、4,411 格、118 模型 GUID/SHA、55 包 CRC32/MD5，78/86/86 回归归档通过。r3-compare.json 三组各 163,058 项，最大差 0。
2026-12-13T22:16:58+08:00 确认 r3-suppression-post 两局完整自然失败（76 金，31 生成，4 击杀，10 漏，其余随死亡终止），2D/3D 均实际选中且相机禁用。r3-speed-event 确认时钟与倍率事件。
2026-12-13T22:18:48+08:00 已核九塔旧档历史、10 关连切与 L30 WAV 750 隔离阵型实测，原版 2D 预热引用退出后仍在，R4 继续查。
2026-12-13T22:19:11+08:00 核实 r3-l30-2D/3D 750 单波、726/726、83 FlyingDemon、独立恢复 75 塔，峰值 53（第 4371 步），两局零漏，0 前序完成、0 星。原 2D 混合退出引用增长已找到原因，R4 待修。
2026-12-13T22:24:08+08:00 22:20:47 r3-cleanroom-l30/cleanup.json 后未见进展，连续三次巡检后已向执行者询问。Unity MCP 仍能回应，Main Play，非编译。未中断进程。
2026-12-13T22:25:53+08:00 执行者已回报。总控确认 b3d-r3-clean 游戏状态 None、手动模式且零在用 Bundle，已核验 3D L30 及清场记录。无中断。
2026-12-13T22:26:35+08:00 第3轮作业结束，已核实实测与恢复状态。本轮继续 S2.3、S4.6、S4.10、S4.1/4.8 复查。
2026-12-13T22:26:55+08:00 已确认 /root/battle_r4 归属，放行第 4 轮。
2026-12-13T22:27:40+08:00 第 4 轮确认接手和前轮现场。Main 7 根干净，前轮没有遗留作业。TimeManager.asset 仍为编辑器已修改标记，禁止强行覆盖。
2026-12-13T22:29:59+08:00 开始针对 Maya 原生保存的 118 件 .ma 独立核验面链、双向边、色块 UV 和退化，控制负责 ArtSource。
2026-12-13T22:33:00+08:00 第 4 轮已完成旧版预加载、活动特效与 HUD 的初步改动，待跑回归。总控从 Maya 原生保存文件独立复读 118 个模型 / 555 个网格 / 84,966 三角面。闭合边、绕序、面积、UV 及逐件面数校验通过，色板实际最小内缩 6.4 像素。见 maya-topology.json。
2026-12-13T22:36:14+08:00 r4-matrix 用初始 D04 重跑 2D 和 3D 三倍速，俩局各 141,562 步，163,058 项对照全等。总控另查各自与 r3-matrix 相同模式、相同倍速的数据一致。第 23 波命中数字在橙塔上对比不足，已进入 r4-contrast 重测。
2026-12-13T22:39:01+08:00 r4-contrast 两局以新共享材质重验全等。画面对照导航已纳入 5 组改造前后及 7 个实战峰值，各 2D / 3D 图成对，共 150 张图通过本地链接检查（含 30 关预览）。
2026-12-13T22:40:25+08:00 实查 r4-switch/result.json，2D 14 次和 3D 10 次均退关，含立即退出 3 次。各次模型句柄、旧塔怪键、FX、池、材质实例清零，config=1、事件42，要求补测编辑器未引用资源清理后的内存。
2026-12-13T22:40:41+08:00 确认 r4-history-final 14 节点通过。r4-unload.json 单次诊断，异步清理后原 82 个敌人纹理归零，编辑器总已分配约 680MB → 300MB，不据此推断设备内存。
2026-12-13T22:41:53+08:00 4 组画幅 × 中英文各有开波前后共 16 张截图，trace 完成并恢复。r4-l30 再核实第 25 波隔离 726/726。index 现有 14 个状态和 12 组实战或基线对照，166 张图可查。
2026-12-13T22:42:22+08:00 实查 r4-boot.json、r4-pause.json、r4-l30。Boot 隔离可用，入口和上下文还原。10 关回收、4 画幅提示、真实手动按键及开发构建回退逻辑均已复核，设备项未测。
2026-12-13T22:44:35+08:00 r4-final 已通关 2D、3D，逐项一致，r4-compare-final.json 无差异。verify_evidence.py 再核验 R3/R4 各 6 局、网格和 566 项文件 SHA。r4-deps.json 显示资源及序列化依赖未变，复用已核验的 B3D-R2 实包，正在独立复编 Android 热更新 DLL。
2026-12-13T22:45:39+08:00 最终 EditMode 86/86，无跳过或失败，隔离 Android DLL 编译通过，6 个热更程序集无 Editor 引用，r4-dll.json、r4-tests.json。验收脚本已独立通过，导航和报告链接完整。
2026-12-13T22:46:22+08:00 第 4 轮已结束，总控确认 handoff-4、r4-after.json 及 Unity MCP 现场。Main 未修改，7 根节点，未播放、未编译、无剩余作业。S7.1 交付索引 index.html、L01.html、RUN.md、REPORT.md、changes.csv、ArtSource/Battle3D/Gallery.html、AssetIndex.csv 及 verify_evidence.py 均已复查。S4.8 编辑器双入口、模拟与 FreeTower 实包和 DLL 已验证。未具备目标播放器加载依赖或历史发布包，S4.9 依用户意见保留未测。全部其他工程项已核验，不创建定时检查。
