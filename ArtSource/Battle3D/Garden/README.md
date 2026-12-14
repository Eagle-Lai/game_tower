# 松风别苑

[Unity 第一关](v001/Unity-L01-45.png) · [Maya 同角度渲染](v001/Maya-L01-45.png) · [Unity 第 23 波运行截图](v001/Play-L01-W23.png)

![Unity 第一关，默认俯角 45°](v001/Unity-L01-45.png)

## 调整游戏视角

在 Unity 的 [Main 场景](../../../Assets/Scenes/Main.unity) 中选中 **Camera**，在 **Camera Controller → 3D 战场 → 战场俯角 (°)** 中输入角度。默认 45°，可调范围 35° 至 80°，数值越大越接近垂直俯视。原来的取景可输入 65° 查看。

- 运行中拖动滑块可以试角度。改变俯角时会重新居中取景，前墙随之移动。平移和缩放操作仍然可用。
- 需要长期保留时，在编辑模式改值并保存 Main 场景。关卡缩略图是静态图片，可以用 **Tools → 塔防 → 关卡地图预览 → 生成全部关卡预览** 同步。
- 需要独立试玩时，使用 **Tools → 塔防 → 3D → Play Boot with isolated save**，进入第一关。3D 战场会在进入关卡时生成。见[运行说明](../../../.battle3d-progress/RUN.md)。

[BattleGarden.cs](../../../Assets/Scripts/Presentation3D/BattleGarden.cs) 按各关地图的起终点、障碍和空中出生点装配地面和边景。[BattleProjection.cs](../../../Assets/Scripts/Presentation3D/BattleProjection.cs) 将游戏 XY 坐标映射到 XZ 地面，按俯角和显示区域取景，再把触点投回地面。草地平时保持开阔，放塔时显示格线。沿用原有的按钮、HUD 和战斗数据。

## 在 Maya 里编辑

用 Maya 2025 打开 [SpringCourtyard.ma](v001/SpringCourtyard.ma)。按 **6** 查看贴图。将视口切换到 **GardenView**，在大纲视图选中 **GardenCameraRig**，调节 **Battle pitch (degrees)**。取景、前景避让和相机俯角由驱动关键帧控制。Maya Hardware 2.0 渲染为 1920×1080。Maya 用单独的土路网格和树荫材质预览第一关，Unity 用着色器和网格批次按实际地图生成这些细节，两边明暗和路沿会略有差别。

- `SpringCourtyard` 下有 191 个实例，分为草地、建筑、树木、边景、前景和出入口。修改共享形状会更新同类实例。仅移动预览实例只影响 Maya 布景。游戏中的摆放由 BattleGarden 控制。
- `B3D_GardenKit` 是默认隐藏的 23 个源网格。需手工更新时，另存版本，显示并仅选择该根，按 [export.json](v001/export.json) 导出。保留名称、原点、顶点色、法线、UV、厘米单位和 Y 向上。FBX 不带灯光和相机。Unity 导入时保留原路径和 `.meta`。运行时直接使用[庭院部件库](../../../Assets/Art/Battle3D/Garden/B3D_GardenKit.fbx)。
- Maya 文件指向本机工程的两张 PNG。若工程移动，在文件路径编辑器中把两张图重定向到 [Assets/Art/Battle3D/Garden](../../../Assets/Art/Battle3D/Garden/)。[贴图与提示词](Sources.md)记录了参考来源和生成方式。

## 重建当前版本

在工程根目录用 PowerShell 执行下面的命令可从建模脚本和 [L01-layout.json](L01-layout.json) 生成一份新的 Maya 文件和 FBX。输出目录应使用新的名称。命令不会替换 Unity 里的模型或当前打开的 Maya 场景。手工改过的 .ma 不会自动回写到脚本。

```powershell
& 'C:/Program Files/Autodesk/Maya2025/bin/mayapy.exe' -B 'ArtSource/Battle3D/Garden/build_garden.py' 'ArtSource/Battle3D/Garden/rebuild-01' 'ArtSource/Battle3D/Garden/L01-layout.json'
```

## 复查

[检查记录](v001/checks.json)包含 91 项 EditMode 测试、30 关的 360 组视图、第一关 25 波回放和安卓资源包抽检。30 张地图预览的安卓独立测试包经 ETC2 压缩后为 7.59 MB，战斗公共资源包为 2.33 MB。这两个数字仅用于资源测量。未构建完整安装包，未测试手机端的帧率和触摸。
