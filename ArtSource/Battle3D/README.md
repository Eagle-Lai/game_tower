# 战场模型与色板

当前 3D 战场使用[松风别苑](Garden/README.md)，默认俯角为 45°，可以在相机上调整。查看[庭院新版与实战对照](JadeCourt/Review.html)和[新版制作记录](JadeCourt/README.md)。[历史界面与图鉴](../UI/Songfeng/Review.html)使用 v003 模型。

打开 [模型图鉴](Gallery.html) 按关卡、类型、家族或名称查找。Unity 2022.3.62f2 读取落盘 Prefab 渲染预览，战斗单位用 45° 和 24°，两件棋盘模型保留 65° 和 29°。预览只用于检查，不进入游戏运行时。详细的包名、尺寸、三角面、骨骼、部件和逐关首见波次在 [资产索引](AssetIndex.csv)。

## 当前模型范围

[v005 防御塔升级对照](../../.battle3d-progress/towers5/index.html) 配套脚本位于 Ascension。用 Maya 2025 的 mayapy 执行 `-B ArtSource/Battle3D/Ascension/build_units.py Towers 全新输出目录`。

历史 [v004 修改报告与对照](../../.battle3d-progress/polish4/index.html) 配套脚本位于 Polish。用 Maya 2025 的 mayapy 执行 `-B ArtSource/Battle3D/Polish/build_units.py Enemies 全新输出目录`，塔使用 Towers。导入后在 Unity 的 Tools / 塔防 / 3D 先执行“烘焙共享材质细节”，再执行“同步图鉴与建造图标”。Finish.png 的 RGB 分别保存毛流、漆面和金属细节。

107 个敌人使用 v004，9 个塔使用 v005，1 米校准块使用 v002，普通地块使用 v001，共 118 件。每个版本目录中，Geometry.ma 是参数化生成的原始网格，B3D_*.ma 是专用 Maya 2025 会话检查后另存的可编辑母版，B3D_*.fbx 是从该会话选根导出的二进制网格。export.json 包含导出选区、实际选项、尺寸与文件指纹。母版采用厘米、Y 向上、局部 +Z 向前。预览以 Unity 的 FBX 坐标转换为准，左右手系导致局部 X 坐标换号。不要再镜像或二次乘 0.01。

精修单位在 Maya 母版的 paint 顶点色集中保存渐变、遮蔽与材质信息。导出应保留 RGBA，旧模型和棋盘件继续用 Palette.png。Unity 用 BattlePalette 与 FT/BattleSurface 绘制明暗、受击和减速。每个运动部件一份网格、一个材质槽，所有部件共享材质。设备批次和帧耗时未测。

动作使用 Unity 的 BattleModel 分件动画，0 骨骼、0 蒙皮、无根运动。Maya 场景为 film 时间单位，FBX 未烘焙时间轴。部件按实体速度、移动方向与游戏时钟驱动，包含交替迈步、振翅、分节蠕动、头尾摆动、受击、减速、侧翻缩小和回收复位。塔身 Base 与 YawPivot 独立。当前 3D 地面、围墙、树木、入口、出口和障碍由 BattleGarden 按关卡装配，路径和范围环由 BattleStage、BattleMesh 绘制。

## 在 Maya 修改一个模型

1. 查看目标母版、导出记录、Unity 中同名文件及 .meta 的最新版本。用独立 Maya 会话打开目标 B3D_*.ma，另存到新的版本目录。保留完整根名、关节枢轴与命名。敌人保留 Visual，塔保留 Base 与 YawPivot。
2. 确认足底或格心 Y=0，地面向下生长。检查法线、硬软边、退化和非流形面，保持 UV 在 Palette 对应色块内部。选中唯一的 B3D_* 根，检查子树没有相机、灯光及无关物体。
3. 按原 export.json 使用 Export Selection，FBX Binary、Y-up、Triangulate 与 Smoothing Groups 开启。关闭相机、灯光、约束、动画烘焙和贴图嵌入。通过 MCP 操作时必须重新查找当前实例、核对 scene_file 与选区，不要复用旧实例 ID。
4. 比对后只替换 Assets/Art/Battle3D/Models 下同路径 FBX，保留 .meta。Unity 选中该 FBX，使用 Tools / 塔防 / 3D / Build selected FBX。重读 Prefab 和挂点，验证整体大小、脚底、朝向、转轴、受击效果、资源包名及图鉴引用。更新版本索引后，按[界面同步步骤](../UI/Songfeng/README.md)重新烘焙图鉴与建造图标，再做对照。
5. 在工程目录运行 `python -B ArtSource/Battle3D/verify_art.py`。脚本将 .battle3d-progress/all-import.json 的原始资源标识与 Polish/unity.tsv 和 Ascension/unity.tsv 的新测量值核对，检查源件指纹、实际尺寸、贴图、GUID、材质和挂点，将 CSV 打到标准输出。手改母版或重导后应重新记录版本和 Unity 测量数据，旧指纹会失效。

## 初版来源与复现

来源筛选见 [Discovery.md](Discovery.md)。项目外部没有安装其他资产包。mesh_library.py、first_wave.py、flock.py、herd.py 顺序生成 Geometry.ma 数据与相应批次清单，使用 Python 标准库，在本机文件系统生成文本和色板。仅创建新件或校验相同内容，遇到已有但不同的数据会停止。未在 Maya 中运行任意脚本。原始网格生成、Maya 经 MCP 打开与选区导出、Unity 导入和渲染是独立的可核验步骤。文件中的目录和实例 ID 为本次操作记录。
